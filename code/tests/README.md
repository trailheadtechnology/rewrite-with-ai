# RentalTrack tests

These tests use RentalTrack through its web pages in a real browser, then check what was saved in the database. The same tests run against the old app and the new one.

## Run them

From the root of the repo:

```
code\tests\run-tests.cmd old
code\tests\run-tests.cmd new
```

The command builds the app, starts it on a free port, runs every test and stops it again. It takes about 5 minutes for the old app.

**It rebuilds the `RentalTrack` database.** When it's done, the original sample data is back.

To use another SQL Server, or run only some of the tests:

```
code\tests\run-tests.cmd old localhost
code\tests\run-tests.cmd old .\SQLEXPRESS -class "*Returns"
```

The old app always uses the server in its `Web.config`, so change that too.

You need everything in the main README, plus the .NET 10 SDK and Microsoft Edge.

## How it's put together

| Folder | What's in it |
|---|---|
| `Scenarios` | The tests. They only use names like `Ui.Return.Complete`, so they don't know which app they're running |
| `Apps` | How each app maps those names to its own pages and controls |
| `Harness` | Starting the app, the browser, and the database |

- `rebuild.cmd` runs once at the start. Before each test, the database is restored from a backup of that data, so tests can run alone or in any order.
- Tests never run in parallel, because they share one database.
- Expected values were taken from the old app. Where the new app differs because of a decision in `code/rewrite/QUESTIONS.md`, the test has both results. `Decided("Question 5: ...", old, new)` picks the right one.
- Runs against the new app also add its stored procedure (`code/rewrite/database/apply.cmd`). Runs against the old app don't. The original database is back at the end of either.

## Compare the two apps side by side

```
code\tests\compare.cmd C:\temp\compare
```

This opens 68 page states in both apps, on the same data, and saves a picture of each one in that folder. `report.txt` says where the words, buttons or boxes differ. Add the start of a name to do only some of them, such as `invoice`. It rebuilds the database too.
