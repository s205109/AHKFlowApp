# Plan progress — backlog 229

- Task 1: done at -. Tests: E2E slice 98 passed in 89.02 s (attempt 2; attempt 1 void on the end CPU check). Deferrals: none.
- Task 2: done at 8251010e. Tests: VersionHistoryFlowTests 4 of 4 passed. Deferrals: none.
- Task 3: done at 934f793. Tests: ShortcutWarningFlowTests 8 of 8 passed. Deferrals: none.
- Task 4: done at 9db4b01. Tests: NoProfileNotice, ProfileScriptDownload, RawHotstring 7 of 7 passed. Deferrals: none.
- Task 5: done at 79724be. Tests: FirstPageLoadAdoptionTests 3 of 3 passed; E2E slice 98 passed in 92.18 s (before 89.02 s). Deferrals: none.
- Task 6: done at -. Tests: probe at mask F and mask 3, new path 60 completed, 0 helper failures, 0 misses of 5 s at each; old path missed 9 of 60 and 41 of 60. Deferrals: none.
- Task 7: done at e7d99f02. Tests: citation check clean for plan, spec and item; PR 513 description applied. Deferrals: none.
- Simplify: reviewed inline on reuse, quality, efficiency and altitude; Task 3 already folded the two ShortcutWarning helper pairs; nothing further to simplify.
- Verify: the changed surface is the E2E tests; each changed class passed, the E2E slice passed 98 of 98 after the change, and the Task 6 probe met its pass rule at both masks.
- Document: boxes ticked; ADR 0017 amendment on the branch; testing-workflow.md names the reload ban; plan steps ticked.
- Gate green at ee87fd03. Coverage ran at 76b08073; only a .md changed after it, so the PowerShell slice (80 of 80) and diff --check ran again at ee87fd03.
