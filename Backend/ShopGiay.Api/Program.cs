using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using MySqlConnector;
using ShopGiay.Api;

var builder=WebApplication.CreateBuilder(args);
var testMode=Environment.GetEnvironmentVariable("SHOPGIAY_TEST_DB")=="1";
builder.Configuration.AddJsonFile(testMode?"appsettings.Test.Local.json":"appsettings.Local.json",optional:true,reloadOnChange:false).AddEnvironmentVariables();
var cs=builder.Configuration.GetConnectionString("ShopGiay")??throw new InvalidOperationException("Run scripts/init-database.ps1 or set ConnectionStrings__ShopGiay.");
if(new MySqlConnectionStringBuilder(cs).Database!=(testMode?"shoeshop_test":"shoeshop_db"))throw new InvalidOperationException("Database does not match selected ShopGiay environment.");
var key=builder.Configuration["Jwt:Key"]??throw new InvalidOperationException("JWT key is missing.");
if(Encoding.UTF8.GetByteCount(key)<32)throw new InvalidOperationException("JWT key must be at least 32 bytes.");
var issuer=builder.Configuration["Jwt:Issuer"]??"ShopGiay";var audience=builder.Configuration["Jwt:Audience"]??"ShopGiay.Client";
var signing=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
builder.Services.AddSingleton(new Db(cs));
builder.Services.AddSingleton<PasswordHasher<string>>();
builder.Services.AddOpenApi(options=>{
 options.AddDocumentTransformer((doc,ctx,ct)=>{
  doc.Components??=new Microsoft.OpenApi.OpenApiComponents();
  doc.Components.SecuritySchemes=new Dictionary<string,Microsoft.OpenApi.IOpenApiSecurityScheme>{{"Bearer",new Microsoft.OpenApi.OpenApiSecurityScheme{Type=Microsoft.OpenApi.SecuritySchemeType.Http,Scheme="bearer",BearerFormat="JWT"}}};
  foreach(var path in doc.Paths){
   if(!path.Key.StartsWith("/api/admin/")&&!path.Key.StartsWith("/api/customer/")&&!path.Key.StartsWith("/api/orders")&&path.Key!="/api/auth/me"&&path.Key!="/api/auth/logout"&&path.Key!="/api/auth/change-password")continue;
   if(path.Value.Operations is null)continue;
   foreach(var operation in path.Value.Operations){
    operation.Value.Security??=[];
    operation.Value.Security.Add(new Microsoft.OpenApi.OpenApiSecurityRequirement{[new Microsoft.OpenApi.OpenApiSecuritySchemeReference("Bearer",doc)]=[]});
   }
  }
  return Task.CompletedTask;
 });
});
builder.Services.AddCors(o=>o.AddDefaultPolicy(p=>p.WithOrigins(builder.Configuration.GetSection("FrontendOrigins").Get<string[]>()??[]).AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddRateLimiter(o=>{o.RejectionStatusCode=429;o.AddPolicy("auth",ctx=>RateLimitPartition.GetFixedWindowLimiter(ctx.Connection.RemoteIpAddress?.ToString()??"local",_=>new FixedWindowRateLimiterOptions{PermitLimit=20,Window=TimeSpan.FromMinutes(1),QueueLimit=0}));});
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>{
 o.TokenValidationParameters=new TokenValidationParameters{ValidateIssuer=true,ValidIssuer=issuer,ValidateAudience=true,ValidAudience=audience,ValidateIssuerSigningKey=true,IssuerSigningKey=signing,ValidateLifetime=true,ClockSkew=TimeSpan.Zero};
 o.Events=new JwtBearerEvents{OnTokenValidated=async context=>{
  var user=context.Principal!;var id=user.FindFirstValue(ClaimTypes.NameIdentifier);var version=user.FindFirstValue("ver");
  if(!long.TryParse(id,out var uid)||!int.TryParse(version,out var v)){context.Fail("Invalid claims");return;}
  var db=context.HttpContext.RequestServices.GetRequiredService<Db>();await using var c=await db.Open();
  var rows=await Db.Rows(c,null,"SELECT active,role,token_version FROM users WHERE id=@id",("id",uid));
  if(rows.Count!=1||!Db.Flag(rows[0],"active")||Db.Id(rows[0],"token_version")!=v||Db.Text(rows[0],"role")!=user.FindFirstValue(ClaimTypes.Role))context.Fail("Session revoked");
 }};
});
builder.Services.AddAuthorization(o=>{o.AddPolicy("Staff",p=>p.RequireRole("admin","staff"));o.AddPolicy("Admin",p=>p.RequireRole("admin"));o.AddPolicy("Customer",p=>p.RequireRole("customer"));});
var app=builder.Build();
app.Use(async(ctx,next)=>{
 try{await next();}
 catch(BadHttpRequestException e){if(ctx.Response.HasStarted)throw;await Results.Problem(statusCode:e.StatusCode,title:"Yêu cầu HTTP không hợp lệ.").ExecuteAsync(ctx);}
 catch(ApiError e){if(ctx.Response.HasStarted)throw;await Results.Problem(statusCode:e.Status,title:e.Message).ExecuteAsync(ctx);}
 catch(MySqlException e) when(e.Number is 1062 or 1451 or 1452 or 1213 or 1205){if(ctx.Response.HasStarted)throw;await Results.Problem(statusCode:409,title:"Dữ liệu trùng hoặc đang được tham chiếu.").ExecuteAsync(ctx);}
 catch(Exception e){app.Logger.LogError(e,"Request failed");if(ctx.Response.HasStarted)throw;await Results.Problem(statusCode:500,title:"Lỗi xử lý máy chủ.").ExecuteAsync(ctx);}
});
app.UseCors();app.UseRateLimiter();app.UseAuthentication();app.UseAuthorization();
app.MapOpenApi();
app.UseSwaggerUI(o=>{o.SwaggerEndpoint("/openapi/v1.json","ShopGiay API v1");o.DocumentTitle="ShopGiay API";});
app.MapGet("/api/health",async(Db db)=>{await using var c=await db.Open();await Db.Rows(c,null,"SELECT 1 AS ok");return Results.Ok(new{status="ok",database="connected",environment=testMode?"test":"local"});}).WithTags("Health");
var auth=app.MapGroup("/api/auth").WithTags("Auth");
auth.MapPost("/login",async(LoginInput input,Db db,PasswordHasher<string> hasher)=>{
 var username=Db.Clean(input.Username,150,"Tên đăng nhập").ToLowerInvariant();var password=Db.Password(input.Password);
 await using var c=await db.Open();var rows=await Db.Rows(c,null,"SELECT id,username,name,password_hash,role,active,token_version FROM users WHERE username=@u",("u",username));
 if(rows.Count==0||!Db.Flag(rows[0],"active")||hasher.VerifyHashedPassword(username,Db.Text(rows[0],"password_hash"),password)==PasswordVerificationResult.Failed)return Results.Problem(statusCode:401,title:"Sai tài khoản hoặc mật khẩu.");
 var u=rows[0];var expires=DateTime.UtcNow.AddMinutes(builder.Configuration.GetValue("Jwt:Minutes",60));
 var token=new JwtSecurityToken(issuer,audience,[new(ClaimTypes.NameIdentifier,Db.Id(u).ToString()),new(ClaimTypes.Name,Db.Text(u,"username")),new(ClaimTypes.Role,Db.Text(u,"role")),new("ver",Db.Id(u,"token_version").ToString())],expires:expires,signingCredentials:new SigningCredentials(signing,SecurityAlgorithms.HmacSha256));
 return Results.Ok(new{token=new JwtSecurityTokenHandler().WriteToken(token),expiresAt=expires,user=new{id=Db.Id(u),username=Db.Text(u,"username"),name=Db.Text(u,"name"),role=Db.Text(u,"role")}});
}).RequireRateLimiting("auth");
auth.MapPost("/register",async(RegisterInput x,Db db,PasswordHasher<string> h)=>{
 var email=Db.Email(x.Email,true);var name=Db.Clean(x.Name,100,"Họ tên");var phone=Db.Phone(x.Phone);var password=Db.Password(x.Password);var address=Db.Clean(x.Address,300,"Địa chỉ",false);
 await using var c=await db.Open();await using var tx=await c.BeginTransactionAsync();
 var uid=await Db.Insert(c,tx,"INSERT INTO users(username,name,password_hash,role) VALUES(@u,@n,@p,'customer')",("u",email),("n",name),("p",h.HashPassword(email,password)));
 await Db.Insert(c,tx,"INSERT INTO customers(user_id,name,phone,email,address) VALUES(@u,@n,@p,@e,@a)",("u",uid),("n",name),("p",phone),("e",email),("a",address));await tx.CommitAsync();return Results.Created("/api/auth/me",new{id=uid,username=email,name,role="customer"});
}).RequireRateLimiting("auth");
auth.MapGet("/me",async(ClaimsPrincipal u,Db db)=>{await using var c=await db.Open();return Results.Ok(await Db.One(c,null,"SELECT id,username,name,role,active FROM users WHERE id=@id",("id",Db.Actor(u))));}).RequireAuthorization();
auth.MapPost("/logout",async(ClaimsPrincipal u,Db db)=>{await using var c=await db.Open();await Db.Exec(c,null,"UPDATE users SET token_version=token_version+1 WHERE id=@id",("id",Db.Actor(u)));return Results.NoContent();}).RequireAuthorization();

Catalog.Map(app);Orders.Map(app);Admin.Map(app);Variants.Map(app);Operations.Map(app);CustomerFeatures.Map(app);Contacts.Map(app);ProductImages.Map(app);Retail.Map(app);AfterSales.Map(app);StoreManagement.Map(app);
await using(var c=await app.Services.GetRequiredService<Db>().Open()){
 var h=app.Services.GetRequiredService<PasswordHasher<string>>();
 foreach(var (username,name,role,setting) in new[]{("admin","Quản trị viên","admin","Seed:AdminPassword"),("staff","Nhân viên","staff","Seed:StaffPassword")}){
  var exists=await Db.Rows(c,null,"SELECT id FROM users WHERE username=@u",("u",username));
  if(exists.Count==0){var pw=builder.Configuration[setting]??throw new InvalidOperationException("Initial seed password is missing.");await Db.Exec(c,null,"INSERT INTO users(username,name,password_hash,role) VALUES(@u,@n,@p,@r)",("u",username),("n",name),("p",h.HashPassword(username,Db.Password(pw))),("r",role));}
 }
}
app.Run();
record LoginInput(string? Username,string? Password);
record RegisterInput(string? Name,string? Email,string? Phone,string? Password,string? Address);
