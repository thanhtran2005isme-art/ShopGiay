using System.Security.Claims;
namespace ShopGiay.Api;
public static class Contacts{
 public static void Map(WebApplication app){
  var a=app.MapGroup("/api/customer/contacts").RequireAuthorization("Customer").WithTags("Customer contacts");
  a.MapGet("",async(Db db,ClaimsPrincipal u)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT id,name,email,phone,subject,message,status,created_at AS createdAt FROM contact_messages WHERE user_id=@u ORDER BY id DESC LIMIT 50",("u",Db.Actor(u))));});
  a.MapPost("",async(Db db,ClaimsPrincipal u,ContactInput x)=>{
   var name=Db.Clean(x.Name,100,"Họ tên");var email=Db.Email(x.Email,true);var phone=string.IsNullOrWhiteSpace(x.Phone)?"":Db.Phone(x.Phone);var subject=Db.Clean(x.Subject,120,"Chủ đề");var message=Db.Clean(x.Message,1000,"Nội dung");if(message.Length<10)throw new ApiError(400,"Nội dung cần ít nhất 10 ký tự.");
   await using var c=await db.Open();var id=await Db.Insert(c,null,"INSERT INTO contact_messages(user_id,name,email,phone,subject,message) VALUES(@u,@n,@e,@p,@s,@m)",("u",Db.Actor(u)),("n",name),("e",email),("p",phone),("s",subject),("m",message));
   return Results.Created("/api/customer/contacts",new{id,name,email,phone,subject,message,status="open",createdAt=DateTime.UtcNow});
  });
  app.MapGet("/api/admin/contacts",async(Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.Rows(c,null,"SELECT id,user_id AS userId,name,email,phone,subject,message,status,created_at AS createdAt FROM contact_messages ORDER BY id DESC LIMIT 1000"));}).RequireAuthorization("Staff").WithTags("Customer contacts");
 }
}
public record ContactInput(string? Name,string? Email,string? Phone,string? Subject,string? Message);
