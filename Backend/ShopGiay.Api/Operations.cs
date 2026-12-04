using System.Security.Claims;
using System.Text.RegularExpressions;
using MySqlConnector;
namespace ShopGiay.Api;
public static class Operations{
 static readonly Dictionary<string,string> Prefix=new(){{"suppliers","NCC"},{"receipts","PN"},{"payments","TT"},{"deliveries","GH"},{"warranties","BH"},{"returns","DT"}};
 static string Code(string k)=>Prefix[k]+Guid.NewGuid().ToString("N").ToUpperInvariant();
 static readonly Dictionary<string,string> Select=new(){
  ["suppliers"]="SELECT id,code,name,phone,email,address,note,status,created_at AS createdAt,updated_at AS updatedAt FROM suppliers",
  ["receipts"]="SELECT r.id,r.code,r.supplier_id AS supplierId,s.name AS supplier,r.product_id AS productId,p.name AS product,r.variant_id AS variantId,v.sku,r.quantity,r.unit_cost AS unitCost,r.amount,r.status,r.note,r.created_at AS createdAt,r.updated_at AS updatedAt FROM receipts r JOIN suppliers s ON s.id=r.supplier_id JOIN products p ON p.id=r.product_id LEFT JOIN product_variants v ON v.id=r.variant_id",
  ["payments"]="SELECT r.id,r.code,r.order_id AS orderId,o.code AS orderCode,o.shipping_name AS customer,r.method,r.amount,r.status,r.note,r.created_at AS createdAt,r.updated_at AS updatedAt FROM payments r JOIN orders o ON o.id=r.order_id",
  ["deliveries"]="SELECT r.id,r.code,r.order_id AS orderId,o.code AS orderCode,o.shipping_name AS customer,r.address,r.carrier,r.tracking,r.status,r.note,r.created_at AS createdAt,r.updated_at AS updatedAt FROM deliveries r JOIN orders o ON o.id=r.order_id",
  ["warranties"]="SELECT r.id,r.code,r.order_id AS orderId,o.code AS orderCode,o.shipping_name AS customer,r.product_id AS productId,r.variant_id AS variantId,v.sku,v.size,v.color,i.name AS product,r.serial,r.months,r.start_at AS start,r.expiry,r.status,r.note,r.created_at AS createdAt,r.updated_at AS updatedAt FROM warranties r JOIN orders o ON o.id=r.order_id JOIN order_items i ON i.order_id=r.order_id AND i.product_id=r.product_id LEFT JOIN order_item_variants v ON v.order_id=r.order_id AND v.variant_id=r.variant_id",
  ["returns"]="SELECT r.id,r.code,r.order_id AS orderId,o.code AS orderCode,o.shipping_name AS customer,r.product_id AS productId,r.variant_id AS variantId,v.sku,v.size,v.color,i.name AS product,r.restocked,r.refund_amount AS refundAmount,r.quantity,r.reason,r.amount,r.status,r.note,r.created_at AS createdAt,r.updated_at AS updatedAt FROM returns r JOIN orders o ON o.id=r.order_id JOIN order_items i ON i.order_id=r.order_id AND i.product_id=r.product_id LEFT JOIN order_item_variants v ON v.order_id=r.order_id AND v.variant_id=r.variant_id"
 };
 public static void Map(WebApplication app){
  foreach(var k in Prefix.Keys){var kind=k;var a=app.MapGroup("/api/admin/"+kind).RequireAuthorization("Staff").WithTags(kind);
   a.MapGet("",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,Select[kind]+" ORDER BY id DESC LIMIT 1000"));});
   a.MapGet("/{id:long}",async(Db db,long id)=>{await using var c=await db.Open();return Results.Ok(await Read(c,null,kind,id));});
   a.MapPost("",(Db db,OperationInput x)=>Create(db,kind,x)).RequireAuthorization("Admin");
   a.MapPatch("/{id:long}/status",(Db db,ClaimsPrincipal u,long id,OperationStatusInput x)=>Change(db,u,kind,id,x)).RequireAuthorization("Admin");
  }
  app.MapPut("/api/admin/suppliers/{id:long}",(Db db,long id,OperationInput x)=>Supplier(db,x,id)).RequireAuthorization("Admin").WithTags("suppliers");
 }
 static Task<Dictionary<string,object?>> Read(MySqlConnection c,MySqlTransaction? tx,string k,long id)=>Db.One(c,tx,Select[k]+" WHERE "+(k=="suppliers"?"id":"r.id")+"=@id",("id",id));
 static async Task<Dictionary<string,object?>> Confirmed(MySqlConnection c,MySqlTransaction tx,long id){var o=await Db.One(c,tx,"SELECT * FROM orders WHERE id=@id FOR UPDATE",("id",id));if(Db.Text(o,"status")!="confirmed")throw new ApiError(409,"Đơn hàng phải được xác nhận.");return o;}
 static async Task<IResult> Supplier(Db db,OperationInput x,long? id){
  var phone=Db.Clean(x.Phone,20,"Điện thoại");if(!Regex.IsMatch(phone,@"^[0-9+(). -]{8,20}$"))throw new ApiError(400,"Điện thoại không hợp lệ.");
  var args=new (string,object?)[]{("n",Db.Clean(x.Name,100,"Nhà cung cấp")),("p",phone),("e",Db.Email(x.Email)),("a",Db.Clean(x.Address,300,"Địa chỉ",false)),("note",Db.Clean(x.Note,300,"Ghi chú",false))};
  await using var c=await db.Open();if(id.HasValue){await Read(c,null,"suppliers",id.Value);await Db.Exec(c,null,"UPDATE suppliers SET name=@n,phone=@p,email=@e,address=@a,note=@note,updated_at=UTC_TIMESTAMP(6) WHERE id=@id",[..args,("id",id)]);return Results.Ok(await Read(c,null,"suppliers",id.Value));}
  var nid=await Db.Insert(c,null,"INSERT INTO suppliers(code,name,phone,email,address,note) VALUES(@code,@n,@p,@e,@a,@note)",[..args,("code",Code("suppliers"))]);return Results.Created("/api/admin/suppliers/"+nid,await Read(c,null,"suppliers",nid));
 }
 static async Task<IResult> Create(Db db,string k,OperationInput x){
  if(k=="suppliers")return await Supplier(db,x,null);
  await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
  var common=new (string,object?)[]{("code",Code(k)),("note",Db.Clean(x.Note,300,"Ghi chú",false))};long id;
  if(k=="receipts"){
   if(x.SupplierId<1||x.ProductId<1||x.Quantity<1||x.UnitCost<1||x.UnitCost>999999999999999m||decimal.Truncate(x.UnitCost)!=x.UnitCost||x.UnitCost*x.Quantity>999999999999999999m)throw new ApiError(400,"Phiếu nhập không hợp lệ.");
   var supplier=await Db.One(c,tx,"SELECT status FROM suppliers WHERE id=@id FOR UPDATE",("id",x.SupplierId));if(Db.Text(supplier,"status")!="active")throw new ApiError(409,"Nhà cung cấp đã ngừng hợp tác.");
   await Variants.Lock(c,tx,x.ProductId);if(x.VariantId.HasValue)await Variants.Find(c,tx,x.ProductId,x.VariantId.Value);else if(await Variants.Has(c,tx,x.ProductId))throw new ApiError(400,"Phải chọn SKU.");
   id=await Db.Insert(c,tx,"INSERT INTO receipts(code,supplier_id,product_id,variant_id,quantity,unit_cost,amount,note) VALUES(@code,@s,@p,@v,@q,@cost,@amount,@note)",[..common,("s",x.SupplierId),("p",x.ProductId),("v",x.VariantId),("q",x.Quantity),("cost",x.UnitCost),("amount",x.Quantity*x.UnitCost)]);
  }else{
   var o=await Confirmed(c,tx,x.OrderId);var args=( (string,object?)[] ) [..common,("o",x.OrderId)];
   if(k=="payments"){
    if(x.Method is not ("cash" or "transfer" or "cod"))throw new ApiError(400,"Phương thức không hợp lệ.");
    if(o["payment_method"] is not null&&Db.Text(o,"payment_method")!=x.Method)throw new ApiError(409,"Phương thức không khớp lựa chọn của khách.");
    if((await Db.Rows(c,tx,"SELECT id FROM payments WHERE order_id=@o AND status<>'refunded'",("o",x.OrderId))).Count>0)throw new ApiError(409,"Đơn đã có thanh toán chưa hoàn.");
    id=await Db.Insert(c,tx,"INSERT INTO payments(code,order_id,method,amount,note) VALUES(@code,@o,@m,@a,@note)",[..args,("m",x.Method),("a",Db.Money(o,"total"))]);
   }else if(k=="deliveries"){
    id=await Db.Insert(c,tx,"INSERT INTO deliveries(code,order_id,address,carrier,tracking,note) VALUES(@code,@o,@a,@c,@t,@note)",[..args,("a",Db.Clean(x.Address??Db.Text(o,"shipping_address"),300,"Địa chỉ")),("c",Db.Clean(x.Carrier,100,"Đơn vị giao hàng")),("t",Db.Clean(x.Tracking,80,"Mã vận đơn"))]);
   }else{
    var item=await Db.One(c,tx,"SELECT quantity,price FROM order_items WHERE order_id=@o AND product_id=@p",("o",x.OrderId),("p",x.ProductId));var bought=Db.Id(item,"quantity");
    var variants=await Db.Rows(c,tx,"SELECT variant_id,quantity FROM order_item_variants WHERE order_id=@o AND product_id=@p ORDER BY variant_id",("o",x.OrderId),("p",x.ProductId));
    long? variantId=x.VariantId;long variantBought=bought;
    if(variants.Count>0){
     if(!variantId.HasValue&&variants.Count==1)variantId=Db.Id(variants[0],"variant_id");
     var selected=variants.FirstOrDefault(v=>Db.Id(v,"variant_id")==variantId);
     if(selected is null)throw new ApiError(400,"Chọn đúng SKU đã mua.");
     variantBought=Db.Id(selected,"quantity");
    }else if(variantId.HasValue)throw new ApiError(400,"Đơn này không có SKU.");
    if(k=="warranties"){
     if(x.Months<1||x.Months>60)throw new ApiError(400,"Bảo hành từ 1 đến 60 tháng.");
     var count=Db.Id(await Db.One(c,tx,"SELECT COUNT(*) AS n FROM warranties WHERE order_id=@o AND product_id=@p",("o",x.OrderId),("p",x.ProductId)),"n");if(count>=bought)throw new ApiError(409,"Đã lập đủ phiếu bảo hành.");
     var skuCount=Db.Id(await Db.One(c,tx,"SELECT COUNT(*) AS n FROM warranties WHERE order_id=@o AND product_id=@p AND (variant_id <=> @v OR variant_id IS NULL)",("o",x.OrderId),("p",x.ProductId),("v",variantId)),"n");if(skuCount>=variantBought)throw new ApiError(409,"Đã lập đủ bảo hành cho SKU.");
     var start=Convert.ToDateTime(o["confirmed_at"]);id=await Db.Insert(c,tx,"INSERT INTO warranties(code,order_id,product_id,variant_id,serial,months,start_at,expiry,note) VALUES(@code,@o,@p,@v,@s,@m,@start,@expiry,@note)",[..args,("p",x.ProductId),("v",variantId),("s",Db.Clean(x.Serial,80,"Mã bảo hành").ToUpperInvariant()),("m",x.Months),("start",start),("expiry",start.AddMonths(x.Months))]);
    }else{
     if(x.Quantity<1)throw new ApiError(400,"Số lượng không hợp lệ.");var used=Db.Id(await Db.One(c,tx,"SELECT COALESCE(SUM(quantity),0) AS n FROM returns WHERE order_id=@o AND product_id=@p AND status<>'rejected'",("o",x.OrderId),("p",x.ProductId)),"n");if(used+x.Quantity>bought)throw new ApiError(409,"Vượt số lượng đã mua.");
     var skuUsed=Db.Id(await Db.One(c,tx,"SELECT COALESCE(SUM(quantity),0) AS n FROM returns WHERE order_id=@o AND product_id=@p AND status<>'rejected' AND (variant_id <=> @v OR variant_id IS NULL)",("o",x.OrderId),("p",x.ProductId),("v",variantId)),"n");if(skuUsed+x.Quantity>variantBought)throw new ApiError(409,"Vượt số lượng SKU đã mua.");
     id=await Db.Insert(c,tx,"INSERT INTO returns(code,order_id,product_id,variant_id,quantity,reason,amount,note) VALUES(@code,@o,@p,@v,@q,@r,@a,@note)",[..args,("p",x.ProductId),("v",variantId),("q",x.Quantity),("r",Db.Clean(x.Reason,300,"Lý do")),("a",decimal.Floor(Db.Money(item,"price")*(Db.Money(o,"total")/(o["subtotal"] is null?Db.Money(o,"total"):Db.Money(o,"subtotal"))))*x.Quantity)]);
    }
   }
  }
  if(k=="deliveries")await AfterSales.OperationEvent(c,tx,k,id,x.OrderId,"pending");
  var record=await Read(c,tx,k,id);await tx.CommitAsync();return Results.Created("/api/admin/"+k+"/"+id,record);
 }
 static bool Allowed(string k,string s,string? n)=>(k,s,n) switch{
  ("suppliers","active","inactive") or ("suppliers","inactive","active") or ("receipts","draft","received") or ("receipts","draft","cancelled") or ("payments","pending","paid") or ("payments","paid","refunded") or ("deliveries","pending","shipping") or ("deliveries","pending","failed") or ("deliveries","shipping","delivered") or ("deliveries","shipping","failed") or ("deliveries","failed","shipping") or ("warranties","active","processing") or ("warranties","active","expired") or ("warranties","processing","completed") or ("warranties","completed","processing") or ("warranties","completed","expired") or ("returns","pending","approved") or ("returns","pending","rejected") or ("returns","approved","completed")=>true,_=>false};
 static async Task<IResult> Change(Db db,ClaimsPrincipal u,string k,long id,OperationStatusInput x){
  var next=x.Status;
  if((x.Restock.HasValue||x.RefundAmount.HasValue)&&(k!="returns"||next!="completed"))throw new ApiError(400,"Chỉ dùng thông tin hoàn trả khi hoàn tất đổi trả.");
  await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);
  if(k is not ("suppliers" or "receipts")){var link=await Db.One(c,tx,"SELECT order_id FROM "+k+" WHERE id=@id",("id",id));await Confirmed(c,tx,Db.Id(link,"order_id"));}
  var row=await Db.One(c,tx,"SELECT * FROM "+k+" WHERE id=@id FOR UPDATE",("id",id));if(!Allowed(k,Db.Text(row,"status"),next))throw new ApiError(409,"Không thể chuyển trạng thái.");
  if(k=="receipts"&&next=="received"){
   var supplier=await Db.One(c,tx,"SELECT status FROM suppliers WHERE id=@id FOR UPDATE",("id",Db.Id(row,"supplier_id")));
   if(Db.Text(supplier,"status")!="active")throw new ApiError(409,"Nhà cung cấp đã ngừng hợp tác.");
   await Variants.Adjust(c,tx,Db.Id(row,"product_id"),row["variant_id"] is null?null:Db.Id(row,"variant_id"),Db.Id(row,"quantity"),Db.Actor(u),"Nhập phiếu "+Db.Text(row,"code"));
  }
  if(k=="warranties"){
   var expired=Convert.ToDateTime(row["expiry"])<=DateTime.UtcNow;
   if(next=="processing"&&expired)throw new ApiError(409,"Đã hết thời hạn bảo hành.");
   if(next=="expired"&&!expired)throw new ApiError(409,"Phiếu vẫn còn thời hạn bảo hành.");
  }
  if(k=="returns"&&next=="completed"){
   var amount=x.RefundAmount??0m;var orderId=Db.Id(row,"order_id");var productId=Db.Id(row,"product_id");long? variantId=row["variant_id"] is null?null:Db.Id(row,"variant_id");
   if(amount<0||amount>Db.Money(row,"amount")||decimal.Truncate(amount)!=amount)throw new ApiError(400,"Tiền hoàn không hợp lệ.");
   if(amount>0){
    var paid=Db.Money(await Db.One(c,tx,"SELECT COALESCE(SUM(amount),0) AS n FROM payments WHERE order_id=@o AND status='paid'",("o",orderId)),"n");
    var refunded=Db.Money(await Db.One(c,tx,"SELECT COALESCE(SUM(refund_amount),0) AS n FROM returns WHERE order_id=@o AND status='completed'",("o",orderId)),"n");
    if(amount>paid-refunded)throw new ApiError(409,"Tiền hoàn vượt số tiền đã thu còn lại.");
   }
   if(x.Restock==true){
    if(!variantId.HasValue&&(await Db.Rows(c,tx,"SELECT variant_id FROM order_item_variants WHERE order_id=@o AND product_id=@p",("o",orderId),("p",productId))).Count>0)throw new ApiError(409,"Hồ sơ cũ chưa xác định SKU, không thể tự hoàn kho.");
    await Variants.Adjust(c,tx,productId,variantId,Db.Id(row,"quantity"),Db.Actor(u),"Đổi trả "+Db.Text(row,"code"),orderId,legacy:true);
   }
   await Db.Exec(c,tx,"UPDATE returns SET restocked=@r,refund_amount=@a WHERE id=@id",("r",x.Restock==true),("a",amount),("id",id));
  }
  if(k=="payments"&&next=="refunded"){
   var refunds=Db.Money(await Db.One(c,tx,"SELECT COALESCE(SUM(refund_amount),0) AS n FROM returns WHERE order_id=@o AND status='completed'",("o",Db.Id(row,"order_id"))),"n");
   if(refunds>0)throw new ApiError(409,"Đơn đã hoàn tiền qua đổi trả; không thể ghi nhận hoàn toàn bộ lần nữa.");
  }
  await Db.Exec(c,tx,"UPDATE "+k+" SET status=@s,updated_at=UTC_TIMESTAMP(6) WHERE id=@id",("s",next),("id",id));if(k is not ("suppliers" or "receipts"))await AfterSales.OperationEvent(c,tx,k,id,Db.Id(row,"order_id"),next!);var result=await Read(c,tx,k,id);await tx.CommitAsync();return Results.Ok(result);
 }
 public static async Task GuardCancel(MySqlConnection c,MySqlTransaction tx,long orderId){
  foreach(var k in new[]{"payments","deliveries","warranties","returns"})if((await Db.Rows(c,tx,"SELECT id FROM "+k+" WHERE order_id=@o"+(k=="payments"?" AND status<>'refunded'":k=="returns"?" AND status<>'rejected'":"")+" LIMIT 1",("o",orderId))).Count>0)throw new ApiError(409,"Đơn có hồ sơ nghiệp vụ liên quan; không thể hủy trực tiếp.");
 }
}
public record OperationInput(string? Name,string? Phone,string? Email,string? Address,string? Note,long SupplierId,long ProductId,long? VariantId,int Quantity,decimal UnitCost,long OrderId,string? Method,string? Carrier,string? Tracking,string? Serial,int Months,string? Reason);

public record OperationStatusInput(string? Status,bool? Restock=null,decimal? RefundAmount=null);
