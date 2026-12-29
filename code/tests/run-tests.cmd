@echo off
rem Runs every test against one of the apps.
rem Usage: run-tests.cmd old^|new [server] [extra test runner options]
rem Example: run-tests.cmd old .\SQLEXPRESS -class "*Returns"
rem It rebuilds the RentalTrack database on that server, and puts the sample data back when it's done.
setlocal
if /i not "%~1"=="old" if /i not "%~1"=="new" (
    echo Usage: run-tests.cmd old^|new [server] [test runner options]
    exit /b 2
)
set RENTALTRACK_APP=%~1
set RENTALTRACK_SERVER=%~2
if "%RENTALTRACK_SERVER%"=="" set RENTALTRACK_SERVER=.\SQLEXPRESS
cd /d "%~dp0"

if /i "%~1"=="old" (
    for /f "usebackq delims=" %%m in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do set MSB=%%m
    call "%%MSB%%" ..\legacy\RentalTrack.sln /nologo /v:q /p:Configuration=Debug || exit /b 1
) else (
    dotnet build ..\rewrite\RentalTrack.slnx -c Release -v q --nologo || exit /b 1
)
dotnet build RentalTrack.Tests -v q --nologo || exit /b 1
RentalTrack.Tests\bin\Debug\net10.0\RentalTrack.Tests.exe %3 %4 %5 %6 %7 %8 %9
exit /b %ERRORLEVEL%
