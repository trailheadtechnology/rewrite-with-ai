@echo off
rem Builds RentalTrack and its nightly job into the publish folder, ready to run or copy to a server.
rem Stop the app first if it's running from there.
setlocal
dotnet publish "%~dp0src\RentalTrack.Web" -c Release -o "%~dp0publish\web" -v q --nologo || exit /b 1
dotnet publish "%~dp0src\RentalTrack.Nightly" -c Release -o "%~dp0publish\nightly" -v q --nologo || exit /b 1
