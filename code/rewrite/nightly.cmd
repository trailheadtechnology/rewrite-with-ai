@echo off
rem Nightly batch. Schedule with Task Scheduler, after close.
rem Usage: nightly.cmd [server]
rem Exit code 1 if a step fails. The steps after it don't run.
setlocal
set SRV=%~1
if "%SRV%"=="" set SRV=.\SQLEXPRESS
dotnet run --project "%~dp0src\RentalTrack.Nightly" -c Release -- %SRV%
exit /b %ERRORLEVEL%
