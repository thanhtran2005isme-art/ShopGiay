using System.Text.RegularExpressions;
using MySqlConnector;
namespace ShopGiay.Api;
public static class ProductImages{
 public static void Map(WebApplication app){
  app.MapGet("/api/images/{id}",async(Db db,HttpContext ctx,string id)=>{
   if(!Regex.IsMatch(id,@"^[a-f0-9]{32}$"))throw new ApiError(404,"Không tìm thấy ảnh.");
   await using var c=await db.Open();var row=await Db.One(c,null,"SELECT mime,content FROM product_images WHERE id=@id",("id",id));
   ctx.Response.Headers["X-Content-Type-Options"]="nosniff";ctx.Response.Headers["Cache-Control"]="public,max-age=86400";
   return Results.File((byte[])row["content"]!,Db.Text(row,"mime"));
  }).WithTags("Product images");
 }
 public static async Task<string> Store(MySqlConnection c,MySqlTransaction tx,string data){
  if(data.Length>420000)throw new ApiError(400,"Ảnh tối đa 300 KB.");
  var comma=data.IndexOf(',');if(comma<0)throw new ApiError(400,"Ảnh không hợp lệ.");
  var header=data[..comma];byte[] bytes;
  try{bytes=Convert.FromBase64String(data[(comma+1)..]);}catch(FormatException){throw new ApiError(400,"Ảnh base64 không hợp lệ.");}
  if(bytes.Length<12||bytes.Length>307200)throw new ApiError(400,"Ảnh không hợp lệ hoặc vượt 300 KB.");
  var mime=header switch{
   "data:image/png;base64" when bytes.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})=>"image/png",
   "data:image/jpeg;base64" when bytes[0]==255&&bytes[1]==216&&bytes[2]==255=>"image/jpeg",
   "data:image/webp;base64" when bytes.AsSpan(0,4).SequenceEqual("RIFF"u8)&&bytes.AsSpan(8,4).SequenceEqual("WEBP"u8)=>"image/webp",
   _=>throw new ApiError(400,"Chỉ nhận ảnh PNG, JPEG hoặc WebP đúng định dạng.")
  };
  var id=Guid.NewGuid().ToString("N");await Db.Exec(c,tx,"INSERT INTO product_images(id,mime,content) VALUES(@id,@m,@b)",("id",id),("m",mime),("b",bytes));
  return "/api/images/"+id;
 }
}
