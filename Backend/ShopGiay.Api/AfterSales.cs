using System.Security.Claims;
using MySqlConnector;
namespace ShopGiay.Api;
public static class AfterSales{
 const string ReviewSelect="SELECT r.id,r.product_id AS productId,r.order_id AS orderId,r.rating,r.comment,r.visible,r.created_at AS createdAt,r.updated_at AS updatedAt FROM product_reviews r";
 const string NoticeSelect="SELECT id,kind,order_id AS orderId,contact_id AS contactId,message,is_read AS isRead,created_at AS createdAt FROM customer_notifications";
 const string ContactSelect="SELECT id,user_id AS userId,name,email,phone,subject,message,status,created_at AS createdAt FROM contact_messages";
 public static async Task NotifyOrder(MySqlConnection c,MySqlTransaction tx,long orderId,string kind,string message){
  await Db.Exec(c,tx,"INSERT INTO customer_notifications(user_id,kind,order_id,message) SELECT c.user_id,@k,o.id,@m FROM orders o JOIN customers c ON c.id=o.customer_id WHERE o.id=@o AND c.user_id IS NOT NULL",("o",orderId),("k",kind),("m",message));
 }
 public static async Task OperationEvent(MySqlConnection c,MySqlTransaction tx,string kind,long id,long orderId,string status){
  string? message=(kind,status) switch{
   ("deliveries","pending")=>"Đơn hàng đang được chuẩn bị giao.",("deliveries","shipping")=>"Đơn hàng đang trên đường giao.",("deliveries","delivered")=>"Đơn hàng đã được giao thành công.",("deliveries","failed")=>"Giao hàng chưa thành công. Vui lòng liên hệ cửa hàng.",
   ("payments","paid")=>"Cửa hàng đã xác nhận thanh toán.",("payments","refunded")=>"Cửa hàng đã ghi nhận hoàn tiền.",
   ("returns","approved")=>"Yêu cầu đổi trả đã được duyệt.",("returns","rejected")=>"Yêu cầu đổi trả không được duyệt.",("returns","completed")=>"Cửa hàng đã hoàn tất xử lý đổi trả.",
   ("warranties","processing")=>"Cửa hàng đang xử lý bảo hành.",("warranties","completed")=>"Cửa hàng đã hoàn tất bảo hành.",_=>null};
  if(kind=="deliveries")await Db.Exec(c,tx,"INSERT INTO delivery_events(delivery_id,status) VALUES(@id,@s)",("id",id),("s",status));
  if(message!=null)await NotifyOrder(c,tx,orderId,kind,message);
 }
 public static void Map(WebApplication app){
  app.MapGet("/api/orders/{id:long}/tracking",async(Db db,ClaimsPrincipal u,long id)=>{
   await using var c=await db.Open();await Db.One(c,null,"SELECT o.id FROM orders o JOIN customers c ON c.id=o.customer_id WHERE o.id=@o AND c.user_id=@u",("o",id),("u",Db.Actor(u)));
   var rows=await Db.Rows(c,null,"SELECT id,carrier,tracking,status,created_at AS createdAt,updated_at AS updatedAt FROM deliveries WHERE order_id=@o ORDER BY id DESC",("o",id));
   foreach(var row in rows){var events=await Db.Rows(c,null,"SELECT status,created_at AS createdAt FROM delivery_events WHERE delivery_id=@id ORDER BY id",("id",Db.Id(row)));row["events"]=events;}
   return Results.Ok(rows);
  }).RequireAuthorization("Customer").WithTags("Tracking");
  app.MapGet("/api/products/{id:long}/reviews",async(Db db,long id,int? page)=>{
   var n=page??1;if(n<1||n>10000)throw new ApiError(400,"Trang không hợp lệ.");
   await using var c=await db.Open();await Db.One(c,null,"SELECT id FROM products WHERE id=@id AND active=1",("id",id));
   var summary=await Db.One(c,null,"SELECT COUNT(*) AS total,COALESCE(AVG(rating),0) AS average FROM product_reviews WHERE product_id=@p AND visible=1",("p",id));
   var items=await Db.Rows(c,null,"SELECT id,rating,comment,created_at AS createdAt,updated_at AS updatedAt FROM product_reviews WHERE product_id=@p AND visible=1 ORDER BY id DESC LIMIT 20 OFFSET @offset",("p",id),("offset",(n-1)*20));
   return Results.Ok(new{items,total=Db.Id(summary,"total"),average=Math.Round(Db.Money(summary,"average"),1)});
  }).WithTags("Reviews");
  var reviews=app.MapGroup("/api/customer/reviews").RequireAuthorization("Customer").WithTags("Reviews");
  reviews.MapGet("/{productId:long}",async(Db db,ClaimsPrincipal u,long productId)=>{
   await using var c=await db.Open();var uid=Db.Actor(u);
   var eligible=await Eligible(c,null,uid,productId);var rows=await Db.Rows(c,null,ReviewSelect+" WHERE r.product_id=@p AND r.user_id=@u",("p",productId),("u",uid));
   return Results.Ok(new{eligible=eligible.HasValue,review=rows.FirstOrDefault()});
  });
  reviews.MapPut("/{productId:long}",async(Db db,ClaimsPrincipal u,long productId,ReviewInput x)=>{
   if(x.Rating<1||x.Rating>5)throw new ApiError(400,"Đánh giá từ 1 đến 5 sao.");
   var comment=Db.Clean(x.Comment,1000,"Nội dung",false);
   var uid=Db.Actor(u);await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
   await Db.One(c,tx,"SELECT id FROM users WHERE id=@u FOR UPDATE",("u",uid));
   var order=await Eligible(c,tx,uid,productId);if(!order.HasValue)throw new ApiError(409,"Chỉ đánh giá sản phẩm đã nhận hàng.");
   await Db.Exec(c,tx,"INSERT INTO product_reviews(product_id,user_id,order_id,rating,comment) VALUES(@p,@u,@o,@r,@m) ON DUPLICATE KEY UPDATE rating=@r,comment=@m,updated_at=UTC_TIMESTAMP(6)",("p",productId),("u",uid),("o",order),("r",x.Rating),("m",comment));
   var row=await Db.One(c,tx,ReviewSelect+" WHERE r.product_id=@p AND r.user_id=@u",("p",productId),("u",uid));await tx.CommitAsync();return Results.Ok(row);
  });
  var ar=app.MapGroup("/api/admin/reviews").RequireAuthorization("Admin").WithTags("Reviews");
  ar.MapGet("",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT r.id,r.product_id AS productId,p.name AS product,r.rating,r.comment,r.visible,r.created_at AS createdAt FROM product_reviews r JOIN products p ON p.id=r.product_id ORDER BY r.id DESC LIMIT 1000"));});
  ar.MapPatch("/{id:long}/visibility",async(Db db,long id,VisibilityInput x)=>{await using var c=await db.Open();await Db.One(c,null,"SELECT id FROM product_reviews WHERE id=@id",("id",id));await Db.Exec(c,null,"UPDATE product_reviews SET visible=@v WHERE id=@id",("id",id),("v",x.Visible));return Results.NoContent();});
  var notes=app.MapGroup("/api/customer/notifications").RequireAuthorization("Customer").WithTags("Notifications");
  notes.MapGet("",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();var uid=Db.Actor(u);return Results.Ok(new{items=await Db.Rows(c,null,NoticeSelect+" WHERE user_id=@u ORDER BY id DESC LIMIT 100",("u",uid)),unread=Db.Id(await Db.One(c,null,"SELECT COUNT(*) AS n FROM customer_notifications WHERE user_id=@u AND is_read=0",("u",uid)),"n")});});
  notes.MapGet("/count",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();return Results.Ok(new{unread=Db.Id(await Db.One(c,null,"SELECT COUNT(*) AS n FROM customer_notifications WHERE user_id=@u AND is_read=0",("u",Db.Actor(u))),"n")});});
  notes.MapPatch("/{id:long}/read",async(Db db,ClaimsPrincipal u,long id)=>{await using var c=await db.Open();var uid=Db.Actor(u);await Db.One(c,null,"SELECT id FROM customer_notifications WHERE id=@id AND user_id=@u",("id",id),("u",uid));await Db.Exec(c,null,"UPDATE customer_notifications SET is_read=1 WHERE id=@id AND user_id=@u",("id",id),("u",uid));return Results.NoContent();});
  notes.MapPost("/read-all",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();await Db.Exec(c,null,"UPDATE customer_notifications SET is_read=1 WHERE user_id=@u AND is_read=0",("u",Db.Actor(u)));return Results.NoContent();});
  var cc=app.MapGroup("/api/customer/contacts/{id:long}").RequireAuthorization("Customer").WithTags("Support");
  cc.MapGet("",(Db db,ClaimsPrincipal u,long id)=>Thread(db,id,Db.Actor(u)));
  cc.MapPost("/replies",(Db db,ClaimsPrincipal u,long id,ReplyInput x)=>Reply(db,u,id,x,false));
  var ac=app.MapGroup("/api/admin/contacts/{id:long}").RequireAuthorization("Staff").WithTags("Support");
  ac.MapGet("",(Db db,long id)=>Thread(db,id,null));
  ac.MapPost("/replies",(Db db,ClaimsPrincipal u,long id,ReplyInput x)=>Reply(db,u,id,x,true));
  ac.MapPatch("/close",async(Db db,long id)=>{
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
   var row=await Db.One(c,tx,"SELECT user_id,status FROM contact_messages WHERE id=@id FOR UPDATE",("id",id));
   if(Db.Text(row,"status")=="closed")throw new ApiError(409,"Yêu cầu đã đóng.");
   await Db.Exec(c,tx,"UPDATE contact_messages SET status='closed' WHERE id=@id",("id",id));
   await Db.Exec(c,tx,"INSERT INTO customer_notifications(user_id,kind,contact_id,message) VALUES(@u,'support',@id,'Yêu cầu hỗ trợ đã được đóng.')",("u",Db.Id(row,"user_id")),("id",id));await tx.CommitAsync();return Results.NoContent();
  });
 }
 static async Task<long?> Eligible(MySqlConnection c,MySqlTransaction? tx,long uid,long product){
  var rows=await Db.Rows(c,tx,"SELECT o.id FROM orders o JOIN customers c ON c.id=o.customer_id JOIN order_items i ON i.order_id=o.id JOIN products p ON p.id=i.product_id WHERE c.user_id=@u AND i.product_id=@p AND p.active=1 AND o.status='confirmed' AND EXISTS(SELECT 1 FROM deliveries d WHERE d.order_id=o.id AND d.status='delivered') ORDER BY o.id DESC LIMIT 1",("u",uid),("p",product));return rows.Count==0?null:Db.Id(rows[0]);
 }
 static async Task<IResult> Thread(Db db,long id,long? uid){await using var c=await db.Open();var row=await Db.One(c,null,ContactSelect+" WHERE id=@id AND (@u IS NULL OR user_id=@u)",("id",id),("u",uid));row.Remove("userId");row["replies"]=await Db.Rows(c,null,"SELECT id,author_type AS authorType,message,created_at AS createdAt FROM contact_replies WHERE contact_id=@id ORDER BY id",("id",id));return Results.Ok(row);}
 static async Task<IResult> Reply(Db db,ClaimsPrincipal u,long id,ReplyInput x,bool staff){
  var msg=Db.Clean(x.Message,1000,"Nội dung");var uid=Db.Actor(u);await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
  var row=await Db.One(c,tx,"SELECT user_id,status FROM contact_messages WHERE id=@id AND (@staff=1 OR user_id=@u) FOR UPDATE",("id",id),("staff",staff),("u",uid));
  if(Db.Text(row,"status")=="closed")throw new ApiError(409,"Yêu cầu đã đóng. Vui lòng tạo yêu cầu mới.");
  if(Db.Id(await Db.One(c,tx,"SELECT COUNT(*) AS n FROM contact_replies WHERE contact_id=@id",("id",id)),"n")>=100)throw new ApiError(409,"Yêu cầu đã đạt giới hạn trao đổi.");
  var rid=await Db.Insert(c,tx,"INSERT INTO contact_replies(contact_id,author_id,author_type,message) VALUES(@id,@u,@t,@m)",("id",id),("u",uid),("t",staff?"staff":"customer"),("m",msg));
  await Db.Exec(c,tx,"UPDATE contact_messages SET status=@s WHERE id=@id",("s",staff?"answered":"open"),("id",id));
  if(staff)await Db.Exec(c,tx,"INSERT INTO customer_notifications(user_id,kind,contact_id,message) VALUES(@u,'support',@id,'Cửa hàng đã phản hồi yêu cầu hỗ trợ.')",("u",Db.Id(row,"user_id")),("id",id));
  await tx.CommitAsync();return Results.Created("/api/"+(staff?"admin":"customer")+"/contacts/"+id,new{id=rid,authorType=staff?"staff":"customer",message=msg});
 }
}
public record ReviewInput(int Rating,string? Comment);
public record VisibilityInput(bool Visible);
public record ReplyInput(string? Message);
