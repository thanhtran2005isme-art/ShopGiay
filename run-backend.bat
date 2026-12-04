@echo off
setlocal
set SHOPGIAY_TEST_DB=0
cd /d "%~dp0Backend\ShopGiay.Api"
dotnet run --no-launch-profile --urls http://127.0.0.1:5000
exit /b %ERRORLEVEL%
