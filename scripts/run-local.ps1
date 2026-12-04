# Run the local FE and BE together, without stopping unrelated processes.
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$be=Join-Path $root 'Backend\ShopGiay.Api'
$fe=Join-Path $root 'ShopGiay'
$owned=@()
$mode=if($env:SHOPGIAY_TEST_DB -eq '1'){'test'}else{'local'}
$apiMarker='"environment":"'+$mode+'"'
function PortOpen([int]$port) {
  $c=New-Object Net.Sockets.TcpClient
  try { $t=$c.ConnectAsync('127.0.0.1',$port); return ($t.Wait(500) -and $c.Connected) } catch { return $false } finally { $c.Dispose() }
}
function Ready([string]$url,[string]$marker) {
  try {$r=Invoke-WebRequest -UseBasicParsing -Uri $url -TimeoutSec 2; return ($r.StatusCode -eq 200 -and $r.Content.Contains($marker))} catch {return $false}
}
function WaitReady([string]$url,[string]$marker,$process){
  for($i=0;$i -lt 45;$i++){
    if(Ready $url $marker){return}
    if($process -and $process.HasExited){throw "Process exited before ready: $url"}
    Start-Sleep -Milliseconds 700
  }
  throw "Service not ready: $url"
}
try{
 if(!(PortOpen 3306)){throw 'Start MySQL in XAMPP first (port 3306).'}
 if(!(Get-Command dotnet -ErrorAction SilentlyContinue)){throw '.NET SDK 10 is required.'}
 if(!(Get-Command node -ErrorAction SilentlyContinue)){throw 'Node.js is required.'}
 $api='http://127.0.0.1:5000/api/health'
 $web='http://127.0.0.1:5517/home.html'
 if(PortOpen 5000){if(!(Ready $api $apiMarker)){throw 'Port 5000 is occupied by another service, unhealthy service or different ShopGiay environment. Stop the existing launcher first.'};Write-Output 'Backend already running.'}
 else{
  & powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $PSScriptRoot 'init-database.ps1')
  if($LASTEXITCODE -ne 0){throw 'Database initialization failed.'}
  & dotnet build (Join-Path $be 'ShopGiay.Api.csproj') --nologo
  if($LASTEXITCODE -ne 0){throw 'Backend build failed.'}
  $p=Start-Process -FilePath (Get-Command dotnet).Source -ArgumentList @('bin/Debug/net10.0/ShopGiay.Api.dll','--urls','http://127.0.0.1:5000') -WorkingDirectory $be -NoNewWindow -PassThru
  $owned+= $p;WaitReady $api $apiMarker $p
 }
 if(PortOpen 5517){if(!(Ready $web 'SHOPGIAY')){throw 'Port 5517 is occupied by another service.'};Write-Output 'Frontend already running.'}
 else{
  $env:PORT='5517'
  $p=Start-Process -FilePath (Get-Command node).Source -ArgumentList 'scripts/test-server.cjs' -WorkingDirectory $fe -NoNewWindow -PassThru
  $owned+= $p;WaitReady $web 'SHOPGIAY' $p
 }
 Write-Output 'SHOPGIAY_FULL_READY'
 Write-Output "Environment: $mode"
 Write-Output 'Store: http://127.0.0.1:5517/home.html'
 Write-Output 'Admin: http://127.0.0.1:5517/index.html'
 Write-Output 'API:   http://127.0.0.1:5000/openapi/v1.json'
 if($owned.Count -eq 0){exit 0}
 Write-Output 'Press Ctrl+C to stop services started by this launcher.'
 while($true){foreach($p in $owned){if($p.HasExited){throw "Child service exited: $($p.Id)"}};Start-Sleep -Seconds 1}
}catch{Write-Error $_ -ErrorAction Continue;exit 1}
finally{foreach($p in $owned){if(!$p.HasExited){Stop-Process -Id $p.Id -ErrorAction SilentlyContinue}}}
