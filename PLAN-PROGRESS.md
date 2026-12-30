# Progress: 263 early click on Add opens a dialog without profiles

- Task 1: done at 0f948356. Tests: 1372 component tests passed. The 15 new cases failed first, and each part of the fix taken out makes at least one of them fail. One change to the plan: the promotion test shows 25 rows, because with 10 rows the table takes its answer from the cache and never waits. Deferrals: none.
