# Rewrite with AI

Code for J. Tower's talk "Rewrite Is No Longer a Dirty Word". It has an older ASP.NET app, the new app an AI wrote to replace it, and one set of tests that runs against both.

This was one full rewrite. The whole new app was built before anyone would switch to it. There's no gradual migration in this repo.

The app, the company and all of the data are made up for the talk.

| Folder | What's in it |
|---|---|
| `code/legacy` | RentalTrack, the original app |
| `code/rewrite` | The new app, in Blazor on .NET 10. It uses the same database |
| `code/tests` | Browser tests that run against either app |
| `rewrite-run` | The prompt, the answers to the AI's questions, and the time estimate |

## Try the rewrite yourself

The `start-here` tag has only the old app. To start from there:

```
git switch -c my-rewrite start-here
```

The prompt isn't in that version, so copy `rewrite-run/prompt.md` somewhere outside the repo first. Give it to your AI tool in the new branch.

The finished rewrite is still in the clone's history, and an AI could read it there. To rule that out, clone only the tag:

```
git clone --depth 1 --branch start-here <this repo's URL> my-rewrite
```

If you want to see what you and your AI find on your own, don't open `code/rewrite` or `rewrite-run/answers.md` until you're done.

## How the rewrite went

Each stage has a tag, so you can check out the code as it was at that point.

| Tag | What was finished |
|---|---|
| `start-here` | Only the old app |
| `stage-1-understood` | The old app's business rules, written down |
| `stage-2-tests` | Tests that pass on the old app |
| `stage-3-first-screen` | The first page of the new app |
| `stage-4-all-screens` | Every page, report and job |
| `stage-5-tests-pass` | The same tests passing on the new app |
| `stage-6-live` | A full run-through and a go-live checklist |
| `stage-7-review` | The changes decided in the review |

These files say what happened along the way:

- [`RULES.md`](code/rewrite/RULES.md): the business rules the AI found in the old app
- [`QUESTIONS.md`](code/rewrite/QUESTIONS.md): what it couldn't decide by itself, and what was decided
- [`RUNLOG.md`](code/rewrite/RUNLOG.md): the times, and what went wrong
- [`clock-estimate.xlsx`](rewrite-run/clock-estimate.xlsx): the hours used in the talk. The AI's times were measured. A person's hours are estimates

The new app was never put on a real server.

## RentalTrack

RentalTrack is an equipment rental system. Staff use it to write rentals, take returns, charge for damage, invoice customers, take payments and run reports. It's ASP.NET Web Forms with VB.NET on .NET Framework 4.8, and a SQL Server database.

### What you need

For the old app:

- Windows 10 or 11
- Visual Studio 2022 or later with the "ASP.NET and web development" workload, plus the .NET Framework 4.8 targeting pack
- IIS Express, which Visual Studio installs
- SQL Server 2019 or later. Express is fine
- `sqlcmd` on your path

For the new app and the tests, you also need:

- The .NET 10 SDK
- Microsoft Edge, for the tests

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

### Run the old app from Visual Studio

Open `code\legacy\RentalTrack.sln` and press F5.

### Run the old app from the command line

Open a Developer Command Prompt at the root of the repo:

```
msbuild code\legacy\RentalTrack.sln
"%ProgramFiles%\IIS Express\iisexpress.exe" /path:"%CD%\code\legacy\RentalTrack.Web" /port:8088
```

Then go to http://localhost:8088/.

### Run the new app

```
code\rewrite\start.cmd
```

This builds the app, adds one stored procedure to the database if it isn't there, and starts it at http://localhost:5080. The old app never uses that procedure, so you can run both apps at once. [`code/rewrite/README.md`](code/rewrite/README.md) has the options and lists what works differently on purpose.

### Sign in

This is the same in both apps. Type an employee code. There's no password.

| Code | Role |
|---|---|
| `ADMIN` | Admin. Can use every page |
| `MGR1`, `MGR2` | Manager |
| `CTR1` to `CTR4` | Counter staff. Can't see settings, rate changes or the financial reports |

### The business date

The apps don't use today's date. They read a business date from the `AppSettings` table, and the sample data sets it to October 19, 2026. That way overdue rentals and reports look the same whenever you run it. An admin can change the date on the Settings page.

### Run the tests

```
code\tests\run-tests.cmd old
code\tests\run-tests.cmd new
```

Run them one at a time, because they share a database. Each run takes about 5 minutes and starts the app for you. **It rebuilds the `RentalTrack` database**, so you lose any changes you made to the data. [`code/tests/README.md`](code/tests/README.md) says how to run only some of the tests and how to compare the two apps page by page.

### Nightly job

```
code\legacy\Jobs\nightly.cmd
```

This checks stock counts, moves the business date forward a day, puts customers with old unpaid invoices on hold, and clears out old log entries. On a real server you'd schedule it with Task Scheduler. Run `rebuild.cmd` again to get back to the original data. The new app has its own version, `code\rewrite\nightly.cmd`. Don't schedule both.

## License

[MIT](LICENSE)
