# AHKFlowApp.UI.Blazor

Blazor WebAssembly PWA frontend for AHKFlowApp.

## Conventions

- MudBlazor components for all UI — no raw HTML inputs or buttons
- `[Inject]` properties with `= default!` for DI
- `_loading = true` before async calls, `false` after
- A component that loads its own list numbers its loads with `LoadSequence` from `Helpers/`. It takes the number when the user acts, before any other wait, such as the reload of a table. After each wait it changes nothing when its load is no longer the newest one, and that includes `_loading`. When a table and a second list on one page load by themselves, each has its own flag, and the page renders when a flag changes. A `MudDataGrid` or `MudTable` with `ServerData` does not need this, because MudBlazor cancels the old load. Example: `Components/Profiles/ProfilesContent.razor`.
- `ISnackbar.Add(text, severity)` for success/error feedback. `Services/AppSnackbar.cs` decides the look, the place and the time of every toast with text, so a call sets none of these. A toast with markup or a component gets the time of a success. Only two messages stay, with `RequireInteraction`: one that tells the user to repair something, and the one for an expired session.
- Show the text of a failed request, from `ApiErrorMessageFactory.Build`, with `ErrorAlert` from `Components/Common/` or with `ISnackbar.Add`. For `ApiResultStatus.SessionExpired` that text is empty, and both then show nothing, because `Layout/ExpiredSessionToast.razor` tells the user. A page with an error text of its own leaves it out for that status. Example: `Pages/Home.razor`. Settings is the exception: it says that the settings are not in the account, because the new theme already shows. After a failed load, keep a row in edit on the screen.
- `IDialogService.ShowAsync<T>` for create/edit forms with non-trivial layouts (multi-section, tabs, file upload, etc.)
- Inline `MudTable` row editing is acceptable for simple tabular CRUD (≤6 short fields). Example: categories page.
- `MudDataGrid` with server-side sort/filter for larger list pages. Examples: hotstrings, hotkeys pages.
- Bulk-select + delete toolbar for multi-row deletion. Examples: hotstrings, hotkeys pages.
- `DialogService.ConfirmDeleteAsync(...)` from `Components/Common/DeleteConfirmation.cs` for every delete confirmation. Cancel has the first focus, so Enter right after it opens keeps the record. A delete button is copper, `Color.Tertiary`. `Color.Error` is only for errors that the system reports.
- The look of the app is in two files. A value that MudBlazor has a slot for, such as a color or a text size, goes in `Layout/AhkFlowTheme.cs`. Every other shared value goes in `wwwroot/css/design-system.css`. Both follow `docs/design/DESIGN.md`. The places that differ on purpose are in `docs/design/README.md`.
- A page title is `PageHeader` from `Components/Common/`, which draws a `Typo.h2` with `HtmlTag="h1"`. Each page has one `h1`. Only Home draws its own. After a navigation the focus moves to it. A dialog title is `Typo.h4` with `HtmlTag="h2"`.
- Code outside a `code` or `pre` element gets the class `ahk-code`. A field that holds code gets `ahk-mono`.
- Use `Icons.Material.Outlined` for every icon. A filled icon has a meaning, and only two have one: the star of the default profile and the dot in Recent activity. For a warning use `Outlined.WarningAmber`, because MudBlazor draws `Outlined.Warning` as a solid triangle. For an empty star use `Outlined.StarBorder`, because `Outlined.Star` is solid too. `FilledIconGuardTests` fails on any other filled icon name, on `Outlined.Warning` and on `Outlined.Star`. It reads names only, so look at a new icon in the app too. A new filled icon needs a meaning before it goes on that test's list.
- No `StateHasChanged()` after standard event handlers — Blazor re-renders automatically
- For list pages that need mobile support: render both branches as plain `.desktop-branch` and `.mobile-branch` containers, then gate visibility in the scoped `.razor.css` of the page's content component at `959.95px`. Desktop uses `MudDataGrid`; mobile uses a compact list component, full-screen `MudDialog`, and `MudFab`. See `Components/Hotstrings/` and `Components/Hotkeys/` for examples.
- Reuse shared selection/chip components in `Components/Common/` — `EntityMultiSelect` (multi-select over an `EntityOption` list), `EntityChips` (read-only id→name chips, sorted by name; `Kind` says whether they are profiles or categories, and decides the look and the text of an empty cell; a table cell passes `Max="1"` and gets a "+2" button for the rest, a mobile list passes no `Max`; the "No profile" chip takes focus and shows its reason), `CategoryFilterChips` (category filter chipset; it always takes up the same height, so the list below it does not move when the categories arrive — never put it inside an `@if` on the category count). Don't hand-roll `MudSelect`/`MudChip` blocks for profiles/categories.
- The text of an empty list is `EmptyListMessage` from `Components/Common/`. Give it the reason of the last good load, and `null` before the first load and after a failed one, because a failed load must never look like an empty account. `EmptyListMessage.ReasonFor` picks the reason. Known shortcuts is the exception. It has no filters, so it shows its own text.
- A field with a border on all sides has `Class="bordered-field"`, `Variant.Outlined`, `Margin.Dense` and `ShrinkLabel="true"`. `KeyPicker` and `EntityMultiSelect` set all four with `Bordered="true"`. A field of more lines works too. An error at such a field is copper. Another page gets the class with its own design-system item.
- The full window of an editor is `EditDialogFrame` from `Components/Common/`. In it, `form-groups`, `form-group`, `form-line` and `form-checks` set the spaces between fields. `GoToFirstMessageAsync` brings the owner to the first message after a Save that fails. Example: `Components/Hotkeys/HotkeyEditDialog.razor`.
- A title row with a button stands in `DialogContent`, and the dialog gets the class `title-in-content`. `TitleContent` holds only the text, as the name for a screen reader. MudBlazor draws `TitleContent` outside its focus trap, so Tab never reaches a button there. The hotstring dialogs still have that fault until app item A6.
- A choice of a few values that always has one is `TileRadioGroup` with `MudRadio` in it. `MudToggleGroup` gives each choice the role `checkbox` and a Tab stop of its own.
- `KeyPicker` opens its list on focus. With `OpenOnFocus="false"` it opens on a click, on typing and on an arrow key. `AhkCodePreviewPanel` has `Bordered` for the border of the design.
- Put an error of the API at its field with `FieldErrorMapper`, and show the text that it returns in an `ErrorAlert`. Give the field an `ErrorId` too. Without it MudBlazor marks the field as wrong, but a screen reader does not read the error with it. A text field also gets the error as its `Validation`, unless the page validates its `MudForm` on Save. Without it MudBlazor clears the error when the field first loses the focus. Such a field keeps what its check found, so call `ValidateAsync()` on it after the next Save clears the errors. Example: `Components/KnownShortcuts/KnownShortcutsContent.razor`. Put `ErrorId` right after `ErrorText`, because `FieldErrorGuardTests` fails on a field without one. When more than one row can be in edit, put the id of the row in it. Example: `Components/Categories/CategoriesContent.razor`.
- A button in a table row has `Class="row-button"` and `Ripple="false"`, inside `<div class="row-buttons">` when there are more. It is 36px, and a touch screen makes its area 44px.
- A row in edit has the class `row-in-edit`. A message that needs more room than its cell gets a row of its own through `ChildRowRenderer`. Example: `Components/Hotkeys/HotkeysContent.razor`.
- `roomy-table` on a `MudTable` or a `MudDataGrid` gives rows of 45px with their line. Never add `table-layout: fixed` to a `MudTable` with `col` widths. Its empty row and its loading row span 1000 columns, and a column without a width then disappears.
- A button with only an icon, so a `MudIconButton` or a `MudFab`, has its short name in `data-tooltip`, beside the full name in `aria-label`. `wwwroot/js/iconTooltip.js` shows that name for the mouse and for the keyboard, with one label for the whole app. Such a button gets no `title` and no `MudTooltip` for its name. When the name must also show while the button is off, put `data-tooltip-area` on the element right around it, because a disabled button gets no mouse events. `IconTooltipGuardTests` fails on a button without a name. Only `BlockedIconButton` and the help button in the Kind header on Hotstrings have a `MudTooltip`, because they show another text. Example: `Components/KnownShortcuts/KnownShortcutUseActions.razor`.
- Never put hover text in a `title` attribute on a control that can be disabled. MudBlazor sets `pointer-events: none` on a disabled control, so the browser never fires the hover and the text never appears. For the name of an icon button use `data-tooltip-area`. For another text, wrap the control in a `MudTooltip`. The tooltip root is a plain `<div>` that is never disabled, so it still receives the hover. Keep `aria-label` and any `data-*` hooks on the control itself — a `<div>` has no role, so a screen reader ignores a label on the wrapper.
- When a control is off **for a reason a person needs to read**, use `Components/Common/BlockedIconButton.razor` instead of `Disabled="true"`. It marks the button `aria-disabled="true"` rather than disabling it, so the button keeps focus and pointer events. A keyboard user reads the reason on focus, and a tap shows it in a snackbar. A plain `MudTooltip` cannot do this: a disabled button takes no focus and no tap, and `ShowOnClick="true"` does not help, because a tap fires `pointerenter`, `pointerup`, then `pointerleave`, which opens the tooltip and closes it again inside one tap. A short busy state is not a reason — keep `Disabled="true"` there. Example: `Components/Profiles/ProfilesContent.razor` (blocked download button).
- Testing that pattern: MudBlazor mounts every tooltip popover open or shut, and each one carries its tooltip's class, so assert on `.mud-popover-open` **and** the class, and assert the closed state first. In Playwright, `ToBeDisabledAsync` counts `aria-disabled="true"` as disabled, so it cannot tell the two mechanisms apart — check `el.hasAttribute('disabled')` instead.
- Focus rings have one policy, in `wwwroot/css/design-system.css` under "Focus ring policy". A new focusable control follows that policy, including its exceptions. Do not set `outline` on a control anywhere else.
- When a click turns its own button off, or closes the panel that holds it, the browser drops the keyboard focus. Move the focus in `OnAfterRenderAsync`, and only when `ahkFlowFocus.isFree` says that no other control has it. Example: `Components/KnownShortcuts/KnownShortcutsContent.razor`.
- A field in an inline edit row has no visible `Label`, because the words around it already name it. Give it an `aria-label` through `UserAttributes`, next to its `data-test`. `EntityMultiSelect` and `KeyPicker` build their own `UserAttributes`, so pass the name through their `AriaLabel` parameter instead. Use the words a sighted owner reads for that field: its column header, or the section title above it. When the header does not say what the field holds, use the text of the chip beside the field instead. When the column holds more than one control, use the label the edit dialog gives the same field. Without a name, a screen reader says only that it is on an edit field. When those words change, change the `aria-label` with them. Examples: `trigger-input` in `Components/Hotstrings/HotstringsContent.razor` uses its column header, `run-target-input` in `Components/Hotkeys/HotkeysContent.razor` uses its action chip, and `key-input` in `Components/Hotkeys/HotkeysContent.razor` uses the dialog label `Key`.
- In a bUnit test, fire an event on a snapshot element only inside `InvokeAsync`, together with the lookup that found it. A snapshot element comes from `FindAll(...)`, or from a child lookup such as `QuerySelector`, `Closest`, `Children`, or `ParentElement`. bUnit never refreshes a snapshot. When the component renders again before the event, the snapshot still holds a handler ID that the renderer has removed, and the test throws `UnknownEventHandlerIdException`. Write `await cut.InvokeAsync(() => cut.FindAll("button")[0].Click());`. An element from `Find(...)` does not need this, because bUnit runs its selector again after every render. `SnapshotEventGuardTests` fails on a bare event on a snapshot element. It cannot see a snapshot kept in a variable and fired in a later statement, so do not write that form. Backlog item 187 holds the probe behind this rule.
- In a bUnit test, wait on the smallest component that shows the result. bUnit runs the check of a wait again after each part that renders inside that component. So a wait on the page after a search reads the whole page hundreds of times, and fails on a busy computer. For the counts beside the title, use `WaitForCounts` from `PageCountWait`. A wait that passes on its first read can stay on the page. Backlog item 278 holds the measurements.

