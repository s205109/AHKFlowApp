# Plan progress — backlog 251

- Task 1 done in `3c620e7f`. The wait for a route's signal ends after 60 seconds, and its message names the limit.
  - Before the change, a compile that takes 20 seconds longer failed the case after 15 seconds, with the message from CI. After it, the case passes.
  - A route that ends fails after 3 seconds with its output. A route that hangs fails after 60 seconds.
  - Suites on Windows: `CoverageRunnerLanes` 6, `TestFastDotnetProgress` 14, `LanePool` 35, `MeasureTestModes` 38, `TestFastPowerShellMode` 7, `CiPowerShellSuiteRunner` 102 cases passed.
  - Deferrals: none.
- Simplify: nothing to simplify. The code change is one number, one message and one comment.
- Verify: the three checks above and the six Suites. No new case, the plan says why.
- Document: the item has the Cause, the Fix and all boxes ticked.
