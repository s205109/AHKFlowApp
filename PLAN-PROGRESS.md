# Plan progress: backlog 264

- Task 1: done at 1229b4e7. Tests: the two new browser tests failed first. The first one showed "Processing logout callback...", as on TEST. Then all 25 browser tests of login, start, shell and changelog passed. Deferrals: a real login that returns to its page, and a real logout, are for the owner on TEST after the merge.
- Closing step 1 (simplify): done inline. The login settings are in one place in the stand-in. Nothing else to simplify.
- Closing step 2 (verify): the browser test with the real login script, in an app that is not Development.
- Closing step 3 (document): the changelog, and a comment in the script that says when to remove it. All 5 boxes are true.
- Gate green at fa891690: build 0 warnings, format, 78 PowerShell suites with 0 reused, coverage (line 94.9%, branch 82%) with all browser tests in it, `git diff --check origin/main...HEAD`.