## MudBlazor API Verification

Before adding or changing MudBlazor markup, verify component parameters and enum
values against the MudMCP server (tools prefixed `mcp__mudblazor__`, e.g.
`get_component_parameters`, `get_enum_values`). It serves docs for the pinned
MudBlazor version (currently 9.3.0) and prevents hallucinated or deprecated
params. The server is optional and configured locally (per-developer MCP setup).

## Local Setup

`wwwroot/appsettings.Development.json` is gitignored. Two paths:

**MSAL (real Azure AD):** copy the example and fill in your Azure AD values:

```bash
cp wwwroot/appsettings.Development.json.example wwwroot/appsettings.Development.json
```

**No-auth (test provider, always signed in):** run

```powershell
pwsh .\scripts\run-frontend.ps1 -NoAuth
```

This builds with `WasmApplicationEnvironmentName=NoAuth`, so the app loads committed
`wwwroot/appsettings.NoAuth.json` with `Auth:UseTestProvider=true`. Pair it with the API's
`Docker SQL (No Auth)` profile. Git worktrees get no-auth automatically via
`setup-worktree-local-dev.ps1` (no example copy, no script needed).

## Adding a Page

1. Create `Pages/MyPage.razor` with `@page "/my-page"` directive
2. Start the page with `<PageHeader Title="My page" />`. It draws the `h1`. A page with a list puts a `PageCount` in it. The value is the number that the API returns, never the number of the table.
3. A page that holds account data puts its content in a component of its own, inside `SignInGate`. That component loads its own data, in `OnInitializedAsync` or through the `ServerData` of its table. Blazor creates it only for a signed-in user, so do not check the login state again. Do not put `[Authorize]` on such a page: the router then shows "Authorizing..." in place of the title while the login state is unknown. A component with a count reports `null` when it starts, so the header does not keep the count of an earlier sign-in. Example: `Pages/Categories.razor` and `Components/Categories/CategoriesContent.razor`.
4. Add the page to its section in `Layout/NavMenu.razor`
5. Use `MudTable` / `MudForm` as the page structure. Do not use `MudContainer`. It centers the page and adds its own space.
6. Pick the width. The layout already gives each page a limit of 1600px and the space around it, so a page with data needs nothing. For a page to read, put the whole page in one element with the class `reading-width` (760px). For a form, give its card the class `form-width` (560px). Example: `Pages/Health.razor` and `Pages/Settings.razor`.
