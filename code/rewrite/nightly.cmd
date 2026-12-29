@echo off
rem Nightly batch. Schedule with Task Scheduler, after close. Run build.cmd once before the first time.
rem Usage: nightly.cmd [server]
rem Exit code 1 if a step fails. The steps after it don't run.
setlocal
set SRV=%~1
if "%SRV%"=="" set SRV=.\SQLEXPRESS
if not exist "%~dp0publish\nightly\RentalTrack.Nightly.exe" (
    echo The nightly job isn't built. Run build.cmd first.
    exit /b 1
)
"%~dp0publish\nightly\RentalTrack.Nightly.exe" %SRV%
exit /b %ERRORLEVEL%
