using System.Security.Claims;
using System.Text.RegularExpressions;
using MySqlConnector;
namespace ShopGiay.Api;
public static class Retail{
 const string PromoSelect="SELECT id,code,name,kind,value,min_subtotal AS minSubtotal,max_discount AS maxDiscount,starts_at AS startsAt,ends_at AS endsAt,max_uses AS maxUses,per_customer AS perCustomer,active FROM promotions";
 const string AddressSelect="SELECT id,label,name,phone,address,is_default AS isDefault FROM customer_addresses";
 public static void Map(WebApplication app){
  app.MapGet("/api/products/{id:long}/gallery",(Db db,long id)=>Gallery(db,id,false)).WithTags("Gallery");
  var gallery=app.MapGroup("/api/admin/products/{id:long}/gallery").RequireAuthorization("Admin").WithTags("Gallery");
  gallery.MapGet("",(Db db,long id)=>Gallery(db,id,true));
  gallery.MapPost("",async(Db db,long id,GalleryInput x)=>{
   if(x.Position<0||x.Position>1000)throw new ApiError(400,"Thứ tự ảnh không hợp lệ.");
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
   await Variants.Lock(c,tx,id);
   if(Db.Id(await Db.One(c,tx,"SELECT COUNT(*) AS n FROM product_gallery WHERE product_id=@p",("p",id)),"n")>=7)throw new ApiError(409,"Tối đa 7 ảnh bổ sung.");
   var image=Db.Clean(x.Image,2048,"Ảnh",false);
   if(!string.IsNullOrEmpty(x.ImageData))image=await ProductImages.Store(c,tx,x.ImageData);
   else if(Regex.IsMatch(image,@"^/api/images/[a-f0-9]{32}$"))await Db.One(c,tx,"SELECT id FROM product_images WHERE id=@id",("id",image[12..]));
   else if(!Regex.IsMatch(image,@"^/assets/images/[a-zA-Z0-9_.-]+\.(svg|png|jpg|jpeg|webp)$")&&!(Uri.TryCreate(image,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&string.IsNullOrEmpty(uri.UserInfo)))throw new ApiError(400,"Ảnh phải là tài nguyên nội bộ hoặc HTTPS.");
   var gid=await Db.Insert(c,tx,"INSERT INTO product_gallery(product_id,image,position) VALUES(@p,@i,@s)",("p",id),("i",image),("s",x.Position));
   await tx.CommitAsync();return Results.Created($"/api/admin/products/{id}/gallery",new{id=gid,image,position=x.Position});
  });
  gallery.MapDelete("/{imageId:long}",async(Db db,long id,long imageId)=>{await using var c=await db.Open();if(await Db.Exec(c,null,"DELETE FROM product_gallery WHERE product_id=@p AND id=@id",("p",id),("id",imageId))==0)throw new ApiError(404,"Không tìm thấy ảnh.");return Results.NoContent();});
  var addr=app.MapGroup("/api/customer/addresses").RequireAuthorization("Customer").WithTags("Address book");
  addr.MapGet("",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,AddressSelect+" WHERE user_id=@u ORDER BY is_default DESC,id",("u",Db.Actor(u))));});
  addr.MapPost("",(Db db,ClaimsPrincipal u,AddressInput x)=>SaveAddress(db,Db.Actor(u),null,x));
  addr.MapPut("/{id:long}",(Db db,ClaimsPrincipal u,long id,AddressInput x)=>SaveAddress(db,Db.Actor(u),id,x));
  addr.MapDelete("/{id:long}",async(Db db,ClaimsPrincipal u,long id)=>{
   var uid=Db.Actor(u);await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
   await Db.One(c,tx,"SELECT id FROM users WHERE id=@u FOR UPDATE",("u",uid));
   if(await Db.Exec(c,tx,"DELETE FROM customer_addresses WHERE id=@id AND user_id=@u",("id",id),("u",uid))==0)throw new ApiError(404,"Không tìm thấy địa chỉ.");
   await EnsureDefault(c,tx,uid);await tx.CommitAsync();return Results.NoContent();
  });
  var p=app.MapGroup("/api/admin/promotions").RequireAuthorization("Admin").WithTags("Promotions");
  p.MapGet("",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,PromoSelect+" ORDER BY id DESC"));});
  p.MapPost("",(Db db,PromotionInput x)=>SavePromotion(db,null,x));
  p.MapPut("/{id:long}",(Db db,long id,PromotionInput x)=>SavePromotion(db,id,x));
  app.MapPost("/api/customer/promotions/preview",async(Db db,ClaimsPrincipal u,PromoPreview x)=>{
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
   var uid=Db.Actor(u);var customer=await Db.One(c,tx,"SELECT id FROM customers WHERE user_id=@u",("u",uid));
   var cart=await Db.Rows(c,tx,"SELECT ci.quantity,p.price,p.active,p.stock,ci.variant_id,v.stock AS variantStock,v.active AS variantActive,EXISTS(SELECT 1 FROM product_variants pv WHERE pv.product_id=p.id) AS hasVariants FROM cart_items ci JOIN products p ON p.id=ci.product_id LEFT JOIN product_variants v ON v.id=ci.variant_id WHERE ci.user_id=@u",("u",uid));
   if(cart.Count==0||cart.Any(i=>!Db.Flag(i,"active")||Db.Id(i,"quantity")>Db.Id(i,"stock")||(i["variant_id"] is null?Db.Flag(i,"hasVariants"):!Db.Flag(i,"variantActive")||Db.Id(i,"quantity")>Db.Id(i,"variantStock"))))throw new ApiError(409,"Giỏ hàng cần được cập nhật.");
   var subtotal=cart.Sum(i=>Db.Money(i,"price")*Db.Id(i,"quantity"));
   var promo=await Discount(c,tx,x.Code,Db.Id(customer),subtotal);await tx.CommitAsync();return Results.Ok(new{code=promo.Code,subtotal,discount=promo.Amount,total=subtotal-promo.Amount});
  }).RequireAuthorization("Customer").WithTags("Promotions");
 }
 static async Task<IResult> Gallery(Db db,long id,bool all){await using var c=await db.Open();await Db.One(c,null,"SELECT id FROM products WHERE id=@p AND (@a=1 OR active=1)",("p",id),("a",all));return Results.Ok(await Db.Rows(c,null,"SELECT id,image,position FROM product_gallery WHERE product_id=@p ORDER BY position,id",("p",id)));}
 static async Task EnsureDefault(MySqlConnection c,MySqlTransaction tx,long uid){
  if((await Db.Rows(c,tx,"SELECT id FROM customer_addresses WHERE user_id=@u AND is_default=1",("u",uid))).Count==0)await Db.Exec(c,tx,"UPDATE customer_addresses SET is_default=1 WHERE user_id=@u ORDER BY id LIMIT 1",("u",uid));
 }
 static async Task<IResult> SaveAddress(Db db,long uid,long? id,AddressInput x){
  var name=Db.Clean(x.Name,100,"Người nhận");var phone=Db.Phone(x.Phone);var address=Db.Clean(x.Address,300,"Địa chỉ");if(address.Length<5)throw new ApiError(400,"Địa chỉ quá ngắn.");
  var label=Db.Clean(x.Label,50,"Tên địa chỉ");await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
  await Db.One(c,tx,"SELECT id FROM users WHERE id=@u FOR UPDATE",("u",uid));
  if(id.HasValue)await Db.One(c,tx,"SELECT id FROM customer_addresses WHERE id=@id AND user_id=@u",("id",id),("u",uid));
  else if(Db.Id(await Db.One(c,tx,"SELECT COUNT(*) AS n FROM customer_addresses WHERE user_id=@u",("u",uid)),"n")>=10)throw new ApiError(409,"Tối đa 10 địa chỉ.");
  if(x.IsDefault)await Db.Exec(c,tx,"UPDATE customer_addresses SET is_default=0 WHERE user_id=@u",("u",uid));
  var args=new (string,object?)[]{("u",uid),("l",label),("n",name),("p",phone),("a",address),("d",x.IsDefault)};
  long aid;if(id.HasValue){aid=id.Value;await Db.Exec(c,tx,"UPDATE customer_addresses SET label=@l,name=@n,phone=@p,address=@a,is_default=@d WHERE id=@id AND user_id=@u",[..args,("id",aid)]);}
  else aid=await Db.Insert(c,tx,"INSERT INTO customer_addresses(user_id,label,name,phone,address,is_default) VALUES(@u,@l,@n,@p,@a,@d)",args);
  await EnsureDefault(c,tx,uid);var result=await Db.One(c,tx,AddressSelect+" WHERE id=@id AND user_id=@u",("id",aid),("u",uid));await tx.CommitAsync();return id.HasValue?Results.Ok(result):Results.Created("/api/customer/addresses/"+aid,result);
 }
 public static Task<Dictionary<string,object?>> Address(MySqlConnection c,MySqlTransaction tx,long uid,long id)=>Db.One(c,tx,AddressSelect+" WHERE id=@id AND user_id=@u",("id",id),("u",uid));
 static async Task<IResult> SavePromotion(Db db,long? id,PromotionInput x){
  var code=Db.Clean(x.Code,30,"Mã giảm giá").ToUpperInvariant();if(!Regex.IsMatch(code,@"^[A-Z0-9_-]+$"))throw new ApiError(400,"Mã giảm giá không hợp lệ.");
  if(x.Kind is not ("fixed" or "percent")||x.Value<1||x.Value>999999999999999m||decimal.Truncate(x.Value)!=x.Value||(x.Kind=="percent"&&x.Value>99)||x.MinSubtotal<0||x.MinSubtotal>999999999999999999m||decimal.Truncate(x.MinSubtotal)!=x.MinSubtotal||x.MaxDiscount.HasValue&&(x.MaxDiscount.Value<1||x.MaxDiscount.Value>999999999999999m||decimal.Truncate(x.MaxDiscount.Value)!=x.MaxDiscount.Value)||x.MaxUses<1||x.PerCustomer<1||x.PerCustomer>x.MaxUses||x.EndsAt<=x.StartsAt)throw new ApiError(400,"Điều kiện khuyến mãi không hợp lệ.");
  var args=new (string,object?)[]{("code",code),("name",Db.Clean(x.Name,100,"Tên chương trình")),("k",x.Kind),("v",x.Value),("min",x.MinSubtotal),("cap",x.MaxDiscount),("s",x.StartsAt.UtcDateTime),("e",x.EndsAt.UtcDateTime),("m",x.MaxUses),("p",x.PerCustomer),("a",x.Active??true)};
  await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);long pid;
  if(id.HasValue){pid=id.Value;await Db.One(c,tx,"SELECT id FROM promotions WHERE id=@id FOR UPDATE",("id",pid));await Db.Exec(c,tx,"UPDATE promotions SET code=@code,name=@name,kind=@k,value=@v,min_subtotal=@min,max_discount=@cap,starts_at=@s,ends_at=@e,max_uses=@m,per_customer=@p,active=@a WHERE id=@id",[..args,("id",pid)]);}
  else pid=await Db.Insert(c,tx,"INSERT INTO promotions(code,name,kind,value,min_subtotal,max_discount,starts_at,ends_at,max_uses,per_customer,active) VALUES(@code,@name,@k,@v,@min,@cap,@s,@e,@m,@p,@a)",args);
  var result=await Db.One(c,tx,PromoSelect+" WHERE id=@id",("id",pid));await tx.CommitAsync();return id.HasValue?Results.Ok(result):Results.Created("/api/admin/promotions/"+pid,result);
 }
 public static async Task<(long? Id,string? Code,decimal Amount)> Discount(MySqlConnection c,MySqlTransaction tx,string? raw,long customer,decimal subtotal){
  if(string.IsNullOrWhiteSpace(raw))return(null,null,0);
  var code=Db.Clean(raw,30,"Mã giảm giá").ToUpperInvariant();
  var rows=await Db.Rows(c,tx,"SELECT * FROM promotions WHERE code=@code FOR UPDATE",("code",code));
  if(rows.Count==0)throw new ApiError(409,"Mã giảm giá không tồn tại.");
  var p=rows[0];var now=DateTime.UtcNow;
  if(!Db.Flag(p,"active")||now<Convert.ToDateTime(p["starts_at"])||now>=Convert.ToDateTime(p["ends_at"])||subtotal<Db.Money(p,"min_subtotal"))throw new ApiError(409,"Mã giảm giá hết hạn hoặc đơn chưa đủ điều kiện.");
  var uses=await Db.One(c,tx,"SELECT COUNT(*) AS n,COALESCE(SUM(customer_id=@c),0) AS mine FROM orders WHERE promotion_id=@p AND status<>'cancelled'",("c",customer),("p",Db.Id(p)));
  if(Db.Id(uses,"n")>=Db.Id(p,"max_uses")||Db.Id(uses,"mine")>=Db.Id(p,"per_customer"))throw new ApiError(409,"Mã giảm giá đã hết lượt sử dụng.");
  var amount=Db.Text(p,"kind")=="percent"?decimal.Floor(subtotal*Db.Money(p,"value")/100):Db.Money(p,"value");
  if(p["max_discount"] is not null)amount=Math.Min(amount,Db.Money(p,"max_discount"));
  amount=Math.Min(amount,subtotal-1);if(amount<=0)throw new ApiError(409,"Mã giảm giá không áp dụng cho đơn này.");
  return(Db.Id(p),code,amount);
 }
}
public record GalleryInput(string? Image,string? ImageData,int Position=0);
public record AddressInput(string? Label,string? Name,string? Phone,string? Address,bool IsDefault=false);
public record PromotionInput(string? Code,string? Name,string? Kind,decimal Value,decimal MinSubtotal,decimal? MaxDiscount,DateTimeOffset StartsAt,DateTimeOffset EndsAt,int MaxUses,int PerCustomer,bool? Active);
public record PromoPreview(string? Code);
