# Local XAMPP setup, creates only shoeshop_db and a restricted local account.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$mysql='C:\xampp\mysql\bin\mysql.exe'
if (!(Test-Path $mysql)) { throw 'XAMPP mysql.exe not found.' }
$isTest=$env:SHOPGIAY_TEST_DB -eq '1'
$database=if($isTest){'shoeshop_test'}else{'shoeshop_db'}
$appUser=if($isTest){'shoeshop_test_app'}else{'shoeshop_app'}
$local=Join-Path $root $(if($isTest){'Backend\ShopGiay.Api\appsettings.Test.Local.json'}else{'Backend\ShopGiay.Api\appsettings.Local.json'})
$OutputEncoding=[System.Text.UTF8Encoding]::new($false)
function RandomHex([int]$bytes) { $b=New-Object byte[] $bytes; $rng=[Security.Cryptography.RandomNumberGenerator]::Create(); try {$rng.GetBytes($b)} finally {$rng.Dispose()}; return ([BitConverter]::ToString($b)).Replace('-','').ToLowerInvariant() }
# Local XAMPP root must be available via local authentication. Never reset an existing root password.
foreach($migration in @('schema.sql','03b-operations.sql','04-integration.sql','09-business.sql','09g-retail.sql','09g-aftersales.sql','09g-management.sql')){
  $sql=(Get-Content (Join-Path $root ("Database\"+$migration)) -Raw -Encoding UTF8).Replace('shoeshop_db',$database)
  $sql | & $mysql -u root --default-character-set=utf8mb4
  if($LASTEXITCODE -ne 0){throw "Migration failed: $migration"}
}
if (!(Test-Path $local)) {
  $password=RandomHex 24
  $key=RandomHex 48
  $sql="CREATE USER IF NOT EXISTS '$appUser'@'127.0.0.1' IDENTIFIED BY '$password'; ALTER USER '$appUser'@'127.0.0.1' IDENTIFIED BY '$password'; GRANT SELECT,INSERT,UPDATE,DELETE ON $database.* TO '$appUser'@'127.0.0.1';"
  $sql | & $mysql -u root --default-character-set=utf8mb4
  if ($LASTEXITCODE -ne 0) { throw 'App account initialization failed.' }
  $cfg=@{ConnectionStrings=@{ShopGiay="Server=127.0.0.1;Port=3306;Database=$database;User ID=$appUser;Password=$password;Character Set=utf8mb4"};Jwt=@{Key=$key};Seed=@{AdminPassword='Admin@123';StaffPassword='Staff@123'}}
  [IO.File]::WriteAllText($local,($cfg|ConvertTo-Json -Depth 4),[System.Text.UTF8Encoding]::new($false))
}
Write-Output "SHOPGIAY_DB_READY ($database)"
