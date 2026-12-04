using System.Security.Claims;
namespace ShopGiay.Api;
public static class Orders{
 const string Header="SELECT o.id,o.code,o.customer_id AS customerId,o.status,o.total,COALESCE(o.subtotal,o.total) AS subtotal,o.discount,o.promotion_code AS promotionCode,o.payment_method AS paymentMethod,o.source,o.shipping_name AS name,o.shipping_phone AS phone,o.shipping_email AS email,o.shipping_address AS address,o.note,o.created_at AS createdAt,o.confirmed_at AS confirmedAt FROM orders o";
 public static void Map(WebApplication app){
  var admin=app.MapGroup("/api/admin/orders").RequireAuthorization("Staff").WithTags("Admin orders");
  admin.MapGet("",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,Header+" ORDER BY o.id DESC LIMIT 1000"));});
  admin.MapGet("/{id:long}",(Db db,long id)=>Detail(db,id,null));
  admin.MapPost("",(Db db,ClaimsPrincipal u,OrderInput x)=>Create(db,u,x,false));
  admin.MapPut("/{id:long}",(Db db,ClaimsPrincipal u,long id,OrderInput x)=>Create(db,u,x,false,id));
  admin.MapPatch("/{id:long}/status",(Db db,ClaimsPrincipal u,long id,StatusInput x)=>Change(db,u,id,x.Status));
  var shop=app.MapGroup("/api/orders").RequireAuthorization("Customer").WithTags("Customer orders");
  shop.MapGet("",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,Header+" JOIN customers c ON c.id=o.customer_id WHERE c.user_id=@u ORDER BY o.id DESC LIMIT 1000",("u",Db.Actor(u))));});
  shop.MapGet("/{id:long}",(Db db,ClaimsPrincipal u,long id)=>Detail(db,id,Db.Actor(u)));
  shop.MapPost("",(Db db,ClaimsPrincipal u,OrderInput x)=>Create(db,u,x,true));
  shop.MapPost("/{id:long}/cancel",(Db db,ClaimsPrincipal u,long id)=>Change(db,u,id,"cancelled",true));
 }
 static async Task<IResult> Detail(Db db,long id,long? user){await using var c=await db.Open();var header=await Db.One(c,null,Header+" JOIN customers c ON c.id=o.customer_id WHERE o.id=@id AND (@u IS NULL OR c.user_id=@u)",("id",id),("u",user));header["items"]=await Db.Rows(c,null,"SELECT i.product_id AS productId,i.code,i.name,i.price,COALESCE(v.quantity,i.quantity) AS quantity,v.variant_id AS variantId,v.sku,v.size,v.color FROM order_items i LEFT JOIN order_item_variants v ON v.order_id=i.order_id AND v.product_id=i.product_id WHERE i.order_id=@id ORDER BY i.product_id,v.variant_id",("id",id));return Results.Ok(header);}
 static async Task<IResult> Create(Db db,ClaimsPrincipal u,OrderInput x,bool customer,long? editId=null){
  if(x.Items is null||x.Items.Count==0||x.Items.Count>100||x.Items.Any(i=>i is null||i.ProductId<1||i.Quantity<1||i.Quantity>10000)||x.Items.Select(i=>(i.ProductId,i.VariantId)).Distinct().Count()!=x.Items.Count)throw new ApiError(400,"Danh sách sản phẩm hoặc số lượng không hợp lệ.");
  await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
  Dictionary<string,object?>? existing=null;
  if(editId.HasValue){
   existing=await Db.One(c,tx,"SELECT id,code,status,source FROM orders WHERE id=@id FOR UPDATE",("id",editId));
   if(Db.Text(existing,"status")!="draft"||Db.Text(existing,"source")!="admin")throw new ApiError(409,"Chỉ sửa đơn nháp lập tại trang quản trị.");
   if(x.IdempotencyKey!=null||x.ClearCart==true)throw new ApiError(400,"Không dùng tùy chọn tạo đơn khi chỉnh sửa.");
  }
  var requestKey=string.IsNullOrWhiteSpace(x.IdempotencyKey)?null:Db.Clean(x.IdempotencyKey,80,"Mã yêu cầu");
  var requestHash=requestKey is null?null:Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(x)));
  if(requestKey is not null){
   await Db.One(c,tx,"SELECT id FROM users WHERE id=@u FOR UPDATE",("u",Db.Actor(u)));
   var prior=await Db.Rows(c,tx,"SELECT id,code,status,total,COALESCE(subtotal,total) AS subtotal,discount,promotion_code AS promotionCode,payment_method AS paymentMethod,request_hash FROM orders WHERE created_by=@u AND idempotency_key=@k FOR UPDATE",("u",Db.Actor(u)),("k",requestKey));
   if(prior.Count>0){var prev=prior[0];if(Db.Text(prev,"request_hash")!=requestHash)throw new ApiError(409,"Mã yêu cầu đã dùng cho đơn khác.");await tx.CommitAsync();var oldId=Db.Id(prev);return Results.Created((customer?"/api/orders/":"/api/admin/orders/")+oldId,new{id=oldId,code=Db.Text(prev,"code"),status=Db.Text(prev,"status"),total=Db.Money(prev,"total"),subtotal=Db.Money(prev,"subtotal"),discount=Db.Money(prev,"discount"),promotionCode=prev["promotionCode"],paymentMethod=prev["paymentMethod"]});}
  }
  var person=customer?await Db.One(c,tx,"SELECT id,name,phone,email,address FROM customers WHERE user_id=@u",("u",Db.Actor(u))):await Db.One(c,tx,"SELECT id,name,phone,email,address FROM customers WHERE id=@id",("id",x.CustomerId));
  if(!customer&&(x.AddressId.HasValue||!string.IsNullOrWhiteSpace(x.PromotionCode)))throw new ApiError(400,"Mã giảm giá và sổ địa chỉ dành cho đơn website.");
  if(x.PaymentMethod is not (null or "cod" or "transfer" or "cash")||customer&&x.PaymentMethod=="cash")throw new ApiError(400,"Phương thức thanh toán không hợp lệ.");
  if(x.AddressId.HasValue){var saved=await Retail.Address(c,tx,Db.Actor(u),x.AddressId.Value);x=x with{Name=Db.Text(saved,"name"),Phone=Db.Text(saved,"phone"),Address=Db.Text(saved,"address")};}
  var name=Db.Clean(x.Name??Db.Text(person,"name"),100,"Họ tên");var phone=Db.Phone(x.Phone??Db.Text(person,"phone"));var email=Db.Email(x.Email??Db.Text(person,"email"));var address=Db.Clean(x.Address??Db.Text(person,"address"),300,"Địa chỉ",customer);
  var note=Db.Clean(x.Note,500,"Ghi chú",false);var items=new List<(long Id,string Code,string Name,decimal Price,int Quantity,long? VariantId,string? Sku,string? Size,string? Color)>();decimal total=0;
  foreach(var item in x.Items.OrderBy(i=>i.ProductId).ThenBy(i=>i.VariantId)){
   var p=await Db.One(c,tx,"SELECT id,code,name,price,stock,active FROM products WHERE id=@id FOR UPDATE",("id",item.ProductId));
   if(!Db.Flag(p,"active")||Db.Id(p,"stock")<item.Quantity)throw new ApiError(409,"Sản phẩm ngừng bán hoặc không đủ tồn kho: "+Db.Text(p,"name"));
   if(x.Items.Where(i=>i.ProductId==item.ProductId).Sum(i=>(long)i.Quantity)>Db.Id(p,"stock"))throw new ApiError(409,"Không đủ tồn tổng.");
   Dictionary<string,object?>? v=null;if(item.VariantId.HasValue){v=await Variants.Find(c,tx,item.ProductId,item.VariantId.Value);if(!Db.Flag(v,"active")||Db.Id(v,"stock")<item.Quantity)throw new ApiError(409,"SKU không đủ tồn hoặc ngừng bán.");}else if(await Variants.Has(c,tx,item.ProductId))throw new ApiError(400,"Phải chọn SKU.");
   var price=Db.Money(p,"price");if(item.ExpectedPrice.HasValue&&item.ExpectedPrice!=price)throw new ApiError(409,"Giá sản phẩm đã thay đổi.");
   total+=price*item.Quantity;if(total>999999999999999999m)throw new ApiError(400,"Tổng tiền vượt giới hạn.");items.Add((item.ProductId,Db.Text(p,"code"),Db.Text(p,"name"),price,item.Quantity,item.VariantId,v is null?null:Db.Text(v,"sku"),v is null?null:Db.Text(v,"size"),v is null?null:Db.Text(v,"color")));
  }
  var subtotal=total;var promo=await Retail.Discount(c,tx,x.PromotionCode,Db.Id(person),subtotal);total=subtotal-promo.Amount;
  if(x.ExpectedDiscount.HasValue&&x.ExpectedDiscount.Value!=promo.Amount)throw new ApiError(409,"Mức giảm giá đã thay đổi. Vui lòng áp dụng lại mã.");
  var code=existing is null?"DH"+Guid.NewGuid().ToString("N").ToUpperInvariant():Db.Text(existing,"code");long id;
  if(editId.HasValue){
   id=editId.Value;
   await Db.Exec(c,tx,"DELETE FROM order_item_variants WHERE order_id=@id",("id",id));
   await Db.Exec(c,tx,"DELETE FROM order_items WHERE order_id=@id",("id",id));
   await Db.Exec(c,tx,"UPDATE orders SET customer_id=@cid,total=@total,subtotal=@total,payment_method=COALESCE(@method,payment_method),shipping_name=@name,shipping_phone=@phone,shipping_email=@email,shipping_address=@address,note=@note WHERE id=@id",("cid",Db.Id(person)),("total",total),("method",x.PaymentMethod),("name",name),("phone",phone),("email",email),("address",address),("note",note),("id",id));
  }else id=await Db.Insert(c,tx,"INSERT INTO orders(code,customer_id,created_by,total,source,shipping_name,shipping_phone,shipping_email,shipping_address,note,idempotency_key,request_hash,subtotal,discount,promotion_id,promotion_code,payment_method) VALUES(@code,@cid,@uid,@total,@source,@name,@phone,@email,@address,@note,@key,@hash,@sub,@discount,@promo,@pc,@method)",("code",code),("cid",Db.Id(person)),("uid",Db.Actor(u)),("total",total),("source",customer?"storefront":"admin"),("name",name),("phone",phone),("email",email),("address",address),("note",note),("key",requestKey),("hash",requestHash),("sub",subtotal),("discount",promo.Amount),("promo",promo.Id),("pc",promo.Code),("method",x.PaymentMethod));
  foreach(var g in items.GroupBy(i=>i.Id)){var i=g.First();await Db.Exec(c,tx,"INSERT INTO order_items(order_id,product_id,code,name,price,quantity) VALUES(@o,@p,@c,@n,@price,@q)",("o",id),("p",i.Id),("c",i.Code),("n",i.Name),("price",i.Price),("q",g.Sum(x=>x.Quantity)));}
  foreach(var i in items.Where(i=>i.VariantId.HasValue))await Db.Exec(c,tx,"INSERT INTO order_item_variants(order_id,product_id,variant_id,sku,size,color,quantity) VALUES(@o,@p,@v,@s,@z,@c,@q)",("o",id),("p",i.Id),("v",i.VariantId),("s",i.Sku),("z",i.Size),("c",i.Color),("q",i.Quantity));
  if(customer&&x.ClearCart==true)foreach(var i in items)await Db.Exec(c,tx,"DELETE FROM cart_items WHERE user_id=@u AND product_id=@p AND variant_id <=> @v AND quantity=@q",("u",Db.Actor(u)),("p",i.Id),("v",i.VariantId),("q",i.Quantity));
  if(!editId.HasValue)await AfterSales.NotifyOrder(c,tx,id,"order","Cửa hàng đã tiếp nhận đơn hàng.");
  await tx.CommitAsync();return editId.HasValue?Results.Ok(new{id,code,status="draft",total,subtotal,discount=promo.Amount,promotionCode=promo.Code,paymentMethod=x.PaymentMethod}):Results.Created((customer?"/api/orders/":"/api/admin/orders/")+id,new{id,code,status="draft",total,subtotal,discount=promo.Amount,promotionCode=promo.Code,paymentMethod=x.PaymentMethod});
 }
 static async Task<IResult> Change(Db db,ClaimsPrincipal u,long id,string? next,bool customer=false){
  if(next is not ("confirmed" or "cancelled"))throw new ApiError(400,"Trạng thái không hợp lệ.");
  await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
  var order=await Db.One(c,tx,"SELECT id,code,status,customer_id FROM orders WHERE id=@id FOR UPDATE",("id",id));var current=Db.Text(order,"status");
  if(customer){await Db.One(c,tx,"SELECT id FROM customers WHERE id=@id AND user_id=@u",("id",Db.Id(order,"customer_id")),("u",Db.Actor(u)));if(current!="draft")throw new ApiError(409,"Khách chỉ được hủy đơn đang chờ xác nhận.");}
  if(current==next||current=="cancelled"||(next=="confirmed"&&current!="draft"))throw new ApiError(409,"Đơn hàng đã được xử lý.");
  if(next=="cancelled"&&current=="confirmed")await Operations.GuardCancel(c,tx,id);
  var items=await Db.Rows(c,tx,"SELECT i.product_id AS productId,COALESCE(v.quantity,i.quantity) AS quantity,v.variant_id AS variantId FROM order_items i LEFT JOIN order_item_variants v ON v.order_id=i.order_id AND v.product_id=i.product_id WHERE i.order_id=@id ORDER BY i.product_id,v.variant_id",("id",id));
  if(next=="confirmed"||current=="confirmed"){
   foreach(var i in items){
    var delta=(next=="confirmed"?-1:1)*Db.Id(i,"quantity");
    await Variants.Adjust(c,tx,Db.Id(i,"productId"),i["variantId"] is null?null:Db.Id(i,"variantId"),delta,Db.Actor(u),(delta<0?"Bán hàng ":"Hủy đơn ")+Db.Text(order,"code"),id,legacy:true);
   }
  }
  if(next=="confirmed")await StoreManagement.SnapshotCost(c,tx,id);
  await Db.Exec(c,tx,"UPDATE orders SET status=@s,confirmed_at=IF(@s='confirmed',UTC_TIMESTAMP(6),confirmed_at) WHERE id=@id",("s",next),("id",id));await AfterSales.NotifyOrder(c,tx,id,"order",next=="confirmed"?"Đơn hàng đã được xác nhận.":"Đơn hàng đã được hủy.");await tx.CommitAsync();return Results.Ok(new{id,status=next});
 }
}
public record OrderLine(long ProductId,int Quantity,decimal? ExpectedPrice,long? VariantId=null);
public record OrderInput(long? CustomerId,List<OrderLine>? Items,string? Name,string? Phone,string? Email,string? Address,string? Note,string? IdempotencyKey=null,bool? ClearCart=null,long? AddressId=null,string? PromotionCode=null,decimal? ExpectedDiscount=null,string? PaymentMethod=null);
public record StatusInput(string? Status);
