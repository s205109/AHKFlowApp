- Task 1: done at 642f757a. Tests: Buttons_HaveTheHeightOfTheDesign_AndSmallerOnesKeepTheirOwn failed first with 32 in place of 36, and passes now. A temporary test measured 100 states of the app at 375, 768 and 1440px wide with the real rule. Every height is right. Deferrals: none.
- Simplify: nothing to simplify. The branch adds one block of style rules and one test. The review angles ran inline, because the plan says to work without subagents.
- Verify: DesignSystemFlowTests.Buttons_HaveTheHeightOfTheDesign_AndSmallerOnesKeepTheirOwn failed before the rule and passes now. The measurement of 100 states covers wrapping and scrollbars, which the test does not check.
- Document: item boxes, plan steps, docs/design/README.md, CHANGELOG and changelog.json updated. Nothing else to document.
- Gate green at 76d80591. The first run stopped in step 4, because the laptop had no free memory. Step 4 then ran again in full on the same revision.

## Failure edge to 4-execute (2026-12-31)

**Red evidence:**

```
DesignSystemFlowTests.Buttons_HaveTheHeightOfTheDesign_AndSmallerOnesKeepTheirOwn, with the opening animation of a dialog slowed from 0.1 to 3 seconds:
Expected height to approximate 36F +/- 0.1F because a text button in a dialog, but 32.663696F differed by 3.3363037F.
During the animation BoundingBoxAsync reads 19.7 to 32.7 for a button of 36px. offsetHeight reads 36 at every moment.
Review finding 1 of round 1, by the Claude reviewer: the test can read the height while the dialog still grows.
```

**Recovery task:** Task R1: read the height without the scale of an animation, with offsetHeight.

- Task R1: done at 96f7d3fe. Tests: Buttons_HaveTheHeightOfTheDesign_AndSmallerOnesKeepTheirOwn passes with the opening animation slowed to 3 seconds, still fails on the old style with 32 in place of 36, and passes on the new style. Deferrals: none.
- Simplify: nothing to simplify. The fix changes one helper of two lines.
- Verify: the three runs of Task R1. No app code changed after the first pass.
- Document: nothing to document. The item boxes stay true. `main` with backlog 269 is merged in.
- Gate green at 20a8ae30.
