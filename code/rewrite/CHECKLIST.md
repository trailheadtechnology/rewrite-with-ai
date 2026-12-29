# Before you switch

Tick each one when you're happy with it.

## Decide

- [x] Answer the questions in `QUESTIONS.md`. Done on 2026-12-29.
- [x] Agree to the first eight items in "What works differently, on purpose" in `README.md`. Done on 2026-12-29.
- [ ] Read the rest of that list, which came from your answers.
- [ ] Decide who can reach the app. Anyone who can open it can sign in with only an employee code (question 24).

## Try it yourself

Start it with `code\rewrite\start.cmd`. It uses the local sample data.

- [ ] Write a rental, extend it, add damage, return part of it, then the rest.
- [ ] Invoice it, take a payment, reverse the payment, add a credit memo.
- [ ] Void an invoice, and make a new one for the same rental.
- [ ] Open each report and compare one total you know.
- [ ] Sign in as counter, manager and admin. Check that each sees the right menu.
- [ ] Print an invoice on your own printer. I only checked it on screen.

## Set up the server

None of this has been done or tested. I only ran the app on this machine.

- [ ] Choose where it runs, and how staff reach it. `start.cmd` only answers on the machine it runs on.
- [ ] Use HTTPS if it's reached over a network.
- [ ] Run it as a Windows account that can use the `RentalTrack` database.
- [ ] Set the SQL Server name in `appsettings.json`.
- [ ] Test it with as many people signed in as on a busy day. The tests use one or two at a time.
- [ ] Try it in the browsers staff use. I only used Edge.

## On the day

- [ ] Ask everyone to finish what they're doing in the old app. A rental that isn't created yet doesn't carry over.
- [ ] Back up the database.
- [ ] Turn off the old nightly job, then schedule `nightly.cmd`. If both run, the business date moves two days.
- [ ] Stop the old app and start the new one.
- [ ] Open one rental, one invoice and one customer statement you know.

**To go back:** stop the new app, turn its nightly job off, and start the old app and its job. Both use the same database and nothing has to be converted. The new app adds one stored procedure, which the old app doesn't use, and changes none of the existing ones.

Signed off by: ______________________  Date: ______________
