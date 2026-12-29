# 261 - Path warning breaks an unquoted path with a space

## Metadata

- **Epic**: Hotkeys
- **Type**: Fix
- **Interfaces**: UI
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

The button "Use %USERPROFILE%" can write a wrong Run target. This happens when the user folder has a space in its name,
and the path is an argument without quotes. The warning then goes away, so the owner does not see that the target is wrong.

## User story

As an owner whose Windows user folder has a space in its name, I want the path warning to never give me a wrong target, so
that my hotkey still opens the right folder.

## Evidence

At `142461ae`, for the Run target `explorer.exe C:\Users\Jane Doe\x`:

- The warning names the user folder "Jane".
- The button writes `explorer.exe %USERPROFILE% Doe\x`.
- The warning goes away.

**Cause.** `UseUserProfile` in `src/Frontend/AHKFlowApp.UI.Blazor/Helpers/UserFolderPath.cs` ends the name of a folder in
an unquoted argument at the first space. The text alone does not show where the path ends. In
`robocopy C:\Users\jane backup\daily` the name is "jane", and the space starts the next argument.

Item 239 names this as a known limit: "a path used as an argument needs quotes when the user folder contains a space or
`&`." The owner does not see that limit on screen.

## Acceptance criteria

- [x] For the Run target `explorer.exe C:\Users\Jane Doe\x`, a click on the button does not leave
      `explorer.exe %USERPROFILE% Doe\x` without a message that says what to check.
- [x] `robocopy C:\Users\jane D:\backup` still becomes `robocopy %USERPROFILE% D:\backup`.
- [x] `notepad.exe "C:\Users\Jane Doe\a.txt"` still becomes `notepad.exe "%USERPROFILE%\a.txt"`.
- [x] The warning still never blocks saving.

How the first box is read: that target has no button any more. The warning asks the owner to put quotes around the path.
With the quotes, the button appears and gives `explorer.exe "%USERPROFILE%\x"`.

## Known limits

These targets keep the button, and it still gives a wrong target. The owner accepted this with the plan on 2026-12-29.

- The next word starts with `-` and another character, because that is almost always an option:
  `explorer.exe C:\Users\Jane -Work\x`.
- The folder name contains `&`, because `&` starts a new command: `explorer.exe C:\Users\Tom & Jerry\x` and
  `explorer.exe C:\Users\Tom&Jerry\x`. Item 239 already names this limit.

The two reviews of pull request 547 found three more. They are rare, so they stay as they are. The first two were there
before this item.

- The path is in single quotes and the folder name has an apostrophe. PowerShell writes that apostrophe as `''`, and the
  name ends there. So `powershell -Command "ls 'C:\Users\Sean O''Brien\x'"` becomes
  `powershell -Command "ls '%USERPROFILE%''Brien\x'"`.
- A closing bracket directly after the folder name counts as part of the name. So
  `powershell -Command "(ls C:\Users\jane).Count"` becomes `powershell -Command "(ls %USERPROFILE%"`.
- The message shows double quotes. Inside `powershell -Command "..."` they do not work, and single quotes do:
  `powershell -Command "ls 'C:\Users\Jane Doe\x'"`. Double quotes do work inside `cmd /c "..."`.

`robocopy C:\Users\jane backup\daily` lost its button, although the button was right there. The text has the same shape
as the target in the first box, so the app cannot tell the two apart.

## Out of scope

- Raw code and Header/Footer templates. Their warning has no button.
- Quotes around a corrected path. `robocopy %USERPROFILE% D:\backup` breaks on a computer where the user folder has a
  space, because `HotkeyEmitter.cs` adds no quotes. The second acceptance criterion asks for exactly this output.

## Notes / dependencies

- The item must choose between a message and a better guess, because the text does not show where the path ends.
- Builds on: 239
- Design: the path warning of design-system item 009. The design system copies the rule of `UserFolderPath.cs` in
  `components/surfaces/userFolderPath.js`, with the same result. It follows after the app changes.
- Found on 2026-12-28, in the review of design-system item 009.
- Spec: none — a defect
- Plan: `docs/superpowers/plans/2026-12-29-path-warning-unquoted-path-with-a-space-plan-261.md`
