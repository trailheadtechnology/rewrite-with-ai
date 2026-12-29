@echo off
rem Adds what the new app needs to the RentalTrack database. Safe to run again.
rem Usage: apply.cmd [server]     default server is .\SQLEXPRESS
setlocal
set SRV=%~1
if "%SRV%"=="" set SRV=.\SQLEXPRESS
sqlcmd -S %SRV% -E -b -I -i "%~dp0usp_Rental_CalcAmount_Capped.sql"
exit /b %ERRORLEVEL%
