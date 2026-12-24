# 245 - Raw hotkey body hides a directive after a lone CR

## Metadata

- **Epic**: Hotkeys
- **Type**: Bug
- **Interfaces**: API
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

A Raw hotkey body must not hold a line that starts with `#`. The check misses that line when a lone
carriage return (CR, `\r`) comes before it. The body is saved, and the generated script then holds a
real `#` directive line.

## User story

As a hotkey owner, I want every `#` directive line in a Raw body refused so that one hotkey cannot
change the settings of the whole Profile script.

## Acceptance criteria

- [x] The body `MsgBox 1`, lone CR, `#SingleInstance Force` fails validation on `Body` with
      `Action body must not contain a # directive.`
- [x] The same body with CRLF or LF in place of the lone CR fails with the same message.
- [x] The comment on `HasDirectiveLine` agrees with what `AhkScriptGenerator.Generate` does to a
      lone CR.
- [x] This item says whether a stored row can hold such a body, and what happens to that row in the
      generated script, on edit, on Restore and on Revert.
- [x] `CHANGELOG.md` names the fix under `Fixed`.

## Out of scope

- A migration that rewrites or reports stored bodies.
- A rule check on live rows when a script is generated. The Emitters trust validated input, see
  ADR 0021.
- Raw hotstrings. `RawKind_LoneCrDirectiveLine_Fails` already covers a lone CR there.

## Root cause

Before this fix, `HasDirectiveLine` looked for LF only, with `int nl = rest.IndexOf('\n');`:
`src/Backend/AHKFlowApp.Application/Validation/HotkeyRules.cs:210` <!-- citation-check:ignore line as it was at 3ea3e3cb, before the fix -->
Its comment said that a lone CR does not start a new line in the emitted script. That is wrong. The
generator turns every lone CR into LF
(`src/Backend/AHKFlowApp.Application/Services/AhkScriptGenerator.cs:57`, ".Replace('\r', '\n');").

The generator does this since backlog 183. The gap is older than that. AutoHotkey itself reads a
lone CR in a script file as a line break, see
[`ahk-v2-syntax.md`](../docs/development/ahk-v2-syntax.md#the-bytes-of-a-downloaded-file).

## Stored rows

A stored row can hold such a body. The API accepted it from the first typed Raw hotkey until this
fix, and no migration rewrites a body. The paths that write a body without the API cannot create
one: the legacy conversion escapes a CR as `` `r ``, and the default catalog holds no `#` line. A
browser text box also gives LF, not CR, so such a row most likely came from a direct API call.

What happens to such a row after this fix:

- **Generated script**: no change. A live row that applies to a Profile keeps its directive line
  until the owner edits or deletes it. Script generation does not check stored rows.
  The app does not mark such a row either, because only an item that applies to no profile shows its
  Broken rules.
- **Edit**: the save is refused with `Action body must not contain a # directive.`, even when the
  owner changed only another field. The owner removes the line and saves again.
- **Restore** from the Recycle Bin: the hotkey comes back, but applies to no profile, and the
  response names the broken rule. It reaches no script until the owner repairs it. See ADR 0021.
- **Revert** to a Version with such a body: refused, and the live hotkey stays as it was.

## Notes / dependencies

- Found while closing gaps from a mutation test run on `HotkeyRules.cs`. That work is commit
  `b2fda411` on the branch `fix/wt-admiring-shaw-67b3a5`, which is not merged. It changes the same
  test, so whichever branch merges second has a small conflict there.
- Spec: none — moderate bug fix, the root cause is above.
- Plan: `docs/superpowers/plans/2026-12-24-raw-hotkey-body-lone-cr-directive-plan-245.md`
- Deferred from the Claude review of 2026-12-24, finding 1: a `#` directive that follows a `*/` on the
  same line still passes validation, because the line starts with `*`. Example: `MsgBox 1`, then `/*`,
  then `*/ #SingleInstance Force`. AutoHotkey reads the text after the `*/` as code. A throwaway test
  showed the same gap for a Raw hotstring with a `{ }` body. It is older than this item and has nothing
  to do with line breaks, so it needs an item of its own.
