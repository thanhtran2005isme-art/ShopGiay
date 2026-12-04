using MySqlConnector;
using System.Security.Claims;
using System.Text.RegularExpressions;
namespace ShopGiay.Api;
public static class Variants{
 public static void Map(WebApplication app){
  app.MapGet("/api/products/{id:long}/variants",(Db db,long id)=>List(db,id,false)).WithTags("Variants");
  var a=app.MapGroup("/api/admin/products/{id:long}/variants").RequireAuthorization("Staff").WithTags("Variants");
  a.MapGet("",(Db db,long id)=>List(db,id,true));
  a.MapPost("",async(Db db,long id,VariantInput x)=>{
   var sku=Db.Clean(x.Sku,40,"SKU").ToUpperInvariant();if(!Regex.IsMatch(sku,@"^[A-Z0-9_-]+$")||x.Stock<0)throw new ApiError(400,"SKU hoặc tồn kho không hợp lệ.");
   var size=Db.Clean(x.Size,20,"Size");var color=Db.Clean(x.Color,50,"Màu sắc");
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();
   var p=await Lock(c,tx,id);var allocated=await Allocated(c,tx,id);
   if(x.Stock>Db.Id(p,"stock")-allocated)throw new ApiError(409,"Không đủ tồn kho chưa phân bổ.");
   var vid=await Db.Insert(c,tx,"INSERT INTO product_variants(product_id,sku,size,color,stock,active) VALUES(@p,@s,@z,@c,@q,@a)",("p",id),("s",sku),("z",size),("c",color),("q",x.Stock),("a",x.Active??true));await tx.CommitAsync();return Results.Created($"/api/admin/products/{id}/variants",new{id=vid,productId=id,sku,size,color,stock=x.Stock});
  }).RequireAuthorization("Admin");
  a.MapPatch("/{variantId:long}/allocate",async(Db db,long id,long variantId,AllocationInput x)=>{
   if(x.Quantity==0)throw new ApiError(400,"Số lượng phân bổ không được bằng 0.");
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();
   var p=await Lock(c,tx,id);var variant=await Find(c,tx,id,variantId);var allocated=await Allocated(c,tx,id);var next=Db.Id(variant,"stock")+x.Quantity;
   if(next<0||next>int.MaxValue||allocated+x.Quantity>Db.Id(p,"stock"))throw new ApiError(409,"Tồn kho phân bổ không hợp lệ.");
   await Db.Exec(c,tx,"UPDATE product_variants SET stock=@s WHERE id=@v",("s",next),("v",variantId));await tx.CommitAsync();return Results.Ok(new{id=variantId,stock=next});
  }).RequireAuthorization("Admin");
  a.MapPatch("/{variantId:long}/active",async(Db db,long id,long variantId,ActiveInput x)=>{
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();await Lock(c,tx,id);await Find(c,tx,id,variantId);await Db.Exec(c,tx,"UPDATE product_variants SET active=@a WHERE id=@v",("a",x.Active),("v",variantId));await tx.CommitAsync();return Results.NoContent();
  }).RequireAuthorization("Admin");
 }
 static async Task<IResult> List(Db db,long id,bool all){await using var c=await db.Open();await Db.One(c,null,"SELECT id FROM products WHERE id=@p AND (@a=1 OR active=1)",("p",id),("a",all));return Results.Ok(await Db.Rows(c,null,"SELECT id,product_id AS productId,sku,size,color,stock,active FROM product_variants WHERE product_id=@p AND (@a=1 OR active=1) ORDER BY size,color",("p",id),("a",all)));}
 public static Task<Dictionary<string,object?>> Lock(MySqlConnection c,MySqlTransaction tx,long id)=>Db.One(c,tx,"SELECT id,code,name,price,stock,active FROM products WHERE id=@id FOR UPDATE",("id",id));
 public static Task<Dictionary<string,object?>> Find(MySqlConnection c,MySqlTransaction tx,long productId,long variantId)=>Db.One(c,tx,"SELECT id,sku,size,color,stock,active FROM product_variants WHERE id=@v AND product_id=@p FOR UPDATE",("v",variantId),("p",productId));
 public static async Task<long> Allocated(MySqlConnection c,MySqlTransaction tx,long id)=>(await Db.Rows(c,tx,"SELECT stock FROM product_variants WHERE product_id=@p FOR UPDATE",("p",id))).Sum(r=>Db.Id(r,"stock"));
 public static async Task<bool> Has(MySqlConnection c,MySqlTransaction tx,long id)=>(await Db.Rows(c,tx,"SELECT id FROM product_variants WHERE product_id=@p LIMIT 1 FOR UPDATE",("p",id))).Count>0;
 public static async Task Adjust(MySqlConnection c,MySqlTransaction tx,long productId,long? variantId,long delta,long actor,string reason,long? orderId=null,bool legacy=false){
  var p=await Lock(c,tx,productId);var stock=Db.Id(p,"stock");if(stock+delta<0||stock+delta>int.MaxValue||delta<0&&!Db.Flag(p,"active"))throw new ApiError(409,"Tồn kho không đủ hoặc vượt giới hạn.");
  if(variantId.HasValue){
   var v=await Find(c,tx,productId,variantId.Value);var vs=Db.Id(v,"stock");if(vs+delta<0||vs+delta>int.MaxValue||delta<0&&!Db.Flag(v,"active"))throw new ApiError(409,"Tồn SKU không đủ hoặc SKU ngừng bán.");
   await Db.Exec(c,tx,"UPDATE product_variants SET stock=stock+@q WHERE id=@v",("q",delta),("v",variantId));
  }else if(await Has(c,tx,productId)){
   if(!legacy)throw new ApiError(400,"Phải chọn SKU.");
   if(delta<0&&stock-await Allocated(c,tx,productId)+delta<0)throw new ApiError(409,"Tồn chưa phân bổ không đủ.");
  }
  await Db.Exec(c,tx,"UPDATE products SET stock=stock+@q WHERE id=@p",("q",delta),("p",productId));
  await Db.Exec(c,tx,"INSERT INTO stock_movements(product_id,variant_id,user_id,order_id,quantity,reason) VALUES(@p,@v,@u,@o,@q,@r)",("p",productId),("v",variantId),("u",actor),("o",orderId),("q",delta),("r",reason));
 }
}
public record VariantInput(string? Sku,string? Size,string? Color,int Stock,bool? Active);

public record AllocationInput(int Quantity);
