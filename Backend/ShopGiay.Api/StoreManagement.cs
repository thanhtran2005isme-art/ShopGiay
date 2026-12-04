using System.Globalization;
using System.Security.Claims;
using System.Text.RegularExpressions;
using MySqlConnector;
namespace ShopGiay.Api;
public static class StoreManagement{
 const string Settings="SELECT store_name AS storeName,tagline,announcement,hotline,email,address,banner_enabled AS bannerEnabled,banner_title AS bannerTitle,banner_description AS bannerDescription,banner_image AS bannerImage,banner_button AS bannerButton,banner_link AS bannerLink,updated_at AS updatedAt FROM store_settings WHERE id=1";
 public static void Map(WebApplication app){
  app.MapGet("/api/store/settings",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.One(c,null,Settings));}).WithTags("Store settings");
  var admin=app.MapGroup("/api/admin").RequireAuthorization("Admin").WithTags("Store management");
  admin.MapGet("/store/settings",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.One(c,null,Settings));});
  admin.MapPut("/store/settings",Save);
  admin.MapGet("/reports/finance",Report);
  admin.MapGet("/expenses",async(Db db,string? from,string? to)=>{
   var range=Range(from,to);await using var c=await db.Open();
   return Results.Ok(await Db.Rows(c,null,"SELECT id,expense_date AS expenseDate,category,amount,description,created_at AS createdAt,voided_at AS voidedAt FROM operating_expenses WHERE expense_date>=@f AND expense_date<=@t ORDER BY expense_date DESC,id DESC",("f",range.From.ToDateTime(TimeOnly.MinValue)),("t",range.To.ToDateTime(TimeOnly.MinValue))));
  });
  admin.MapPost("/expenses",async(Db db,ClaimsPrincipal u,ExpenseInput x)=>{
   if(!DateOnly.TryParseExact(x.ExpenseDate,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out var d)||d.Year<2000||d.Year>2100||x.Category is not ("rent" or "salary" or "utilities" or "marketing" or "shipping" or "other")||x.Amount<=0||x.Amount>999999999999999m||decimal.Truncate(x.Amount)!=x.Amount)throw new ApiError(400,"Chi phí không hợp lệ.");
   await using var c=await db.Open();var id=await Db.Insert(c,null,"INSERT INTO operating_expenses(expense_date,category,amount,description,created_by) VALUES(@d,@k,@a,@m,@u)",("d",d.ToDateTime(TimeOnly.MinValue)),("k",x.Category),("a",x.Amount),("m",Db.Clean(x.Description,300,"Nội dung")),("u",Db.Actor(u)));return Results.Created("/api/admin/expenses",new{id});
  });
  admin.MapPatch("/expenses/{id:long}/void",async(Db db,ClaimsPrincipal u,long id)=>{
   await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();
   var row=await Db.One(c,tx,"SELECT voided_at FROM operating_expenses WHERE id=@id FOR UPDATE",("id",id));
   if(row["voided_at"] is not null)throw new ApiError(409,"Chi phí đã được hủy.");
   await Db.Exec(c,tx,"UPDATE operating_expenses SET voided_at=UTC_TIMESTAMP(6),voided_by=@u WHERE id=@id",("u",Db.Actor(u)),("id",id));await tx.CommitAsync();return Results.NoContent();
  });
 }
 static async Task<IResult> Save(Db db,ClaimsPrincipal u,StoreInput x){
  var phone=Db.Clean(x.Hotline,20,"Hotline",false);if(phone.Length>0&&!Regex.IsMatch(phone,@"^[0-9+(). -]{8,20}$"))throw new ApiError(400,"Hotline không hợp lệ.");
  if(x.BannerLink is not ("home.html#san-pham" or "about.html" or "contact.html"))throw new ApiError(400,"Liên kết banner không hợp lệ.");
  await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();
  var image=Db.Clean(x.BannerImage,2048,"Ảnh banner",false);
  if(!string.IsNullOrEmpty(x.ImageData))image=await ProductImages.Store(c,tx,x.ImageData);
  else if(Regex.IsMatch(image,@"^/api/images/[a-f0-9]{32}$"))await Db.One(c,tx,"SELECT id FROM product_images WHERE id=@id",("id",image[12..]));
  else if(image.Length>0&&!Regex.IsMatch(image,@"^/?assets/images/[a-zA-Z0-9_.-]+\.(svg|png|jpg|jpeg|webp)$")&&!(Uri.TryCreate(image,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&string.IsNullOrEmpty(uri.UserInfo)))throw new ApiError(400,"Ảnh banner không hợp lệ.");
  await Db.Exec(c,tx,"UPDATE store_settings SET store_name=@n,tagline=@tag,announcement=@ann,hotline=@p,email=@e,address=@a,banner_enabled=@on,banner_title=@title,banner_description=@desc,banner_image=@img,banner_button=@btn,banner_link=@link,updated_at=UTC_TIMESTAMP(6),updated_by=@u WHERE id=1",("n",Db.Clean(x.StoreName,80,"Tên cửa hàng")),("tag",Db.Clean(x.Tagline,150,"Slogan")),("ann",Db.Clean(x.Announcement,200,"Thông báo",false)),("p",phone),("e",Db.Email(x.Email)),("a",Db.Clean(x.Address,300,"Địa chỉ",false)),("on",x.BannerEnabled),("title",Db.Clean(x.BannerTitle,120,"Tiêu đề banner")),("desc",Db.Clean(x.BannerDescription,500,"Mô tả banner")),("img",image),("btn",Db.Clean(x.BannerButton,50,"Nút banner")),("link",x.BannerLink),("u",Db.Actor(u)));
  var result=await Db.One(c,tx,Settings);await tx.CommitAsync();return Results.Ok(result);
 }
 public static async Task SnapshotCost(MySqlConnection c,MySqlTransaction tx,long id){
  // Latest received receipt for exact SKU (or unvarianted product). Unknown remains NULL.
  await Db.Exec(c,tx,"UPDATE order_item_variants v SET v.unit_cost=(SELECT r.unit_cost FROM receipts r WHERE r.product_id=v.product_id AND r.variant_id=v.variant_id AND r.status='received' ORDER BY r.updated_at DESC,r.id DESC LIMIT 1) WHERE v.order_id=@o",("o",id));
  await Db.Exec(c,tx,"UPDATE order_items i SET i.unit_cost=(SELECT r.unit_cost FROM receipts r WHERE r.product_id=i.product_id AND r.variant_id IS NULL AND r.status='received' ORDER BY r.updated_at DESC,r.id DESC LIMIT 1) WHERE i.order_id=@o AND NOT EXISTS(SELECT 1 FROM order_item_variants v WHERE v.order_id=i.order_id AND v.product_id=i.product_id)",("o",id));
 }
 static (DateOnly From,DateOnly To,DateTime Start,DateTime End) Range(string? from,string? to){
  var today=DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));var f=today.AddDays(-29);var t=today;
  if(from!=null&&!DateOnly.TryParseExact(from,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out f)||to!=null&&!DateOnly.TryParseExact(to,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out t)||f.Year<2000||t.Year>2100||f>t||t.DayNumber-f.DayNumber>365)throw new ApiError(400,"Khoảng ngày không hợp lệ (tối đa 366 ngày).");
  return(f,t,f.ToDateTime(TimeOnly.MinValue).AddHours(-7),t.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7));
 }
 static async Task<IResult> Report(Db db,string? from,string? to){
  var range=Range(from,to);await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead);
  var args=new (string,object?)[]{("f",range.Start),("t",range.End)};
  const string cohort="o.status='confirmed' AND o.confirmed_at>=@f AND o.confirmed_at<@t";
  // Cohort net totals reflect current settlement, not cash flow on transaction date.
  var orders=await Db.Rows(c,tx,"SELECT o.id,o.customer_id AS customerId,DATE(DATE_ADD(o.confirmed_at,INTERVAL 7 HOUR)) AS day,o.total,o.discount,COALESCE((SELECT SUM(p.amount) FROM payments p WHERE p.order_id=o.id AND p.status='paid'),0) AS paid,COALESCE((SELECT SUM(r.refund_amount) FROM returns r WHERE r.order_id=o.id AND r.status='completed'),0) AS partialRefund,CASE WHEN NOT EXISTS(SELECT 1 FROM payments p WHERE p.order_id=o.id AND p.status<>'refunded') AND EXISTS(SELECT 1 FROM payments p WHERE p.order_id=o.id AND p.status='refunded') THEN o.total ELSE 0 END AS fullRefund FROM orders o WHERE "+cohort,args);
  decimal sales=orders.Sum(o=>Db.Money(o,"total")),discount=orders.Sum(o=>Db.Money(o,"discount")),refunds=orders.Sum(o=>Db.Money(o,"partialRefund")+Db.Money(o,"fullRefund")),collected=orders.Sum(o=>Db.Money(o,"paid")-Db.Money(o,"partialRefund"));
  var net=sales-refunds;
  var daily=orders.GroupBy(o=>Convert.ToDateTime(o["day"]).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture)).OrderBy(g=>g.Key).Select(g=>new{date=g.Key,orders=g.Count(),sales=g.Sum(o=>Db.Money(o,"total")),refunds=g.Sum(o=>Db.Money(o,"partialRefund")+Db.Money(o,"fullRefund")),collected=g.Sum(o=>Db.Money(o,"paid")-Db.Money(o,"partialRefund"))}).ToList();
  var costs=await Db.One(c,tx,"WITH sale_cost_lines AS (SELECT i.order_id,i.product_id,NULL AS variant_id,i.quantity,i.unit_cost FROM order_items i JOIN orders o ON o.id=i.order_id WHERE "+cohort+" AND NOT EXISTS(SELECT 1 FROM order_item_variants v WHERE v.order_id=i.order_id AND v.product_id=i.product_id) UNION ALL SELECT v.order_id,v.product_id,v.variant_id,v.quantity,v.unit_cost FROM order_item_variants v JOIN orders o ON o.id=v.order_id WHERE "+cohort+"), netlines AS (SELECT l.unit_cost,GREATEST(0,l.quantity-COALESCE((SELECT SUM(r.quantity) FROM returns r WHERE r.order_id=l.order_id AND r.product_id=l.product_id AND r.variant_id <=> l.variant_id AND r.status='completed' AND r.restocked=1),0)) AS qty FROM sale_cost_lines l) SELECT COALESCE(SUM(IFNULL(unit_cost,0)*qty),0) AS knownCost,COALESCE(SUM(IF(unit_cost IS NULL,qty,0)),0) AS unknownUnits FROM netlines",args);
  decimal known=Db.Money(costs,"knownCost");long unknown=Db.Id(costs,"unknownUnits");
  var purchases=Db.Money(await Db.One(c,tx,"SELECT COALESCE(SUM(amount),0) AS n FROM receipts WHERE status='received' AND updated_at>=@f AND updated_at<@t",args),"n");
  var expenses=Db.Money(await Db.One(c,tx,"SELECT COALESCE(SUM(amount),0) AS n FROM operating_expenses WHERE voided_at IS NULL AND expense_date>=@f AND expense_date<=@t",("f",range.From.ToDateTime(TimeOnly.MinValue)),("t",range.To.ToDateTime(TimeOnly.MinValue))),"n");
  var ranking=await Db.Rows(c,tx,"SELECT i.product_id AS productId,MAX(i.code) AS code,MAX(i.name) AS name,SUM(i.quantity) AS quantity,SUM(i.price*i.quantity) AS grossValue FROM order_items i JOIN orders o ON o.id=i.order_id WHERE "+cohort+" GROUP BY i.product_id ORDER BY quantity DESC,i.product_id LIMIT 50",args);
  var customers=await Db.One(c,tx,"SELECT COUNT(*) AS buyers,COALESCE(SUM(first_date>=@f),0) AS firstTime,COALESCE(SUM(first_date<@f),0) AS `returning` FROM (SELECT customer_id,MIN(confirmed_at) AS first_date FROM orders WHERE status='confirmed' GROUP BY customer_id HAVING SUM(confirmed_at>=@f AND confirmed_at<@t)>0) x",args);
  await tx.CommitAsync();return Results.Ok(new{from=range.From.ToString("yyyy-MM-dd"),to=range.To.ToString("yyyy-MM-dd"),orders=orders.Count,sales,discount,refunds,netSales=net,netCollected=collected,knownCost=known,unknownCostUnits=unknown,purchases,operatingExpenses=expenses,grossProfit=unknown==0?net-known:(decimal?)null,estimatedProfit=unknown==0?net-known-expenses:(decimal?)null,customers,daily,ranking});
 }
}
public record StoreInput(string? StoreName,string? Tagline,string? Announcement,string? Hotline,string? Email,string? Address,bool BannerEnabled,string? BannerTitle,string? BannerDescription,string? BannerImage,string? BannerButton,string? BannerLink,string? ImageData=null);
public record ExpenseInput(string? ExpenseDate,string? Category,decimal Amount,string? Description);
