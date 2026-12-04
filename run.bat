@echo off
setlocal
set SHOPGIAY_TEST_DB=0
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\run-local.ps1"
exit /b %ERRORLEVEL%
