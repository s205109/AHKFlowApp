# Progress: 263 early click on Add opens a dialog without profiles

- Task 1: done at 0f948356. Tests: 1372 component tests passed. The 15 new cases failed first, and each part of the fix taken out makes at least one of them fail. One change to the plan: the promotion test shows 25 rows, because with 10 rows the table takes its answer from the cache and never waits. Deferrals: none.
- Task 2: done at 7a4b1540. Tests: 1374 component tests passed. The new test failed first on both pages, in six runs of six. One change to the plan: the test closes the page from inside the renderer, because `DisposeComponentsAsync()` of bUnit 2.7.2 closes nothing when the renderer is busy. The new wait gives no error when the user leaves: 10 temporary cases passed, and 2 control cases failed as they should. Deferrals: none.
- Task 3: done at 10b5fbf5. Tests: the changelog check and the citation check passed. Deferrals: none.
