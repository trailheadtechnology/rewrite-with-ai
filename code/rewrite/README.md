# RentalTrack, the new app

This replaces the Web Forms app in `code/legacy`. It's a Blazor app on .NET 10 that uses the same `RentalTrack` database, with no changes to its tables, triggers or existing stored procedures. It adds one stored procedure, `usp_Rental_CalcAmount_Capped`.

## Run it

You need the .NET 10 SDK, SQL Server with your Windows account as an admin, and the database from `code/legacy/Database/rebuild.cmd`.

```
code\rewrite\start.cmd
```

Then open http://localhost:5080 and sign in with a code from the main README. To use another SQL Server or port:

```
code\rewrite\start.cmd localhost 5090
```

`start.cmd` builds the app first, and adds its stored procedure to the database if it isn't there. `build.cmd` only builds it, into `publish`. If you run the app without `start.cmd`, run `database\apply.cmd [server]` once first, and set the server in `appsettings.json`.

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

Some rules are in the database: the price after an extension, the saved invoice totals, the past-due hold and all stock changes. Where a page has to work out a number before it's saved, the same rule is also in `RentalTrack.Core`: `RentalPrice` and `InvoiceTotals`.

The price after an extension comes from `database/usp_Rental_CalcAmount_Capped.sql`. It's a copy of the old `usp_Rental_CalcAmount` with question 1 fixed. It has its own name because both apps can use the same database, and the old app has to keep the original. The old app never calls the new one.

- `RULES.md`: every business rule in the old app. It doesn't include the changes below
- `QUESTIONS.md`: the questions from the review, and what was decided
- `CHECKLIST.md`: what to check before you switch
- `RUNLOG.md`: what was done and when

## What works differently, on purpose

Everything else should work as it did in the old app.

### From building the new app

1. **Rentals and invoices in separate tabs stay apart.** In the old app, a button in one tab acts on the rental you opened last in any tab. See question 25.
2. **A double click counts once.** While the app is working on a click, more clicks on that page do nothing.
3. **You can type `<` before a letter.** The old app shows a server error for text like `<long>`.
4. **When something breaks, you see a short message** instead of a server error page. Details go to the app's log.
5. **Page addresses are new**, such as `/rentals/1041`. Bookmarks to old pages with an id in them open the same thing in the new app. The others open the closest list.
6. **The cursor starts in the employee code box** on the sign-in page.
7. **Invoices don't show a stray `|`** where a link is hidden.
8. **If the connection to the server drops**, the page says so and tries to connect again.

### Decided in the review

The number in brackets is the question in `QUESTIONS.md`.

**Prices and money**

9. **Extra days after a full week never cost more than another week** (1). 13 days for a Scissor Lift is $1,160.00, not $1,450.00. This also applies to extensions.
10. **Half cents in late fees round up** (5).
11. **Damage charges stop at the replacement value for all charges on an item together**, not for each one (7). Calculate shows the lowered amount.
12. **Payments, credits and repair costs can't have fractions of a cent** (11).
13. **A payment or credit is refused if the balance changed since the page opened** (8). The page then shows the new balance.
14. **A return is refused if someone else returned or extended the rental in the meantime** (9).
15. **An invoice includes charges added after its preview was opened** (10). The new preview shows first.
16. **An invoice shows the discount percent it was made with** (21).
17. **Void invoices print VOID at the top** (20).

**Who can do what**

18. **Extending checks hold and credit**, like a new rental. Managers can go past both (3).
19. **Only managers can change credit limits and the tax-exempt box** (12). New customers added by counter staff start at $5,000.00 and not exempt.
20. **Once a rental has started, only managers can cancel it or delete its damage charges** (13). The start date itself counts as started.
21. **A rental with damage can't be cancelled** (14).
22. **Counter staff can edit customers who have more than 10% discount**, as long as they don't change the discount to more than 10% (27).

**Checks and messages**

23. **Negative rates, late fees, replacement values and credit limits are refused.** Settings for days need whole numbers, zero or more (19).
24. **Two pieces of equipment can't have the same code** (29). Inactive equipment counts too.
25. **The payment page shows when a customer is on hold** (26).
26. **A new rental that doesn't start today gets a warning** before it's created (28).

## To do after the switch

These still work the way they did in the old app. All of them need a database change.

- **Extending after part of a rental is back** (question 4). The part that's back is still charged up to the new due date.
- **Reversed payments** (18). Reversing deletes the payment, with no record of it.
- **Sign-in** (24). There's still no password, only an employee code.
- **Deactivating equipment that's already back** (30). It has to wait until the whole rental is closed.
