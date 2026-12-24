# Plan progress: backlog 244

- Task 1: done at 17bfeb64. Tests: pass, both CategoryChipsLayoutFlowTests cases, and 107 tests in CategoryFilterChipsTests, HotstringsPageTests and HotkeysPageTests. Deferrals: none. Without the fix, both browser cases failed: 300.375 before, 388.375 after, a jump of 88 px.
- Simplify: nothing to simplify. Reviewed the diff inline, without the /simplify agents. The pages lost their own wrapper, their `@if` and their `.chip-strip` rule.
- Verify: the new browser test fails without the fix and passes with it. A temporary probe covered 32 cases of width and category count, a visible scrollbar, the Tab key and a click. The numbers are in the item.
- Document: CHANGELOG.md and its JSON file, the UI project's CLAUDE.md, item boxes ticked.
