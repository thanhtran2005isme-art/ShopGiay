@echo off
setlocal
set SHOPGIAY_TEST_DB=1
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-local.ps1"
exit /b %ERRORLEVEL%
