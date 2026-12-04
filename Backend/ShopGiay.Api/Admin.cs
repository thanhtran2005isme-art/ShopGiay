using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using System.Text.RegularExpressions;
namespace ShopGiay.Api;
public static class Admin{
 public static void Map(WebApplication app){
  var a=app.MapGroup("/api/admin").RequireAuthorization("Staff").WithTags("Administration");
  a.MapGet("/customers",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT id,user_id AS userId,name,phone,email,address FROM customers ORDER BY id DESC LIMIT 1000"));});
  a.MapPost("/customers",(Db db,CustomerInput x)=>Customer(db,x,null));
  a.MapPut("/customers/{id:long}",(Db db,long id,CustomerInput x)=>Customer(db,x,id));
  a.MapGet("/inventory",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT id,code,name,stock,active FROM products ORDER BY stock,id"));});
  a.MapGet("/inventory/movements",async(Db db,long? productId)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT id,product_id AS productId,user_id AS userId,order_id AS orderId,quantity,reason,created_at AS createdAt FROM stock_movements WHERE @p IS NULL OR product_id=@p ORDER BY id DESC LIMIT 1000",("p",productId)));});
  a.MapPost("/inventory/import",async(Db db,ClaimsPrincipal u,StockInput x)=>{
   if(x.ProductId<1||x.Quantity<1)throw new ApiError(400,"Sản phẩm hoặc số lượng không hợp lệ.");var reason=Db.Clean(x.Reason,300,"Lý do");
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();var row=await Db.One(c,tx,"SELECT stock FROM products WHERE id=@id FOR UPDATE",("id",x.ProductId));var total=Db.Id(row,"stock")+x.Quantity;if(total>int.MaxValue)throw new ApiError(409,"Tồn kho vượt giới hạn.");
   await Db.Exec(c,tx,"UPDATE products SET stock=@s WHERE id=@id",("s",total),("id",x.ProductId));await Db.Exec(c,tx,"INSERT INTO stock_movements(product_id,user_id,quantity,reason) VALUES(@p,@u,@q,@r)",("p",x.ProductId),("u",Db.Actor(u)),("q",x.Quantity),("r",reason));await tx.CommitAsync();return Results.Ok(new{productId=x.ProductId,stock=total});
  }).RequireAuthorization("Admin");
  a.MapGet("/dashboard",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.One(c,null,"SELECT (SELECT COALESCE(SUM(total),0) FROM orders WHERE status='confirmed') AS revenue,(SELECT COUNT(*) FROM orders WHERE status='confirmed') AS confirmedOrders,(SELECT COUNT(*) FROM products WHERE active=1) AS activeProducts,(SELECT COUNT(*) FROM products WHERE active=1 AND stock<=5) AS lowStock"));});
  a.MapGet("/reports/sales",async(Db db,DateOnly? from,DateOnly? to)=>{if(from.HasValue&&to.HasValue&&from>to)throw new ApiError(400,"Khoảng ngày không hợp lệ.");await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT DATE(confirmed_at) AS date,COUNT(*) AS orders,SUM(total) AS revenue FROM orders WHERE status='confirmed' AND (@f IS NULL OR confirmed_at>=@f) AND (@t IS NULL OR DATE(confirmed_at)<=@t) GROUP BY DATE(confirmed_at) ORDER BY date",("f",from?.ToDateTime(TimeOnly.MinValue)),("t",to?.ToDateTime(TimeOnly.MinValue))));});
  a.MapGet("/users",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT id,username,name,role,active FROM users ORDER BY id"));}).RequireAuthorization("Admin");
  a.MapPost("/users",async(Db db,PasswordHasher<string> h,StaffInput x)=>{var name=Db.Clean(x.Name,100,"Họ tên");var username=Db.Clean(x.Username,30,"Tên đăng nhập").ToLowerInvariant();if(!Regex.IsMatch(username,@"^[a-z0-9_]{3,30}$"))throw new ApiError(400,"Tên đăng nhập không hợp lệ.");var pw=Db.Password(x.Password);await using var c=await db.Open();var id=await Db.Insert(c,null,"INSERT INTO users(username,name,password_hash,role) VALUES(@u,@n,@p,'staff')",("u",username),("n",name),("p",h.HashPassword(username,pw)));return Results.Created("/api/admin/users",new{id,username,name,role="staff",active=true});}).RequireAuthorization("Admin");
  a.MapPatch("/users/{id:long}/active",async(Db db,long id,ActiveInput x)=>{await using var c=await db.Open();if(await Db.Exec(c,null,"UPDATE users SET active=@a,token_version=token_version+1 WHERE id=@id AND role='staff'",("a",x.Active),("id",id))==0)throw new ApiError(404,"Không tìm thấy nhân viên.");return Results.NoContent();}).RequireAuthorization("Admin");
  app.MapGet("/api/customer/profile",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();return Results.Ok(await Db.One(c,null,"SELECT id,name,phone,email,address FROM customers WHERE user_id=@u",("u",Db.Actor(u))));}).RequireAuthorization("Customer").WithTags("Customer");
 }
 static async Task<IResult> Customer(Db db,CustomerInput x,long? id){
  var args=new (string,object?)[]{("n",Db.Clean(x.Name,100,"Họ tên")),("p",Db.Phone(x.Phone)),("e",Db.Email(x.Email)),("a",Db.Clean(x.Address,300,"Địa chỉ",false))};
  await using var c=await db.Open();if(id is null){var nid=await Db.Insert(c,null,"INSERT INTO customers(name,phone,email,address) VALUES(@n,@p,@e,@a)",args);return Results.Created("/api/admin/customers",new{id=nid});}
  await Db.One(c,null,"SELECT id FROM customers WHERE id=@id",("id",id));await Db.Exec(c,null,"UPDATE customers SET name=@n,phone=@p,email=@e,address=@a WHERE id=@id",[..args,("id",id)]);return Results.NoContent();
 }
}
public record CustomerInput(string? Name,string? Phone,string? Email,string? Address);
public record StockInput(long ProductId,int Quantity,string? Reason);
public record StaffInput(string? Username,string? Name,string? Password);
public record ActiveInput(bool Active);
