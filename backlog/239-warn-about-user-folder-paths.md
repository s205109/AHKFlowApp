# 239 - Warn about user folder paths

## Metadata

- **Epic**: Hotkeys
- **Type**: Feature
- **Interfaces**: UI | API
- **Difficulty**: moderate
- **Stage**: 8-review

## Summary

A Run target, a Raw hotstring or hotkey, or a Header/Footer template can hold a path such as
`C:\Users\jane\Documents`. That path works only where the user folder has the same name. The app
gives no warning, and a Run target has no form that works on every computer.

This item adds both. A Run target can use `%USERPROFILE%`, `%APPDATA%` or `%LOCALAPPDATA%`. A Path
warning appears while the owner edits, and one click corrects a Run target.

## User story

As an owner, I want a warning when a script holds a path that only works on this computer, so that
the script also works on my other computer.

## Acceptance criteria

- [x] A Run target of `%USERPROFILE%\Documents` generates
      `Run(EnvGet("USERPROFILE") "\Documents")`.
- [x] `%APPDATA%` and `%LOCALAPPDATA%` work in the same way. Each name works in upper or lower case,
      and anywhere in the target.
- [x] A target of `notepad.exe "%USERPROFILE%\notes.txt"` generates
      ``Run("notepad.exe `"" EnvGet("USERPROFILE") "\notes.txt`"")``.
- [x] A Run target without one of these names generates the same line as before. Examples are
      `%TEMP%\log.txt` and `https://example.com/a%20b%20c`.
- [x] A Run target with a User folder path shows the Path warning, in the edit dialog and in the
      inline row.
- [x] A Raw hotstring, a Raw hotkey and a Header/Footer template with such a path show it too.
- [x] `C:\Users\<name>` counts with `\` or `/`, with any drive letter, and in upper or lower case.
- [x] `C:\Users\Public`, `Default`, `Default User` and `All Users` do not count. A comment line in Raw
      or a template does not count either.
- [x] For a Run target, the warning has the button "Use %USERPROFILE%". One click replaces every user
      folder in the target, and the warning disappears.
- [x] For Raw and for a template, the warning shows the code to write instead, and it has no button.
- [x] The warning never blocks saving.
- [x] Text and Macro hotstrings, and Send text hotkeys, never show it.
- [x] The folder example in the Target field is `%USERPROFILE%\Documents`.
- [x] `docs/development/ahk-v2-syntax.md` describes the new Run line, and says why only three names
      are replaced.

How some of the boxes are read:

- In Raw and in a template, a folder named like a `Format` placeholder, such as `{1}`, shows no
  warning. A Run target does warn. The owner accepted this limit at Review on 2026-12-23.
- A comment line is a line that starts with `;`. A path inside a `/* */` block still shows the warning.
  The owner accepted this with the plan (decision 5).
- The app shows every button text in upper case, so the button reads `USE %USERPROFILE%` on screen.

## Words on screen

For a Run target:

> This target uses the user folder "jane". On another computer that folder can have a different name, and then this hotkey does not work.

For Raw and for a template:

> This code uses the user folder "jane". On another computer that folder can have a different name, and then the code may not work. Use EnvGet("USERPROFILE") for that folder, for example: Run(EnvGet("USERPROFILE") "\Documents")

## Out of scope

- The CLI. Item 031 holds a note about it.
- Documents and Desktop folders that OneDrive has moved. `%USERPROFILE%\Documents` then still points
  to the wrong folder.
- Paths outside a user folder, such as `D:\Tools` or `\\server\share`.
- A marker in the lists, and a check at download.
- A check at import, because import only creates Text hotstrings.
- Changing the path in Raw or in a template. The owner does that by hand.
- Other Windows names, such as `%TEMP%`. The list is fixed because `https://example.com/a%20b%20c`
  contains `%20b%`, which looks like a name.

## Notes / dependencies

- Build the Run line first, because the button depends on it.
- Today the emitter writes the target as fixed text
  (`src/Backend/AHKFlowApp.Application/Services/HotkeyEmitter.cs:33`, "HotkeyActionKind.Run =>"). So a
  saved `%USERPROFILE%\Documents` fails. It works after this change.
- Tested on AutoHotkey 2.0.19: `Run` does not replace `%USERPROFILE%`. For a user folder that does not
  exist, it stops with `Failed attempt to launch program or document`.
- Known limit: a path used as an argument needs quotes when the user folder contains a space or `&`.
- Follow `ShortcutWarning.razor`, which also shows in the dialog and in the inline row.
- `CONTEXT.md` defines User folder path and Path warning.
- Spec: none — the grilling session of 2026-12-23 settled the design
- Plan: `docs/superpowers/plans/2026-12-23-warn-about-user-folder-paths-plan-239.md`
