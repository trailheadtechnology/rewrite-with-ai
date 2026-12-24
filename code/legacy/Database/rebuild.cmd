@echo off
rem Drops and recreates the RentalTrack database.
rem Usage: rebuild.cmd [server]     default server is .\SQLEXPRESS
setlocal
set SRV=%1
if "%SRV%"=="" set SRV=.\SQLEXPRESS
pushd "%~dp0"
for %%f in (00_create_db 01_tables 02_triggers 03_procs_rentals 04_procs_customers 05_procs_equipment 06_procs_returns 07_procs_billing 08_procs_reports_admin 09_procs_jobs 10_seed) do (
    echo %%f
    sqlcmd -S %SRV% -E -b -I -i %%f.sql
    if errorlevel 1 goto failed
)
popd
echo Done.
exit /b 0
:failed
popd
echo Rebuild FAILED.
exit /b 1
