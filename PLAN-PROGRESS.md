- Task 1: done at d27efce0. Tests: pass, all 1422 UI tests. Deferrals: none.
- Task 2: done at 5238dcfc. Tests: pass, all 1436 UI tests and 27 browser tests. Deferrals: none.
- Task 3: done at d0cfa1ff. Tests: changelog and citation checks pass, toast looked at in 12 pictures. Deferrals: none.
- Task 4: done at 62555f24. Tests: the owner did all six steps, all as expected. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: ExpiredSessionFlowTests in the browser, 3 of 3, and the owner's check with a real login.
- Document: design table, frontend CLAUDE.md, changelog and CONTEXT.md updated, all boxes ticked.

## Gate red at 7a855e84 (2026-12-30)

- Coverage: `FirstPageLoadAdoptionTests.NoTestOpensAPageItself` failed. `ExpiredSessionFlowTests` called `ReloadAsync`, which ADR 0017 forbids.
- Recovery task: Task 5: open the app with an ended session through `FirstPageLoad.OpenAsync`, in a test of its own.

- Task 5: done at 8d3d10a1. Tests: pass, all 133 browser tests. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: ExpiredSessionFlowTests in the browser, 4 of 4. No app code changed after the check with a real login.
- Document: the plan names the new test. Nothing else to document.
- Gate green at aa860d7f.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Claude review round 1, finding 1, required, data loss. HotstringsContent.razor:416 and HotkeysContent.razor:438 return TotalItems = 0 after a failed load. MudDataGrid 9.3.0 then goes to page 1 and loads again, and ClearEditingIfMissing drops the row in edit of page 2. Finding 2, optional: CategoriesContent.razor:118 has the same jump.
```

**Recovery task:** Task 6: a row in edit on page 2 stays after a failed load, on Hotstrings, Hotkeys and Categories

- Task 6: done at 92edd839. Tests: 3 new cases failed first, now pass, all 1439 UI tests. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: RowInEdit_OnTheSecondPage_StaysAfterAFailedLoad, on Hotstrings, Hotkeys and Categories.
- Document: the plan names the new test. The changelog text already says that the row stays.
- Gate green at 002686eb.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Claude review round 2, finding 3, required, data loss. HotstringsContent.razor:420 keeps page 2 for a new unsaved row, but that row belongs to page 1, so the next good load drops it. Finding 4, optional: a row of page 1 in edit, then Next with a failed load, then a good Reload, also drops the row.
```

**Recovery task:** Task 7: keep the page after a failed load only when the row in edit belongs to that page

- Task 7: done at 5c794c53. Tests: 3 new cases failed first, now pass, all 1442 UI tests. Deferrals: none.
- Simplify: nothing to simplify.
- Verify: RowInEdit_OfTheFirstPage_StaysWhenTheSecondPageFails, on Hotstrings and Hotkeys.
- Document: the plan names the new test. Nothing else to document.
- Gate green at 1828b1c7.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Claude review round 3, finding 5, required, data loss. HotstringsContent.razor:423 and HotkeysContent.razor:444. A row of page 2 is in edit and page 3 fails. The table goes to page 1, and a good load there drops the row. Findings 1, 3, 4 and 5 all come from choosing a page through the total.
```

**Recovery task:** Task 8: after a failed load, a good load on any page keeps the row in edit, proven with a random-order test

- Task 8: done at 77a3e305. Tests: 2 new cases failed first, now pass, all 1444 UI tests. A temporary random-order test made 1701 checks after a failed load, and lost no text. Deferrals: none.
- Simplify: one rule, the kept row, took the place of the page numbers in the total.
- Verify: RowInEdit_OnTheSecondPage_StaysAfterAFailedLoad and RowInEdit_OfTheFirstPage_StaysWhenTheSecondPageFails. Four cases of the first fail without the rule.
- Document: nothing to document. The item already says that the row stays.
- Merged origin/main (265) at 6dd343f4. Tests: pass, all 1449 UI tests, with the tests of 265.
- Gate green at 3db22882.

## Failure edge to 4-execute (2026-12-30)

**Red evidence:**

```
Claude review round 4, finding 6, required, correctness. HotkeysContent.razor:457 puts a kept row back after BulkDeleteAsync deleted it, because that method does not end the edit. DeleteAsync and MobileBulkDeleteAsync have the same gap on Hotstrings and Hotkeys.
```

**Recovery task:** Task 9: every delete that works ends the edit of the deleted row, on Hotstrings and Hotkeys

- Task 9: done at 765aa0c5. Tests: 5 of 6 new cases failed first, now pass, all 1455 UI tests. Deferrals: none.
- Simplify: one method per page, EndEditOfDeleted, for all three ways to delete.
- Verify: HotkeyInEdit_KeptAfterAFailedLoad_IsGoneAfterItsDelete and the same test for a hotstring.
- Document: the plan names the new tests. Nothing else to document.
- Gate green at 63bd31c8.
