using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using System.Text.RegularExpressions;
namespace ShopGiay.Api;
public static class CustomerFeatures{
 public static void Map(WebApplication app){
  var a=app.MapGroup("/api/customer").RequireAuthorization("Customer").WithTags("Customer");
  a.MapGet("/cart",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT c.id,c.product_id AS productId,c.variant_id AS variantId,c.quantity,p.name,p.price,p.active,COALESCE(v.stock,p.stock) AS stock,v.sku,v.size,v.color,v.active AS variantActive,EXISTS(SELECT 1 FROM product_variants vv WHERE vv.product_id=p.id) AS hasVariants FROM cart_items c JOIN products p ON p.id=c.product_id LEFT JOIN product_variants v ON v.id=c.variant_id WHERE c.user_id=@u ORDER BY c.id",("u",Db.Actor(u))));});
  a.MapPut("/cart",async(Db db,ClaimsPrincipal u,CartInput x)=>{
   if(x.ProductId<1||x.Quantity<1||x.Quantity>10000)throw new ApiError(400,"Số lượng không hợp lệ.");
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();var p=await Variants.Lock(c,tx,x.ProductId);
   if(!Db.Flag(p,"active")||Db.Id(p,"stock")<x.Quantity)throw new ApiError(409,"Không đủ tồn kho.");
   if(x.VariantId.HasValue){var v=await Variants.Find(c,tx,x.ProductId,x.VariantId.Value);if(!Db.Flag(v,"active")||Db.Id(v,"stock")<x.Quantity)throw new ApiError(409,"Không đủ tồn SKU.");}else if(await Variants.Has(c,tx,x.ProductId))throw new ApiError(400,"Phải chọn SKU.");
   await Db.Exec(c,tx,"INSERT INTO cart_items(user_id,product_id,variant_id,quantity) VALUES(@u,@p,@v,@q) ON DUPLICATE KEY UPDATE quantity=VALUES(quantity)",("u",Db.Actor(u)),("p",x.ProductId),("v",x.VariantId),("q",x.Quantity));await tx.CommitAsync();return Results.NoContent();
  });
  a.MapDelete("/cart/{id:long}",async(Db db,ClaimsPrincipal u,long id)=>{await using var c=await db.Open();if(await Db.Exec(c,null,"DELETE FROM cart_items WHERE id=@id AND user_id=@u",("id",id),("u",Db.Actor(u)))==0)throw new ApiError(404,"Không tìm thấy dòng giỏ hàng.");return Results.NoContent();});
  a.MapDelete("/cart",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();await Db.Exec(c,null,"DELETE FROM cart_items WHERE user_id=@u",("u",Db.Actor(u)));return Results.NoContent();});
  a.MapGet("/wishlist",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT p.id,p.code,p.name,p.price,p.stock,p.active,p.image,b.name AS brand,c.name AS type,EXISTS(SELECT 1 FROM product_variants v WHERE v.product_id=p.id) AS hasVariants FROM wishlist w JOIN products p ON p.id=w.product_id JOIN brands b ON b.id=p.brand_id JOIN categories c ON c.id=p.category_id WHERE w.user_id=@u ORDER BY p.id",("u",Db.Actor(u))));});
  a.MapPut("/wishlist/{id:long}",async(Db db,ClaimsPrincipal u,long id)=>{await using var c=await db.Open();await Db.One(c,null,"SELECT id FROM products WHERE id=@id AND active=1",("id",id));await Db.Exec(c,null,"INSERT INTO wishlist(user_id,product_id) VALUES(@u,@p) ON DUPLICATE KEY UPDATE product_id=VALUES(product_id)",("u",Db.Actor(u)),("p",id));return Results.NoContent();});
  a.MapDelete("/wishlist/{id:long}",async(Db db,ClaimsPrincipal u,long id)=>{await using var c=await db.Open();await Db.Exec(c,null,"DELETE FROM wishlist WHERE user_id=@u AND product_id=@p",("u",Db.Actor(u)),("p",id));return Results.NoContent();});
  a.MapPut("/profile",async(Db db,ClaimsPrincipal u,CustomerInput x)=>{
   var name=Db.Clean(x.Name,100,"Họ tên");var phone=Db.Phone(x.Phone);var address=Db.Clean(x.Address,300,"Địa chỉ",false);var uid=Db.Actor(u);
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();await Db.One(c,tx,"SELECT id FROM users WHERE id=@u FOR UPDATE",("u",uid));await Db.Exec(c,tx,"UPDATE users SET name=@n WHERE id=@u",("n",name),("u",uid));await Db.Exec(c,tx,"UPDATE customers SET name=@n,phone=@p,address=@a WHERE user_id=@u",("n",name),("p",phone),("a",address),("u",uid));await tx.CommitAsync();return Results.NoContent();
  });
  app.MapPost("/api/auth/change-password",async(Db db,ClaimsPrincipal u,PasswordHasher<string> h,PasswordChange x)=>{
   var old=Db.Password(x.CurrentPassword);var password=Db.Password(x.NewPassword);var uid=Db.Actor(u);
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();var row=await Db.One(c,tx,"SELECT username,password_hash FROM users WHERE id=@u FOR UPDATE",("u",uid));var username=Db.Text(row,"username");
   if(h.VerifyHashedPassword(username,Db.Text(row,"password_hash"),old)==PasswordVerificationResult.Failed)throw new ApiError(400,"Mật khẩu hiện tại không đúng.");
   await Db.Exec(c,tx,"UPDATE users SET password_hash=@p,token_version=token_version+1 WHERE id=@u",("p",h.HashPassword(username,password)),("u",uid));await tx.CommitAsync();return Results.NoContent();
  }).RequireAuthorization().WithTags("Auth");
  app.MapPut("/api/admin/users/{id:long}",async(Db db,PasswordHasher<string> h,long id,StaffInput x)=>{
   var name=Db.Clean(x.Name,100,"Họ tên");var username=Db.Clean(x.Username,30,"Tên đăng nhập").ToLowerInvariant();if(!Regex.IsMatch(username,@"^[a-z0-9_]{3,30}$"))throw new ApiError(400,"Tên đăng nhập không hợp lệ.");
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();await Db.One(c,tx,"SELECT id FROM users WHERE id=@id AND role='staff' FOR UPDATE",("id",id));var hash=string.IsNullOrEmpty(x.Password)?null:h.HashPassword(username,Db.Password(x.Password));await Db.Exec(c,tx,"UPDATE users SET name=@n,username=@u,password_hash=COALESCE(@p,password_hash),token_version=token_version+1 WHERE id=@id",("n",name),("u",username),("p",hash),("id",id));await tx.CommitAsync();return Results.NoContent();
  }).RequireAuthorization("Admin").WithTags("Administration");
 }
}
public record CartInput(long ProductId,long? VariantId,int Quantity);
public record PasswordChange(string? CurrentPassword,string? NewPassword);
