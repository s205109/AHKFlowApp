- Task 1, the theme class and the CSS file: done at 7b83282f. Tests: Fast pass, E2E 103 of 103 pass. Deferrals: none.
  - Ruling: a full-screen dialog keeps its square corners. The plan's 8px rule also rounded those. Cost if wrong: none, it is MudBlazor's own look.
  - Ruling: the active menu link gets its light background through MudBlazor's own variable, so hover, focus and pressed have it too. The plan's rule covered rest only, and the green text read 4.40:1 in the other states. Cost if wrong: no separate hover color on the active link in light.
  - Measured in the browser: weight 600 of Roboto is a loaded font, the app bar is 64px high, and the chart bars are #4C7939 and #74B85C.
- Task 2, button states, status colors and copper Delete: done at 3dcc328d. Tests: Fast pass, E2E 104 of 104 pass. The new browser test failed first on the light hover background. Deferrals: none.
  - Ruling: the shadow rule of Task 1 now leaves out the kind switch (`.mud-toggle-item`). A selected item is a filled button, so it got a raised shadow. Cost if wrong: none, it is MudBlazor's own look.
  - Measured in the browser: filled and text alerts, all chips and small status text read at least 4.72:1 in both themes. The dark "Text" kind chip was not measured. The spec leaves it for a later item.
- Task 3, one delete confirmation: done at a021832e. Tests: Fast pass, E2E 105 of 105 pass. The new browser test failed first, because the dialog had no Cancel button of its own class. Deferrals: none. Rulings: none.
- Task 4, titles, headings and focus after navigation: done at 7b1a2459. Tests: Fast pass, E2E 105 of 105 pass. Both new checks failed first. Deferrals: none.
  - Ruling: fields stay 16px on wide screens. MudBlazor gives a field the Subtitle1 size, so the design's 18px subtitle made every field bigger. The design's 14px field also has a height of 40px, so that comes with the page items. Cost if wrong: field text is 2px bigger than in the kit until then.
  - Measured in the browser at 360px, 599px and 600px: every page has one h1, 26px below 600px and 31px from 600px. Home fits at 360px. The field rule came after the test run. Task 5's run covers it.
- Task 5, code and figures: done at b151e329. Tests: Fast pass, E2E 105 of 105 pass. Deferrals: none.
  - Ruling: a field that holds code is 14px like all code, and 16px below 600px. This covers the Raw definition, the Raw hotkey body, and a profile's header and footer. Cost if wrong: one CSS rule.
  - Ruling: a long trigger in the mobile list ends in an ellipsis inside its code box. The new box would push the replacement away. Cost if wrong: the whole trigger shows only after a tap on the row's Edit.
  - Ruling: the code box in the Hotkeys grid is smaller than other code, with less cell padding. The normal box cut off "Ctrl+Alt+M" at 1280px. Cost if wrong: that text is 2px smaller than other code.
  - Ruling: the light code colors are also on `:root`, because the startup error screen has no theme element around it. Cost if wrong: none.
  - Measured in the browser at 960px, 1280px, 1440px and 1920px: every hotkey fits from 1280px. At 960px the longer ones are cut off, as before this item.
- Task 6, documents and the visual check: done at 7cd0f6b0. Tests: the Gate follows. Deferrals: none.
  - Ruling: the rule about UI items also has a paragraph in Stage 0 of `workflow.md`. The process checker refuses a rule in `AGENTS.md` that links to no stage. Cost if wrong: one paragraph.
  - The visual check covered 11 pages, two themes and seven widths, next to the kit. No page is wider than its window. It found one fault, a stretched code box on Known shortcuts, and that is fixed.
  - Differences from the kit that no plan covers: column headers and field labels are not uppercase, the active menu link is gray in dark, the default star is black instead of amber, and `.ahk` in Home's first text is a chip instead of code. They stay for the page items.
  - Simplify: read the whole change. Nothing to simplify.

## Failure edge to 4-execute (2026-12-24)

**Red evidence:**

```
Review round 1 on a612c0d0: the Claude review has 3 required findings and 1 optional. The Outside
review has 1 required finding, the same as recovery task 1.
Dark theme, touch, after a tap: Save 1.43:1, Reload 1.49:1, Delete 1.51:1. The minimum is 4.5:1.
Focus ring on a toast's Close button: 1.08:1 to 2.64:1. The minimum is 3:1.
Font of "Paste your .ahk script": Roboto, Helvetica, Arial, sans-serif. The design says the code font.
```

**Recovery task:** the four tasks below, in one pass.

- Recovery 1, required, both reviews, CONFIRMED: a filled button, floating button and clickable
  filled chip keep a readable fill in dark after a tap on a touch screen.
- Recovery 2, required, Claude review, CONFIRMED: the focus ring on a toast's Close button reads at
  least 3:1 in both themes.
- Recovery 3, required, Claude review, CONFIRMED: the import field shows code in the code font. So
  does the version history, for a Raw definition, a trigger and a key.
- Recovery 4, optional, Claude review, CONFIRMED: menus and select lists have 8px corners. A tooltip
  keeps 4px.


- Recovery 1, fills after a tap: done at d09d743b. The new browser test failed first, with `rgb(160, 209, 142)` after a tap. Deferrals: none.
  - Ruling: the fill goes through MudBlazor's own color variable, not through a second rule for touch screens as both reviews proposed. MudBlazor then picks every state itself, and three long selectors go away. Cost if wrong: a new MudBlazor version that names the variable differently, and the browser test sees that.
  - Measured on a touch screen in dark: 4.72:1 primary, 6.46:1 secondary, 6.18:1 tertiary. The chosen kind in the editor reads 4.72:1.
- Recovery 2, the ring on a toast: done at d09d743b. The new browser test failed first. Measured on the four kinds of toast: at least 4.72:1 in dark and 5.42:1 in light. Deferrals: none.
- Recovery 3, the code font: done at bc6e8b21. Four checks failed first. Deferrals: none.
  - Ruling: a trigger and a key in the version history are in the code font too, because the kit shows them so. Cost if wrong: two class names.
  - Ruling: the trigger in the desktop Hotstrings grid stays normal text, as before this item. The kit shows it in a code box, and that column is too narrow for one. It belongs to the Hotstrings page item. Cost if wrong: one more difference from the kit until then.
- Recovery 4, corners of menus and select lists: done at d09d743b. Measured in the browser: 8px, and 4px on a tooltip. No test, because it is a look only.
- Closing steps after the recovery: Simplify: nothing to simplify. Verify: the browser tests above, and a look at every changed part in both themes. Document: nothing to document, and the boxes stay ticked.
