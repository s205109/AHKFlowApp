# 246 - Raw body hides a # line after a comment

## Metadata

- **Epic**: Hotkeys
- **Type**: Bug
- **Interfaces**: API
- **Difficulty**: moderate
- **Stage**: 4-execute

## Summary

A Raw hotkey body and a Raw hotstring definition must not hold a `#` directive line. The check misses
a directive that comes after a `*/` on the same line. The text is saved, and the generated script then
holds a real directive.

## User story

As a hotkey or hotstring owner, I want a `#` directive refused when it follows the end of a block
comment, so that one Raw item cannot change the settings of the whole Profile script.

## Acceptance criteria

- [x] The Raw hotkey body `MsgBox 1`, `/*`, `*/ #SingleInstance Force` fails validation on `Body` with
      `Action body must not contain a # directive.`
- [x] The Raw hotstring `::t::`, `{`, `/*`, `*/ #SingleInstance Force`, `}` fails validation with
      `Raw definition must not contain directive lines starting with '#'.`
- [x] The hotkey check and the hotstring check use one shared test for a directive line.
- [x] A line that starts with `*/ #` inside the literal `( )` text of a Raw hotstring still passes.
- [x] This item says what happens to a `#` line that lies fully inside a block comment, and why.
- [x] This item says what happens to a stored row that holds such a body in the generated script, on
      edit, on Restore and on Revert.
- [x] `CHANGELOG.md` names the fix under `Fixed`.

## Out of scope

- A `#` line that lies fully inside a block comment. See "A `#` line inside a comment" below.
- A directive that follows a `{` or a `}` on the same line. See the notes.
- A migration that rewrites or reports stored bodies.
- A rule check on live rows when a script is generated. The Emitters trust validated input, see
  ADR 0021.

## Root cause

Both checks look only at the first character of the line. In `*/ #SingleInstance Force` that character
is `*`, so neither check sees the `#`:

- Hotkeys: `HasDirectiveLine` in `HotkeyRules.cs`.
- Hotstrings: `ScanStructure` in `RawHotstringDefinitionParser.cs`, in two places.

AutoHotkey reads more than the first character. Its documentation says that `*/` can appear
[only at the start or end of a line](https://www.autohotkey.com/docs/v2/Language.htm#comments). It does
not say what happens to text after a `*/` at the start. The source does, at release `v2.0.30`:

1. [`source/script.cpp` lines 2981 to 2989](https://github.com/AutoHotkey/AutoHotkey/blob/43e233e771633908dd2f211678980ccc25489ab8/source/script.cpp#L2981-L2989)
   end the comment, remove the `*/`, and remove the spaces and tabs after it. The rest of the line goes
   on as a normal line.
2. [Lines 2394 to 2403](https://github.com/AutoHotkey/AutoHotkey/blob/43e233e771633908dd2f211678980ccc25489ab8/source/script.cpp#L2394-L2403)
   then see a line that starts with `#`, and read it as a directive.

So the directive is real, and it applies to the whole script.

The fix does not need to know if a comment is open. A `*/` at the start of a line has only one legal
meaning in AutoHotkey v2 code: it ends a comment. Outside a comment it is an error, see
[lines 2962 to 2966](https://github.com/AutoHotkey/AutoHotkey/blob/43e233e771633908dd2f211678980ccc25489ab8/source/script.cpp#L2962-L2966).

## A `#` line inside a comment

A `#` line that lies fully inside a block comment stays refused, although AutoHotkey ignores it.

- It is refused today, so nothing changes for the owner. The message names the problem, and the owner
  can remove the line or put a `;` before it.
- To accept it, the check must know exactly where each comment starts and ends. A mistake there lets a
  real directive through, which is the bug that this item closes.

The same reasoning covers a hotkey body with literal `( )` text. A line in that text that starts with
`#` is refused today. A line in that text that starts with `*/ #` is now refused too.

## Stored rows

A stored row can hold such a body. The API accepted it until this fix, and no migration rewrites a
body. The owner can type it in the web app, so such a row does not need a direct API call.

What happens to such a row after this fix, for a hotkey and for a hotstring:

- **Generated script**: no change. A live row that applies to a Profile keeps its directive until the
  owner edits or deletes it. Script generation does not check stored rows. The app does not mark such a
  row either, because only an item that applies to no profile shows its Broken rules.
- **Edit**: the save is refused with the message above, even when the owner changed only another field.
  The owner removes the directive and saves again.
- **Restore** from the Recycle Bin: the item comes back, but applies to no profile, and the response
  names the broken rule. It reaches no script until the owner repairs it. See ADR 0021.
- **Revert** to a Version with such a body: refused, and the live item stays as it was.

## Notes / dependencies

- Found by the Claude review of item 245, finding 1. This work is stacked on the branch of item 245,
  `fix/wt-beautiful-benz-4a3e90`, because both change `HasDirectiveLine` and the same test.
- Not fixed here: AutoHotkey also reads the text after a `{` or a `}` at the start of a line as a new
  line, see
  [lines 2455 to 2463](https://github.com/AutoHotkey/AutoHotkey/blob/43e233e771633908dd2f211678980ccc25489ab8/source/script.cpp#L2455-L2463).
  So `} #SingleInstance Force` is a gap of the same kind. A throwaway test on 2026-12-24 showed that a
  Raw hotkey and a Raw hotstring with such a line both pass validation, after a `{` and after a `}`.
  It has nothing to do with comments, so it needs an item of its own.
- Spec: none — moderate bug fix, the root cause is above.
- Plan: `docs/superpowers/plans/2026-12-24-raw-directive-after-comment-closer-plan-246.md`
