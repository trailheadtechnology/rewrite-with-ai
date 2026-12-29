# Run log

All times are from the system clock of the machine doing the work.

## Timeline

- 2026-12-29 11:16:32: Session started. Run log created.
- 2026-12-29 11:16:32: Stage 1 started.
- 2026-12-29 11:22:23: Stage 1 finished. 119 rules listed, each checked against the code twice.
- 2026-12-29 11:22:32: Stage 2 started.
- 2026-12-29 11:46:34: Stage 2: first 109 tests written, 108 pass on the old app
- 2026-12-29 11:59:45: Stage 2: 302 tests written, 292 pass on the old app, 10 wrong guesses to fix
- 2026-12-29 12:04:59: Stage 2: all 302 tests pass on the old app, first run
- 2026-12-29 12:09:29: Stage 2: second run in a row on the old app: Total: 302, Errors: 0, Failed: 0, Skipped: 0, Not Run: 0, Time: 267.262s

## Notes by stage






### Stage 1

- The old app built and the sample database rebuilt without problems.
- For the second check I printed the code at every line cited in RULES.md and read it next to the rule. One citation was wrong (the 20-rental history pointed at the wrong file) and one rule needed clearer words (how late days are counted). Both are fixed.
- Python isn't installed on this machine, so the checking script had to be rewritten for Node.
