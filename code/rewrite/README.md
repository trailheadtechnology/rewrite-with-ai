# RentalTrack, the new app

This replaces the Web Forms app in `code/legacy`. It's a Blazor app on .NET 10 that uses the same `RentalTrack` database, with no changes to its tables, triggers or stored procedures.

## Run it

You need the .NET 10 SDK, SQL Server with your Windows account as an admin, and the database from `code/legacy/Database/rebuild.cmd`.

```
code\rewrite\start.cmd
```

Then open http://localhost:5080 and sign in with a code from the main README. To use another SQL Server or port:

```
code\rewrite\start.cmd localhost 5090
```

`start.cmd` builds the app first. `build.cmd` only builds it, into `publish`. Without `start.cmd`, the app uses the server in `appsettings.json`.

## Nightly job

Run `build.cmd` once, then schedule this with Task Scheduler, after close:

```
code\rewrite\nightly.cmd [server]
```

It runs the same four steps as the old job, in the same order. If one fails, the rest don't run and the exit code is 1.

**Run only one nightly job.** When you switch, turn off the old one. If both run, the business date moves two days.

## Test it

```
code\tests\run-tests.cmd new
```

See `code/tests/README.md`. The tests rebuild the database, so don't point them at one you need.

## Where things are

| Folder | What's in it |
|---|---|
| `src/RentalTrack.Core` | The business rules and the database calls. No web code |
| `src/RentalTrack.Web` | The pages. They show results and pass on clicks |
| `src/RentalTrack.Nightly` | The nightly job |

Some rules are in the database, which I wasn't to change: the price after an extension, the saved invoice totals, the limit on damage charges, the past-due hold and all stock changes. Where a page has to show a number before it's saved, the same rule is also in `RentalTrack.Core`: `RentalPrice` and `InvoiceTotals`.

- `RULES.md`: every business rule in the old app
- `QUESTIONS.md`: decisions for you
- `CHECKLIST.md`: what to check before you switch
- `RUNLOG.md`: what was done and when

## What works differently, on purpose

Everything else should work as it did in the old app, including things that look like mistakes. Those are in `QUESTIONS.md`.

1. **Rentals and invoices in separate tabs stay apart.** In the old app, a button in one tab acts on the rental you opened last in any tab. See question 25.
2. **A double click counts once.** While the app is working on a click, more clicks on that page do nothing.
3. **You can type `<` before a letter.** The old app shows a server error for text like `<long>`.
4. **When something breaks, you see a short message** instead of a server error page. Details go to the app's log.
5. **Page addresses are new**, such as `/rentals/1041`. Bookmarks to old pages with an id in them open the same thing in the new app. The others open the closest list.
6. **The cursor starts in the employee code box** on the sign-in page.
7. **Invoices don't show a stray `|`** where a link is hidden.
8. **If the connection to the server drops**, the page says so and tries to connect again.
