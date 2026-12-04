using MySqlConnector;
using System.Data;
using System.Text.RegularExpressions;
using System.Security.Claims;
namespace ShopGiay.Api;
public sealed class ApiError(int status,string message) : Exception(message) { public int Status {get;}=status; }
public sealed class Db(string connectionString)
{
 public async Task<MySqlConnection> Open(){var c=new MySqlConnection(connectionString);await c.OpenAsync();return c;}
 public static MySqlCommand Cmd(MySqlConnection c,MySqlTransaction? tx,string sql,params (string,object?)[] args){
  var cmd=new MySqlCommand(sql,c,tx);foreach(var (key,value) in args)cmd.Parameters.AddWithValue("@"+key,value??DBNull.Value);return cmd;
 }
 public static async Task<List<Dictionary<string,object?>>> Rows(MySqlConnection c,MySqlTransaction? tx,string sql,params (string,object?)[] args){
  await using var cmd=Cmd(c,tx,sql,args);await using var r=await cmd.ExecuteReaderAsync();var rows=new List<Dictionary<string,object?>>();
  while(await r.ReadAsync()){var row=new Dictionary<string,object?>();for(int i=0;i<r.FieldCount;i++)row[r.GetName(i)]=r.IsDBNull(i)?null:r.GetValue(i);rows.Add(row);}return rows;
 }
 public static async Task<Dictionary<string,object?>> One(MySqlConnection c,MySqlTransaction? tx,string sql,params (string,object?)[] args)=>(await Rows(c,tx,sql,args)).FirstOrDefault()??throw new ApiError(404,"Không tìm thấy dữ liệu.");
 public static async Task<int> Exec(MySqlConnection c,MySqlTransaction? tx,string sql,params (string,object?)[] args){await using var cmd=Cmd(c,tx,sql,args);return await cmd.ExecuteNonQueryAsync();}
 public static async Task<long> Insert(MySqlConnection c,MySqlTransaction? tx,string sql,params (string,object?)[] args){await using var cmd=Cmd(c,tx,sql,args);await cmd.ExecuteNonQueryAsync();return cmd.LastInsertedId;}
 public static long Id(Dictionary<string,object?> row,string key="id")=>Convert.ToInt64(row[key]);
 public static decimal Money(Dictionary<string,object?> row,string key)=>Convert.ToDecimal(row[key]);
 public static string Text(Dictionary<string,object?> row,string key)=>Convert.ToString(row[key])??"";
 public static bool Flag(Dictionary<string,object?> row,string key)=>Convert.ToBoolean(row[key]);
 public static long Actor(ClaimsPrincipal user)=>long.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);
 public static string Clean(string? value,int max,string name,bool required=true){var s=(value??"").Trim();if(s.Length>max||(required&&s.Length==0))throw new ApiError(400,name+" không hợp lệ.");return s;}
 public static string Phone(string? v){var s=Clean(v,10,"Số điện thoại");if(!Regex.IsMatch(s,@"^0[0-9]{9}$"))throw new ApiError(400,"Số điện thoại phải có 10 chữ số và bắt đầu bằng 0.");return s;}
 public static string Email(string? v,bool required=false){var s=Clean(v,150,"Email",required).ToLowerInvariant();if(s.Length>0&&!Regex.IsMatch(s,@"^[^\s@]+@[^\s@]+\.[^\s@]+$"))throw new ApiError(400,"Email không hợp lệ.");return s;}
 public static string Password(string? v){if(v==null||v.Length<8||v.Length>128)throw new ApiError(400,"Mật khẩu cần 8–128 ký tự.");return v;}
}
