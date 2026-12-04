using System.Security.Claims;
using System.Text.RegularExpressions;
namespace ShopGiay.Api;
public static class Catalog{
 const string ProductSelect="SELECT p.id,p.code,p.name,p.brand_id AS brandId,b.name AS brand,p.category_id AS categoryId,c.name AS type,p.price,p.stock,p.active,p.description,p.image,EXISTS(SELECT 1 FROM product_variants v WHERE v.product_id=p.id) AS hasVariants FROM products p JOIN brands b ON b.id=p.brand_id JOIN categories c ON c.id=p.category_id";
 public static void Map(WebApplication app){
  var catalog=app.MapGroup("/api").WithTags("Catalog");
  catalog.MapGet("/products",(Db db,string? q,long? brandId,long? categoryId,int? page,int? pageSize)=>List(db,q,brandId,categoryId,page,pageSize,false));
  catalog.MapGet("/products/{id:long}",async(Db db,long id)=>{await using var c=await db.Open();return Results.Ok(await Db.One(c,null,ProductSelect+" WHERE p.id=@id AND p.active=1",("id",id)));});
  var admin=app.MapGroup("/api/admin").RequireAuthorization("Staff").WithTags("Admin catalog");
  admin.MapGet("/products",(Db db,string? q,long? brandId,long? categoryId,int? page,int? pageSize)=>List(db,q,brandId,categoryId,page,pageSize,true));
  admin.MapGet("/products/{id:long}",async(Db db,long id)=>{await using var c=await db.Open();return Results.Ok(await Db.One(c,null,ProductSelect+" WHERE p.id=@id",("id",id)));});
  admin.MapPost("/products",(Db db,ProductInput x)=>Save(db,x,null)).RequireAuthorization("Admin");
  admin.MapPut("/products/{id:long}",(Db db,long id,ProductInput x)=>Save(db,x,id)).RequireAuthorization("Admin");
  admin.MapDelete("/products/{id:long}",async(Db db,long id)=>{await using var c=await db.Open();await Db.One(c,null,"SELECT id FROM products WHERE id=@id",("id",id));await Db.Exec(c,null,"UPDATE products SET active=0 WHERE id=@id",("id",id));return Results.NoContent();}).RequireAuthorization("Admin");
  foreach(var table in new[]{"brands","categories"}){
   var t=table;
   catalog.MapGet("/"+t,async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT id,name FROM "+t+" ORDER BY name"));});
   admin.MapPost("/"+t,async(Db db,NameInput x)=>{var name=Db.Clean(x.Name,50,"Tên");await using var c=await db.Open();var id=await Db.Insert(c,null,"INSERT INTO "+t+"(name) VALUES(@n)",("n",name));return Results.Created("/api/"+t,new{id,name});}).RequireAuthorization("Admin");
   admin.MapPut("/"+t+"/{id:long}",async(Db db,long id,NameInput x)=>{var name=Db.Clean(x.Name,50,"Tên");await using var c=await db.Open();await Db.One(c,null,"SELECT id FROM "+t+" WHERE id=@id",("id",id));await Db.Exec(c,null,"UPDATE "+t+" SET name=@n WHERE id=@id",("n",name),("id",id));return Results.Ok(new{id,name});}).RequireAuthorization("Admin");
   admin.MapDelete("/"+t+"/{id:long}",async(Db db,long id)=>{await using var c=await db.Open();if(await Db.Exec(c,null,"DELETE FROM "+t+" WHERE id=@id",("id",id))==0)throw new ApiError(404,"Không tìm thấy danh mục.");return Results.NoContent();}).RequireAuthorization("Admin");
  }
 }
 static async Task<IResult> List(Db db,string? q,long? brandId,long? categoryId,int? page,int? pageSize,bool all){
  var p=page??1;var size=pageSize??20;if(p<1||p>100000||size<1||size>100)throw new ApiError(400,"Phân trang không hợp lệ.");var search=Db.Clean(q,100,"Từ khóa",false);
  var where=" WHERE (@all=1 OR p.active=1) AND (@q='' OR LOCATE(@q,p.name)>0 OR LOCATE(@q,p.code)>0) AND (@b IS NULL OR p.brand_id=@b) AND (@c IS NULL OR p.category_id=@c)";
  var args=new (string,object?)[]{("all",all),("q",search),("b",brandId),("c",categoryId)};
  await using var conn=await db.Open();var count=await Db.One(conn,null,"SELECT COUNT(*) AS total FROM products p"+where,args);
  var items=await Db.Rows(conn,null,ProductSelect+where+" ORDER BY p.id LIMIT @limit OFFSET @offset",[..args,("limit",size),("offset",(p-1)*size)]);
  return Results.Ok(new{items,total=Db.Id(count,"total"),page=p,pageSize=size});
 }
 static async Task<IResult> Save(Db db,ProductInput x,long? id){
  var code=Db.Clean(x.Code,30,"Mã sản phẩm").ToUpperInvariant();if(!Regex.IsMatch(code,@"^[A-Z0-9_-]+$"))throw new ApiError(400,"Mã sản phẩm không hợp lệ.");
  var name=Db.Clean(x.Name,100,"Tên sản phẩm");if(x.Price<1||x.Price>999999999999999m||decimal.Truncate(x.Price)!=x.Price||x.Stock<0||x.BrandId<1||x.CategoryId<1)throw new ApiError(400,"Giá, tồn kho hoặc danh mục không hợp lệ.");
  await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();
  var image=Db.Clean(x.Image,2048,"Ảnh",false);
  if(!string.IsNullOrEmpty(x.ImageData))image=await ProductImages.Store(c,tx,x.ImageData);
  if(Regex.IsMatch(image,@"^/api/images/[a-f0-9]{32}$"))await Db.One(c,tx,"SELECT id FROM product_images WHERE id=@id",("id",image[12..]));if(image.Length>0&&!Regex.IsMatch(image,@"^/api/images/[a-f0-9]{32}$")&&!Regex.IsMatch(image,@"^/assets/images/[a-zA-Z0-9_.-]+\.(svg|png|jpg|jpeg|webp)$")&&!(Uri.TryCreate(image,UriKind.Absolute,out var uri)&&uri.Scheme=="https"&&string.IsNullOrEmpty(uri.UserInfo)))throw new ApiError(400,"Ảnh phải là tài nguyên nội bộ hoặc HTTPS.");
  var args=new (string,object?)[]{("code",code),("name",name),("b",x.BrandId),("c",x.CategoryId),("price",x.Price),("stock",x.Stock),("active",x.Active??true),("desc",Db.Clean(x.Description,1000,"Mô tả",false)),("image",image)};
  if(id is null){var nid=await Db.Insert(c,tx,"INSERT INTO products(code,name,brand_id,category_id,price,stock,active,description,image) VALUES(@code,@name,@b,@c,@price,@stock,@active,@desc,@image)",args);var created=await Db.One(c,tx,ProductSelect+" WHERE p.id=@id",("id",nid));await tx.CommitAsync();return Results.Created("/api/admin/products/"+nid,created);}
  await Db.One(c,tx,"SELECT id FROM products WHERE id=@id FOR UPDATE",("id",id));await Db.Exec(c,tx,"UPDATE products SET code=@code,name=@name,brand_id=@b,category_id=@c,price=@price,active=@active,description=@desc,image=@image WHERE id=@id",[..args,("id",id)]);var updated=await Db.One(c,tx,ProductSelect+" WHERE p.id=@id",("id",id));await tx.CommitAsync();return Results.Ok(updated);
 }
}
public record NameInput(string? Name);
public record ProductInput(string? Code,string? Name,long BrandId,long CategoryId,decimal Price,int Stock,bool? Active,string? Description,string? Image,string? ImageData=null);
