# Rewrite with AI

Code for J. Tower's talk "Rewrite Is No Longer a Dirty Word". It takes one older ASP.NET app and modernizes it two ways: a full rewrite, and a gradual migration.

The app, the company and all of the data are made up for the talk.

| Folder | What's in it |
|---|---|
| `code/legacy` | RentalTrack, the original app |

## RentalTrack

RentalTrack is an equipment rental system. Staff use it to write rentals, take returns, charge for damage, invoice customers, take payments and run reports. It's ASP.NET Web Forms with VB.NET on .NET Framework 4.8, and a SQL Server database.

### What you need

- Windows 10 or 11
- Visual Studio 2022 or later with the "ASP.NET and web development" workload, plus the .NET Framework 4.8 targeting pack
- IIS Express, which Visual Studio installs
- SQL Server 2019 or later. Express is fine
- `sqlcmd` on your path

Your Windows account needs permission to create databases. There are no passwords in the app or the scripts, because everything uses Windows authentication.

Clone to a local drive such as `C:\src`. IIS Express has trouble with network and shared folders.

### Set up the database

From the root of the repo:

```
code\legacy\Database\rebuild.cmd
```

This drops the `RentalTrack` database if it exists, then creates it and loads the sample data. It takes a few seconds, and you get the same data every time.

The script uses the `.\SQLEXPRESS` instance. To use another one, pass its name:

```
code\legacy\Database\rebuild.cmd localhost
```

Then change `Data Source` in `code\legacy\RentalTrack.Web\Web.config` to match.

### Run it from Visual Studio

Open `code\legacy\RentalTrack.sln` and press F5.

### Run it from the command line

Open a Developer Command Prompt at the root of the repo:

```
msbuild code\legacy\RentalTrack.sln
"%ProgramFiles%\IIS Express\iisexpress.exe" /path:"%CD%\code\legacy\RentalTrack.Web" /port:8088
```

Then go to http://localhost:8088/.

### Sign in

Type an employee code. There's no password.

| Code | Role |
|---|---|
| `ADMIN` | Admin. Can use every page |
| `MGR1`, `MGR2` | Manager |
| `CTR1` to `CTR4` | Counter staff. Can't see settings, rate changes or the financial reports |

### The business date

The app doesn't use today's date. It reads a business date from the `AppSettings` table, and the sample data sets it to October 19, 2026. That way overdue rentals and reports look the same whenever you run it. An admin can change the date on the Settings page.

### Nightly job

```
code\legacy\Jobs\nightly.cmd
```

This checks stock counts, moves the business date forward a day, puts customers with old unpaid invoices on hold, and clears out old log entries. On a real server you'd schedule it with Task Scheduler. Run `rebuild.cmd` again to get back to the original data.
