@echo off
rem Builds RentalTrack and starts it at http://localhost:5080. Press Ctrl+C to stop it.
rem Usage: start.cmd [server] [port]
setlocal
set SRV=%~1
if "%SRV%"=="" set SRV=.\SQLEXPRESS
set PORT=%~2
if "%PORT%"=="" set PORT=5080
call "%~dp0build.cmd" || exit /b 1
call "%~dp0database\apply.cmd" %SRV% || exit /b 1
set ConnectionStrings__RentalTrack=Data Source=%SRV%;Initial Catalog=RentalTrack;Integrated Security=True;Encrypt=False
cd /d "%~dp0publish\web"
echo RentalTrack: http://localhost:%PORT%
.\RentalTrack.Web.exe --urls http://localhost:%PORT%
