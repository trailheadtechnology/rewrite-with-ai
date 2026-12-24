@echo off
rem Nightly batch. Schedule with Task Scheduler, after close.
rem Usage: nightly.cmd [server]
setlocal
set SRV=%1
if "%SRV%"=="" set SRV=.\SQLEXPRESS
for %%j in (job_StockCheck job_RollBusinessDate job_HoldPastDue job_PurgeLogs) do (
    echo %%j
    sqlcmd -S %SRV% -E -b -d RentalTrack -Q "EXEC %%j"
    if errorlevel 1 exit /b 1
)
exit /b 0
