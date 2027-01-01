- Task 1: ed492697; browser tests 13/13, UI tests 169/169 of the touched components; no deferrals
- Task 2: b9e68ba4; browser tests 31/31, UI tests 329/329 with Hotkey in the name; no deferrals
- Task 3: 3a300d79; browser tests 33/33, UI tests 329/329 with Hotkey in the name; no deferrals
- Task 4: a1f0db4d; browser tests 30/30, UI tests with Hotkey or FailedLoad in the name all pass; no deferrals
- Task 5: e1955c38; docs, 18 kit pictures and the look beside the kit in both themes at 375, 768, 960, 1280 and 1440px; no deferrals
- Simplify: 404a4672; one shared theme helper, one refused answer, one method less; browser tests 20/20, UI tests 59/59
- Verify: `HotkeysDesignFlowTests` (6 tests, 10 cases) covers the page, the row in edit, the failed load, the phone list and touch; the look covers the rest
- Document: all acceptance boxes ticked; DESIGN.md, docs/design/README.md, the frontend CLAUDE.md and the changelog changed in Task 5
- Gate green at b348915f16357bf64ad93fc6affe4f901418da0d
- Review round 1, Claude review: 0 required, 2 optional; one comment corrected, one declined with a note in the item
- Gate green at 4331fbb3dc110217a3b8b24840efd862d72849be

## Failure edge to 4-execute (2026-12-31)

**Red evidence:**

```
CI run 53049911041, job build-test: HotkeysDesignFlowTests.Table_AtEachWidth_KeepsEveryColumnInView_AndHasThePencilFrom1280(960) failed. Ctrl+Shift+S is cut off. The Hotkey column has 98px of room at 960px. The combination needs 103px in a code font that is as wide as the one on the CI machine. With Consolas, Ctrl+Alt+Right needs 110px, so it is cut off on Windows too.
```

**Recovery task:** Recovery 1: from 960px to 1279px, give the space that the row buttons do not need to Hotkey and Action, and let the browser test measure with a wide code font on every machine.

- Recovery 1: 30a29f69; from 960px to 1279px the columns have 20, 26, 28, 14 and 12%, with 132px for the row buttons; `Table_AtEachWidth` measures with a wide code font and failed before the fix, once on the window sign and once on `Ctrl+Alt+Right`; browser tests 19/19, UI tests 364/364; no deferrals
- Simplify: nothing to simplify in the recovery
- Verify: `Table_AtEachWidth` covers the combination and the window sign at 960, 1279, 1280 and 1440px; looked at 960px in light and dark, with the focus ring on a row button
- Document: the row of the column widths in docs/design/README.md, and the spec
- Gate green at bbc457d2f69f82022427725ae0e5743cf3c6dec6

## Failure edge to 4-execute (2027-01-01)

**Red evidence:**

```
Outside review, round 1, on 7b023b55: 3 required findings. 1 PUSHBACK: below 960px the search field takes the full width, as the spec and the kit picture light-768.png say. 2 PARTIAL: in the phone list a cut-off description and the first line of an action show no full text on hover (HotkeyMobileList.razor:79 and :99). 3 CONFIRMED: the Details button in a row has no tooltip (HotkeyMobileList.razor:83).
```

**Recovery task:** Recovery 2: in the phone list, give the description, the action and the Details button their hover text, with a test that fails first. In the item, say that the 360px limit holds from 960px.

- Recovery 2: a3d46fc3; the phone list shows the full description, the full action and "Details" on hover; `Row_ShowsTheFullTextsAndTheNameOfItsButton_OnHover` failed first on each of the three; UI tests 330/330 with Hotkey in the name, browser tests 16/16; no deferrals
- Simplify: nothing to simplify in the recovery
- Verify: the new test reads the three hover texts; `PhoneList_OpensWithTheKeyboard_AndSelectModeHidesTheAddButton` and `HotkeysMobileFlowTests` cover the rest of the list
- Document: the item says that the 360px limit holds from 960px; the spec has the hover text of the phone list
- Gate green at 6c200d027e8cd287521d282fc03309196a8e8f49
