@echo off
rem Opens every page in both apps, side by side on the same data.
rem Usage: compare.cmd folder [start of a page name]
rem The folder gets report.txt and a picture of each page from each app.
setlocal
if "%~1"=="" (
    echo Usage: compare.cmd folder [start of a page name]
    exit /b 2
)
set RENTALTRACK_PICTURES=%~f1
set RENTALTRACK_COMPARE=%~2
cd /d "%~dp0"
dotnet build ..\rewrite\RentalTrack.slnx -c Release -v q --nologo || exit /b 1
dotnet build RentalTrack.Tests -v q --nologo || exit /b 1
set RENTALTRACK_APP=old
RentalTrack.Tests\bin\Debug\net10.0\RentalTrack.Tests.exe -explicit only
if errorlevel 1 exit /b 1
type "%RENTALTRACK_PICTURES%\report.txt"
