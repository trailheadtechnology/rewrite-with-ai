@echo off
rem Starts RentalTrack at http://localhost:5080
rem Usage: start.cmd [server] [port]
setlocal
set SRV=%~1
if "%SRV%"=="" set SRV=.\SQLEXPRESS
set PORT=%~2
if "%PORT%"=="" set PORT=5080
set ConnectionStrings__RentalTrack=Data Source=%SRV%;Initial Catalog=RentalTrack;Integrated Security=True;Encrypt=False
cd /d "%~dp0"
echo RentalTrack: http://localhost:%PORT%
dotnet run --project src\RentalTrack.Web -c Release --no-launch-profile -- --urls http://localhost:%PORT%
