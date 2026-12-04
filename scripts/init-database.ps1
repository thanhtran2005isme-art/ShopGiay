# Local XAMPP setup, creates only shoeshop_db and a restricted local account.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$mysql='C:\xampp\mysql\bin\mysql.exe'
if (!(Test-Path $mysql)) { throw 'XAMPP mysql.exe not found.' }
$local=Join-Path $root 'Backend\ShopGiay.Api\appsettings.Local.json'
$OutputEncoding=[System.Text.UTF8Encoding]::new($false)
function RandomHex([int]$bytes) { $b=New-Object byte[] $bytes; $rng=[Security.Cryptography.RandomNumberGenerator]::Create(); try {$rng.GetBytes($b)} finally {$rng.Dispose()}; return ([BitConverter]::ToString($b)).Replace('-','').ToLowerInvariant() }
# Local XAMPP root must be available via local authentication. Never reset an existing root password.
Get-Content (Join-Path $root 'Database\schema.sql') -Raw -Encoding UTF8 | & $mysql -u root --default-character-set=utf8mb4
if ($LASTEXITCODE -ne 0) { throw 'Schema initialization failed. Start MySQL in XAMPP and verify local root authentication.' }
Get-Content (Join-Path $root 'Database\03b-operations.sql') -Raw -Encoding UTF8 | & $mysql -u root --default-character-set=utf8mb4
if ($LASTEXITCODE -ne 0) { throw '03B migration failed.' }
Get-Content (Join-Path $root 'Database\04-integration.sql') -Raw -Encoding UTF8 | & $mysql -u root --default-character-set=utf8mb4
if ($LASTEXITCODE -ne 0) { throw '04 migration failed.' }
Get-Content (Join-Path $root 'Database\09-business.sql') -Raw -Encoding UTF8 | & $mysql -u root --default-character-set=utf8mb4
if ($LASTEXITCODE -ne 0) { throw '09 migration failed.' }
if (!(Test-Path $local)) {
  $password=RandomHex 24
  $key=RandomHex 48
  $sql="CREATE USER IF NOT EXISTS 'shoeshop_app'@'127.0.0.1' IDENTIFIED BY '$password'; ALTER USER 'shoeshop_app'@'127.0.0.1' IDENTIFIED BY '$password'; GRANT SELECT,INSERT,UPDATE,DELETE ON shoeshop_db.* TO 'shoeshop_app'@'127.0.0.1';"
  $sql | & $mysql -u root --default-character-set=utf8mb4
  if ($LASTEXITCODE -ne 0) { throw 'App account initialization failed.' }
  $cfg=@{ConnectionStrings=@{ShopGiay="Server=127.0.0.1;Port=3306;Database=shoeshop_db;User ID=shoeshop_app;Password=$password;Character Set=utf8mb4"};Jwt=@{Key=$key};Seed=@{AdminPassword='Admin@123';StaffPassword='Staff@123'}}
  [IO.File]::WriteAllText($local,($cfg|ConvertTo-Json -Depth 4),[System.Text.UTF8Encoding]::new($false))
}
Write-Output 'SHOPGIAY_DB_READY'
