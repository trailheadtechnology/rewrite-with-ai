# The rewrite prompt

This is the prompt that produced `code/rewrite` and `code/tests`, with a couple of small edits. It ran in Claude Code on Windows, in a clone at the `start-here` tag. The AI worked through stages 1 to 6 on its own and then stopped for the review. The answers it got are in `answers.md`.

To use it on your own app, change the first paragraph, the folder names and the section about the new app.

---

Rewrite the app in this repo, an ASP.NET Web Forms equipment rental system, as a new app on .NET 10 with Blazor. Start with README.md. You're on the Windows machine where the old app runs.

This is a full replacement. Users stay on the old app until the new one is finished, then everyone switches at once.

I'm away while you work. Do stages 1 to 6 without stopping, and don't ask me anything along the way. Save your questions for the review at the end. Stop early only if you can't go on at all, and say why in the run log.

This session is timed. Your first action is to print the current date and time and start code/rewrite/RUNLOG.md.

## Run log

Add a line with the date and time to RUNLOG.md whenever you:

- start or finish a stage
- add a question to QUESTIONS.md
- start or finish the review with me

Take every time from the system clock. Never estimate one. For each stage, also note what went wrong and what had to be redone.

## Stages

Do these in order. At the end of each one, commit and add a local Git tag with the name shown.

1. **Old app understood** (`stage-1-understood`). Read the pages, code-behind, stored procedures, triggers and jobs. List every business rule in code/rewrite/RULES.md in plain English, with its file and line, every other place the same rule appears, and how sure you are of it. Check each one against the code a second time before you move on.
2. **Tests written** (`stage-2-tests`). Write tests that record what the old app does today, and run them against it. All of them must pass on the old app.
3. **First screen working** (`stage-3-first-screen`). Set up the new solution, sign-in, layout and menu, then build the equipment return page. Use it in a browser next to the old one, and fix what's wrong before you build more pages.
4. **All screens working** (`stage-4-all-screens`). Build everything else. Add any rule you find that isn't in RULES.md yet.
5. **Tests pass** (`stage-5-tests-pass`). Run the same tests against the new app. For each failure, write down what differs and why in RUNLOG.md, then fix the new app. Don't change an expected result. Then compare each page in both apps side by side.
6. **Ready to go live** (`stage-6-live`). Do a full run-through of the new app from a fresh database, and write a short checklist for me to sign off.
7. **Review** (`stage-7-review`). Show me QUESTIONS.md and the checklist, and **stop until I answer**. Then make the changes I decide on, update the tests that cover them with my decision named next to each new expected result, and run everything again.

## Questions for me

When you can't tell whether the business wants something the old app does, don't decide for me and don't wait. Build it the way the old app does it, and add it to code/rewrite/QUESTIONS.md with:

- the question, in one or two plain sentences
- an example with real numbers from the sample data
- the file and line
- what you'd suggest, and which tests would change

Put the questions that affect money first.

## The new app

- Put it in code/rewrite. Don't change anything under code/legacy.
- Every page, report, role and job in the old app needs a replacement.
- Keep the same general look and the same words on screen, so staff don't need retraining. Fix layout only where it's awkward.
- Use the same database and data. Don't change a table, trigger or stored procedure. If you think one should change, add it to QUESTIONS.md.
- Keep business rules out of the pages, each in one place, where they can be tested.
- Use Windows authentication for SQL Server. No secrets in the repo.
- Check package names, versions and APIs against the official docs.

## The tests

- Put them in code/tests, with xUnit on .NET 10.
- The old app's behavior is the expected result. Get expected values by running it, not by deciding what they should be.
- Choose the cases yourself from what the code does. Cover every module, and go deepest where the app calculates money, changes stock or changes a status. Include values at and on each side of every limit in the code.
- Test refusals as well as successes. Check both what the user sees and what ends up in the database.
- Drive the apps from outside through their web pages. Keep the scenarios apart from the code that knows each app's URLs and controls, so both apps run the same scenarios.
- Each test starts from known data and passes alone or in any order. Database/rebuild.cmd restores the sample data. Don't run tests that write to the database in parallel.
- Show that the tests can fail. In a temporary copy outside the repo, change at least five behaviors in different modules, one at a time, and confirm a test catches each. Delete the copy afterward.

## Rules for the session

- Work only inside this clone. Don't read other folders on this machine or earlier AI sessions.
- All people, companies and data are fictional. Keep it that way.
- Commit in small steps with plain messages. Don't push.
- Write documents plainly, with no hype and no em dashes.
- Report failures as they are. Don't skip, weaken or delete a test to get a pass.

## Done means

1. One command starts the new app, and another runs all the tests against either app.
2. The suite passes twice in a row on the old app at stage 2, and twice in a row on the new app at stage 5, and again after the review.
3. code/rewrite/README.md says how to run the app and lists every behavior we changed on purpose.
4. RUNLOG.md is complete.

When you finish, print the date and time. Then report the time each stage took, the number of tests, every difference the tests found in the new app, and anything that isn't finished.
