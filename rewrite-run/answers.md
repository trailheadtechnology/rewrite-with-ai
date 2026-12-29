# The answers to the AI's 30 questions

This is the reply to the review at the end of stage 6. The numbers match the questions in `code/rewrite/QUESTIONS.md`, which has each question with its example, suggestion and decision.

If you want to try the rewrite yourself, read this after your own run.

---

Here are my decisions. Use your suggestion for everything except where I say otherwise below. Don't stop to ask me anything else. If something is unclear, pick the simplest choice that fits these answers and write it down in RUNLOG.md.

**1. Fix it.** It's a bug. A shorter rental should never cost more than a longer one. Cap the extra days at one week's price, so 13 days for the Scissor Lift is $1,160.00. Do this for new rentals and for extensions. Yes, you may change the stored procedure for this one.

**Your suggestion, yes:** 3, 5, 7, 8, 9, 10, 11, 12, 13, 14, 19, 20, 21, 25, 26, 27, 28 and 29.

**Keep what the old app does:**

- 2: intended. The late fee is the only charge for late days.
- 4: keep it for now.
- 6: don't tax damage.
- 15: intended. An early return costs the same.
- 16, 17 and 23: keep, as you suggested.
- 18: keep it for now.
- 22: keep it. Nobody uses Aging for past dates.
- 24: leave sign-in as it is for now.
- 30: keep it for now.

List 4, 18, 24 and 30 in code/rewrite/README.md as things to do after the switch.

**Database.** Question 1 is the only database change I'm approving. Don't edit anything under code/legacy. Put the changed procedure in its own script under code/rewrite, and apply it only when the new app is set up or tested. The old app has to keep running with the original procedure.

**Tests.** The same tests should still run against both apps. Where a decision changes a result, keep the old app's expected result and add the new app's next to it, with the question number and my decision. Add tests for decisions that have none yet, such as 29. Then run everything twice in a row on the new app and once on the old one.

**The eight differences** listed in code/rewrite/README.md are fine. Add the ones from today's decisions.

**Checklist.** There's no real server for this project, so leave the server and switch-over items as they are.

Write the decisions into QUESTIONS.md, finish RUNLOG.md, commit, tag `stage-7-review`, and give me the final report. Leave the new app stopped when you're done.
