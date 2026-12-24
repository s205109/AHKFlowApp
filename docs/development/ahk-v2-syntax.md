# AutoHotkey v2 Syntax Reference

The subset of AutoHotkey v2 that AHKFlowApp generates and parses. This is a working reference for
changing the emitters — not a general AHK tutorial. For anything outside this surface, the
authoritative source is [the official v2 docs](https://www.autohotkey.com/docs/v2/)
(the [Hotstrings page](https://www.autohotkey.com/docs/v2/Hotstrings.htm) covers most of what's here).
The site 403s automated fetchers; the same content is fetchable from the
[AutoHotkeyDocs source repo](https://github.com/AutoHotkey/AutoHotkeyDocs/blob/v2/docs/Hotstrings.htm).
To read a page from the shell:
`gh api 'repos/AutoHotkey/AutoHotkeyDocs/contents/docs/Hotstrings.htm?ref=v2' --jq .content | base64 -d`.
The default branch is `v1`, so always pass `ref=v2`.

We generate `.ahk` files; we never run them. Nothing below is validated by executing AutoHotkey, so
the emitters are the only thing standing between a user's input and a broken script on their machine.

**Where this lives in code:**

| Concern | File |
|---|---|
| Script assembly | `src/Backend/AHKFlowApp.Application/Services/AhkScriptGenerator.cs` |
| Hotstring lines, options, escaping | `src/Backend/AHKFlowApp.Application/Services/HotstringEmitter.cs` |
| Runtime helpers, and which ones a script needs | `src/Backend/AHKFlowApp.Application/Services/RuntimeHelpers.cs` |
| Description comments and `#HotIf` wrapping | `src/Backend/AHKFlowApp.Application/Services/DefinitionWrapping.cs` |
| Hotkey lines, per-action emission | `src/Backend/AHKFlowApp.Application/Services/HotkeyEmitter.cs` |
| Hotkey key registry and roles | `src/Backend/AHKFlowApp.Application/Constants/HotkeyKeys.cs` |
| Raw definition parsing | `src/Backend/AHKFlowApp.Application/Services/RawHotstringDefinitionParser.cs` |
| Macro token lexing | `src/Backend/AHKFlowApp.Application/Services/MacroTokenParser.cs` |
| Header/footer tokens | `src/Backend/AHKFlowApp.Application/Services/HeaderTokenRenderer.cs` |
| Default header | `src/Backend/AHKFlowApp.Domain/Constants/DefaultProfileTemplates.cs` |
| Downloaded file bytes | `src/Backend/AHKFlowApp.Application/Services/AhkFileEncoding.cs` |
| Input limits | `src/Backend/AHKFlowApp.Application/Validation/HotstringRules.cs`, `HotkeyRules.cs` |

## Script skeleton

Every generated script opens with the profile's header template. The default
(`DefaultProfileTemplates.Header`) is:

```ahk
; {ProfileName} — AHKFlowApp v{AppVersion}
; {HotstringCount} hotstrings, {HotkeyCount} hotkeys
; Generated {GeneratedAt:yyyy-MM-dd HH:mm}Z

#Requires AutoHotkey v2.0
#SingleInstance Force
#Warn All, Off
SendMode "Input"
SetWorkingDir A_ScriptDir
SetTitleMatchMode 2
```

This text lives in three places. Change it in the first two together, and never in the third:

- `src/Backend/AHKFlowApp.Domain/Constants/DefaultProfileTemplates.cs` is the source. The server
  stores it when a profile is created with a null header.
- `src/Frontend/AHKFlowApp.UI.Blazor/Constants/DefaultProfileTemplates.cs` is a copy. The web UI
  fills the new-profile form from it, because the Blazor project references no backend project.
  `DefaultProfileTemplatesParityTests` fails the build when the two copies differ.
- The migration `BackfillEmptyProfileHeaders` holds a frozen copy in T-SQL. It repairs profiles
  created before backlog 165, and a migration must keep writing the same text forever. If you
  change the default, its test `BackfillEmptyProfileHeadersTests` fails, because it compares
  against the live constant. Change that test to expect the old text. Do not change the migration.

Each directive earns its place. Two of them change behaviour, two restate a v2 default, and the
rest are there to make a generated script predictable to read:

- `#Requires AutoHotkey v2.0` — **changes behaviour.** A v1.1.33 or later interpreter reads it and
  refuses the script. The AutoHotkey launcher reads it too, and picks an interpreter from it. Leave
  it out and the launcher guesses the version from the script's syntax, then asks the user when the
  guess fails.
- `#SingleInstance Force` — **changes behaviour.** Re-running replaces the running instance instead
  of prompting. This is not the v2 default: the v1-to-v2 changes list says "#SingleInstance prompt
  behaviour is default for all scripts; #SingleInstance on its own activates Force mode." So
  removing this line makes a re-run ask the user instead.
- `#Warn All, Off` — generated code shouldn't lecture the user about warnings they can't fix.
- `SendMode "Input"` — restates the v2 default. The same changes list says "SendMode defaults to
  Input instead of Event". Kept because SendInput is the fastest and most reliable send mode, and
  a reader should not have to know the default to see which mode a script uses.
- `SetWorkingDir A_ScriptDir` — makes any relative path in a `Run` hotkey resolve predictably.
- `SetTitleMatchMode 2` — restates the v2 default: "Title matching mode defaults to 2 instead of
  1". **Keep the line anyway, and never change its value.** `WindowMatchType.TitleContains` emits a
  bare title substring into `WinActive()`, which only means "contains" under mode 2. So setting it
  to 1 or 3 silently changes what every title-matched hotstring matches, while deleting it leaves
  matching exactly as it is. The line is a guard against a later edit, not a requirement.

Header tokens are substituted by `HeaderTokenRenderer`: `{ProfileName}`, `{AppVersion}`,
`{HotstringCount}`, `{HotkeyCount}`, and `{GeneratedAt}` (accepts a .NET format string after a colon;
defaults to round-trip `o`). Unknown tokens are left verbatim rather than blanked, so a user's
`{Foo}` survives instead of silently vanishing. Literal braces are doubled: `{{` and `}}`.
All formatting uses `InvariantCulture` — generated scripts must not vary by server locale.

Body layout, in order: paste helper (only when some hotstring needs it), `; --- Hotstrings ---`,
hotstring window-context groups, global hotstrings, `; --- Hotkeys ---`, hotkey window-context
groups, global hotkeys, footer. Lines are joined with `\n`. The finished file uses LF only; see
[The bytes of a downloaded file](#the-bytes-of-a-downloaded-file).

### The bytes of a downloaded file

A downloaded script uses one line ending, LF, and starts with a UTF-8 byte-order mark (BOM). The
single download and every zip entry get the same bytes. The web UI and the CLI save those bytes
unchanged.

**Line endings.** Some stored text holds CRLF. The default header and the paste helper are C# raw
strings, and a raw string takes its line breaks from the source file. `.gitattributes` checks
`.cs` files out with CRLF. A header, a footer, or a Raw hotkey body saved through the API can hold
CRLF or a lone CR too. So `AhkScriptGenerator.Generate` turns every CRLF and every lone CR in the
finished script into LF. A Raw hotstring definition gets the same rule when it is saved.

This cannot change what a script does. AutoHotkey reads a script file with two flags,
`EOL_CRLF` and `EOL_ORPHAN_CR`, so it turns CRLF and a lone CR into LF itself. See
[`source/script.h` line 542](https://github.com/AutoHotkey/AutoHotkey/blob/43e233e771633908dd2f211678980ccc25489ab8/source/script.h#L542)
and
[`source/TextIO.h` lines 40 and 41](https://github.com/AutoHotkey/AutoHotkey/blob/43e233e771633908dd2f211678980ccc25489ab8/source/TextIO.h#L40-L41),
at release `v2.0.30`.

Do not use `string.ReplaceLineEndings` here. It also rewrites NEL (U+0085), LS (U+2028), PS
(U+2029), and form feed. A Text hotstring can hold those characters as literal text, and the
emitter writes them as they are.

The file uses LF and not CRLF because the generator already joins its lines with LF, and stored Raw
text is already LF. Only the CRLF text was out of step. The one cost: Notepad from before its 2018
update shows an LF-only file as a single line.

**Byte-order mark.** `AhkFileEncoding.GetBytes` writes the three bytes `EF BB BF`, then the script
as UTF-8. AutoHotkey v2 does not need the mark: it reads a script as UTF-8 when no mark is present
([Script File Codepage](https://www.autohotkey.com/docs/v2/Scripts.htm#cp)). The mark is for the
owner's editor. The [AutoHotkey FAQ](https://www.autohotkey.com/docs/v2/FAQ.htm#nonascii) says
"Save the script as UTF-8, preferably with BOM", because without it an editor has to guess the
encoding. Every file gets the mark, not only files with non-ASCII text.

`Encoding.GetBytes` never writes the mark, so the method adds it. The preview string holds no mark,
because the mark is added only to the bytes. Code that reads a downloaded file back drops the mark:
the import dialog's `StreamReader`, `HttpContent.ReadAsStringAsync`, and `File.ReadAllText` all
detect it. `Encoding.UTF8.GetString` does not, and returns it as the character U+FEFF.

## Header presets

`HeaderPresetCatalog` ships blocks an owner can append to a profile header from the Profiles page.
The text is copied in once; the app never rewrites a header afterwards. The blocks use four
constructs the emitters do not:

| Construct | Used by | Official page |
|---|---|---|
| `SetCapsLockState "AlwaysOff"` and its Num/Scroll siblings | lock keys, Caps Lock layer | `docs/lib/SetNumScrollCapsLockState.htm` |
| `*Key::` / `*Key up::` with `Send "{Blind}{LCtrl DownR}"` | both keyboard layers | `docs/misc/Remap.htm` — AutoHotkey's own translation of a remap |
| `SetTimer` plus `Suspend` | pause while an application is in front | `docs/lib/SetTimer.htm`, `docs/lib/Suspend.htm` |
| `#Hotstring EndChars ...` | ending characters | `docs/Hotstrings.htm`, "Ending Characters" |

Two rules bind every body, and `HeaderPresetCatalogTests` enforces both:

- **No doubled braces.** `HeaderTokenRenderer` turns `{{` into `{`, which would silently change
  the script.
- **No directive the default header already sets.** Setting one twice warns or misbehaves.

**A preset must not use `#HotIf`.** `AhkScriptGenerator` closes every window-context group with a
bare `#HotIf`, so a context opened in the header does not survive. Use `Suspend` on a timer
instead.

## Hotstring definitions

The shape is:

```
:options:trigger::replacement
```

The first `::` after the options block delimits the trigger. Everything after it is the replacement,
which may be inline or a brace body.

An `; ` comment line is emitted above each entry from its Description
(`DefinitionWrapping.WithDescription`); a blank Description emits nothing.

### Option flags we emit

`HotstringEmitter` emits flags in a fixed order — **`X * ? C O T`**. The order is deterministic so
that regenerating an unchanged profile produces byte-identical hotstring lines; diffs then mean
something. (The complete file is *not* byte-identical under the default header — `{GeneratedAt}`
changes every run.) Preserve the order if you add a flag.

| Flag | Meaning | We emit it when |
|---|---|---|
| `X` | Execute: the body is an expression to run, not replacement text | Kind is DateTime, or delivery resolves to ClipboardPaste |
| `*` | No ending character required — fires the moment the trigger completes | `!IsEndingCharacterRequired` |
| `?` | Fires even inside another word | `IsTriggerInsideWord` |
| `C` | Case-sensitive trigger match | `IsCaseSensitive` |
| `O` | Omit the ending character from the output | `OmitEndingCharacter && IsEndingCharacterRequired` |
| `T` | Text mode: send the replacement literally, no `{Enter}`/`^c` translation | Kind is Text |

Two of those conditions look redundant and are not:

- **`O` is gated on `IsEndingCharacterRequired`.** `O` omits the ending character, but `*` means
  there's no ending character to omit — the combination is meaningless, so the gate keeps it out of
  the file.
- **`T` is Text-only.** `T` declares "this is literal replacement text," which is a lie for the
  brace-body kinds (DateTime, Macro, Raw) — they have no auto-replace text at all. `T` and `X` are
  contradictory by construction; never emit both.

`T` on all Text hotstrings is a deliberate literal-characters guarantee: a replacement containing
`{` or `^` is sent as those characters, not reinterpreted as keystrokes. It is *not* full WYSIWYG:
case-insensitive hotstrings still case-conform by default (type the trigger in ALL CAPS and AHK
uppercases the replacement) — suppressing that would take `C1`, which we don't emit.

### Option flags we accept (Raw only)

Raw definitions are authored by the user, so the parser accepts AHK's full documented set rather
than just what we emit (`RawHotstringDefinitionParser.KnownOptions`, case-insensitive):

```
*  *0  ?  ?0  B  B0  C  C0  C1  O  O0  R  R0  S  S0  SI  SP  SE  T  T0  X  Z  Z0
```

plus `Kn` (key delay, `K-1` allowed) and `Pn` (priority) by pattern. Anything else is rejected by
name. Briefly, for the ones we never emit: `B0` disables auto-backspacing of the abbreviation, `C1`
stops case-conforming, `R` sends raw (mutually exclusive with `T`), `Z` resets the recognizer after
each trigger, `SI`/`SP`/`SE` pick the send mode, `S`/`S0` toggles suspend-exemption, `Pn` sets
priority, `Kn` sets the key delay, and a trailing `0` turns most flags back off.

### Bodies by kind

**Text** — the escaped replacement inline, or, when delivery resolves to clipboard, a call to the
paste helper.

```ahk
:T:btw::by the way
```

**DateTime** — `X` plus a `SendText(FormatTime(...))` expression. With an offset configured it wraps
`DateAdd`:

```ahk
:X:ddate::SendText(FormatTime(A_Now, "yyyy-MM-dd"))
:X*:nextweek::SendText(FormatTime(DateAdd(A_Now, 7, "Days"), "dddd d MMMM yyyy"))
```

`DateTimeFormat` is embedded **without escaping** — it's already passed a whitelist regex
(`^(?=.*[yMdHhmst])[yMdHhmst0-9 \-./:,()]+$`) at validation, which is what makes that safe. That
whitelist is the only thing preventing format-string injection into the generated expression; don't
loosen it without re-examining the emitter.

**Macro** — a tab-indented brace body. The user's vocabulary is deliberately tiny: `{{cursor}}`,
`{{key:Enter}}`, `{{key:Tab}}`, and `{{{{...}}}}` for a literal brace run. Consecutive identical keys
collapse into one `Send "{Name N}"`, and a `{{cursor}}` becomes a trailing `Send "{Left N}"` counting
the characters after it.

```ahk
:*:htag::
{
	SendText "<b></b>"
	Send "{Enter 2}"
	Send "{Left 4}"
}
```

(The emission of `<b>{{cursor}}</b>{{key:Enter}}{{key:Enter}}`, pinned in `AhkScriptGeneratorTests`.
`{Left 4}` counts the four text characters after the cursor token — `</b>`. That golden feeds the
emitter directly; API input with keys after `{{cursor}}` is rejected by validation.)

Validation guarantees at most one `{{cursor}}` and no keys after it — that's what lets the emitter
compute a single `{Left N}` at the end instead of tracking caret movement through the token stream.

**Raw** — emitted **verbatim from storage**. `Replacement` already holds the entire
`:opts:trigger::` line plus any body, so the emitter returns it untouched; re-applying the template
would double the definition. But what's stored is not the user's paste: create/update run it through
`RawHotstringDefinitionParser.Prepare` and persist the `NormalizedDefinition`
(`CreateHotstringCommand.cs`), which lifts leading `;` comments into Description, converts
CRLF/lone-CR to LF, trims blank lines and per-line trailing whitespace (except inside continuation
sections, where trailing whitespace is significant under `RTrim0`), and expands an OTB brace
(`:X:t::{`) onto its own line. Three body shapes are accepted: inline replacement, a `{ … }` brace
body, and a `( … )` continuation section kept as verbatim literal text.

**Clipboard delivery** — for long Text replacements, typing is slow and error-prone, so we paste
instead. Delivery resolves to clipboard when Kind is Text and either the user chose `ClipboardPaste`
or delivery is `Auto` and the replacement is ≥ 200 characters
(`HotstringDeliveryDefaults.AutoClipboardThresholdChars`). The helper is emitted once per script,
only if something needs it. `RuntimeHelpers.NeededBy` decides this, for the script and for both
previews:

```ahk
AhkFlow_PasteReplacement(text, endChar := "") {
    saved := ClipboardAll()
    A_Clipboard := text
    if !ClipWait(1) {
        A_Clipboard := saved
        return
    }
    Send "^v"
    Sleep 150
    A_Clipboard := saved
    saved := ""
    if (endChar != "")
        SendText endChar
}
```

It saves and restores the user's clipboard around the paste. `A_EndChar` (the character that
triggered the hotstring) is passed through only when an ending character is required and not omitted
— clipboard bodies use `X`, so the ending character isn't handled for us and has to be re-sent by hand.

## Escaping

AHK v2's escape character is the **backtick**, not backslash. Two escape routines exist and the
difference matters:

| | `Escape()` | `EscapeStringLiteral()` |
|---|---|---|
| Used for | triggers, inline replacements | contents of `SendText "..."` / `Send "..."` / `Run("...")` — hotstrings **and** hotkeys, via the shared `AhkEscaping` helper |
| `` ` `` → | ` `` ` | ` `` ` |
| newline → | `` `n `` | `` `n `` |
| CR / tab → | `` `r `` / `` `t `` | `` `r `` / `` `t `` |
| `"` → | *not escaped* | ``  `" `` |
| `;` → | `` `; `` | *not escaped* |

The asymmetry is not an oversight:

- `;` is escaped **only** outside quotes. AHK starts a comment at a `;` preceded by whitespace, which
  would truncate a hotstring line — but inside a quoted string literal that rule doesn't apply.
- `"` is escaped **only** inside quotes, where it would otherwise close the literal early. An inline
  replacement isn't quoted, so a `"` there is just a character.

**In both routines the backtick must be replaced first.** Escaping it after the others would
re-escape the backticks they just introduced, turning `` `n `` into `` ``n ``.

Newlines are escaped rather than emitted so that every hotstring stays on one physical line — which
is what makes the file greppable and the `\n` join safe.

A Windows `\r\n` in a replacement escapes to `` `r``n ``, which **Text mode collapses to a single
`Enter`** — AHK translates `` `n ``, `` `r ``, and `` `r``n `` all to one `Enter` under Text mode (and
`SendText`), whereas default/Raw mode turns `` `r``n `` into *two*. Every current path is Text mode
(`:T:` hotstrings, `SendText(...)` for DateTime/clipboard), so one CRLF yields one newline as intended.
This only bites if a future emitter sends the same escaped string outside Text mode.

## Window context

Hotstrings and hotkeys with a window context are grouped and wrapped in `#HotIf`. Each section groups
its own entries: the hotstring section first, then the hotkey section. Within a section, context
groups come first (ordered by match type, then value) and the global group is emitted last,
unwrapped. Grouping is why the `GroupBy` in `AhkScriptGenerator` must stay stable — the ordinal sort
(trigger for hotstrings, description for hotkeys) has to survive it.

```ahk
#HotIf WinActive("ahk_exe notepad.exe")
:T:btw::by the way
#HotIf
```

```ahk
#HotIf WinActive("ahk_exe notepad.exe")
; Open Notepad
#n::Run("notepad")
#HotIf
```

| `WindowMatchType` | Emits |
|---|---|
| `Executable` | `WinActive("ahk_exe <value>")` |
| `WindowClass` | `WinActive("ahk_class <value>")` |
| `TitleContains` | `WinActive("<value>")` — substring, per `SetTitleMatchMode 2` |

A bare `#HotIf` (no expression) clears context and restores global scope. Every opened group **must**
be closed with one, or the context leaks into every hotstring and hotkey that follows it in the file.
`DefinitionWrapping` owns the open and close lines. The generator and both preview handlers call
it, so they cannot drift.

`ContextValue` is embedded raw into the `WinActive()` expression. That's only safe because
`WindowContextRules.AddWindowContextRules` rejects double-quotes, backticks, and control characters
up front — the validator is the escaping here.

## Hotkeys

```
[$][modifiers]Key::<action>
```

`HotkeyEmitter` builds the whole line. On the create and update path the left-hand side is assembled
from validated parts only — never free text — which is what keeps a hotkey from breaking the script
it lands in (ADR-0004). Snapshots bypass that path; see the limits below.

| Modifier | Symbol |
|---|---|
| Ctrl | `^` |
| Alt | `!` |
| Shift | `+` |
| Win | `#` |

Modifiers are emitted in the fixed order `^ ! + #` regardless of the order they were set in, for the
same reason the hotstring option flags are ordered: regenerating an unchanged profile must produce
byte-identical lines.

A leading `$` is emitted for `SendKeys` and for **no other action**. `$` forces the keyboard hook,
which as a side effect prevents `Send` from triggering the script's own hotkeys — without it a
`SendKeys` binding can retrigger itself. It is emitted unconditionally rather than only on a detected
self-collision: `$` has no other effect, and a same-key-and-modifiers check would still miss
A-triggers-B-triggers-A chains. It is not a user-facing option.

### Prefixes AHKFlow does not emit, but must recognize

A Profile's header or footer template can carry hand-written hotkeys, and the shipped
`capslock-modifier-layer` header preset carries three of these. The generator never writes them,
but `TemplateKeyUses` reads them, so they are documented here.

| Prefix | Meaning |
|---|---|
| `*` | Wildcard. The hotkey fires even when extra modifiers are held. `*a::` and `a::` are entirely separate hotkeys, and the wildcard one eclipses the plain one |
| `~` | The key keeps its own behaviour as well as firing the hotkey |
| `Key up::` | Fires when the key is released rather than pressed |
| `<` and `>` | Pick a side for the modifier that follows. `<^a::` is left Ctrl only |

Modifiers decide who matches whom. A plain hotkey fires only for the modifiers it declares, so
`a::` does not fire while Ctrl is held. A wildcard hotkey fires while extra modifiers are held, so
`*a::` covers `a`, `Ctrl+a`, and every other combination on that key. `TemplateKeyUses` reads the
prefix and the modifiers together for that reason, and a Hotkey row warns only when AutoHotkey
would really put the two hotkeys on the same keys.

A remap is not one hotkey. AutoHotkey translates `a::b` into the pair `*a::` and `*a up::`, each
sending `{Blind}{b DownR}` and `{Blind}{b Up}`. So a `Remap` row and a hand-written `*a::` in a
template land on the same two hotkey names.

Prefixes and modifiers may be written in any order. `^~c::` and `~^c::` are the same hotkey, so
`TemplateKeyUses` reads both kinds of symbol in one pass.

Two limits of that reader are worth stating. The warning it feeds is advisory, so both are accepted:

- **A window context is not read.** A template hotkey under `#HotIf` fires only in that context, but
  it is reported like any other. A row can be warned about a hotkey it never collides with.
- **A line the reader cannot model is skipped.** Anything after the key other than `up` drops the
  line, and so drops a possible warning.

Sources: [Hotkeys](https://www.autohotkey.com/docs/v2/Hotkeys.htm#wildcard),
[#HotIf variants](https://www.autohotkey.com/docs/v2/lib/_HotIf.htm#variant),
[Remapping keys](https://www.autohotkey.com/docs/v2/misc/Remap.htm).

`Key` is validated against the canonical registry in `HotkeyKeys` (or a `vkNN` / `scNNN` code) at the
create and update boundaries, so an accepted key is a real AHK key name. Two limits are worth stating
plainly:

- **Snapshots bypass validation.** History restore and revert rehydrate a stored snapshot
  without running validators — `LegacyHotkeySnapshotConverter.ToDefinition` passes a W1
  snapshot's typed fields straight through — as does the development lazy seed. Emission-time
  escaping is not a backstop for that: it applies only to the three quoted-literal kinds
  (see below), so a restored `Raw` row reaches `HotkeyEmitter` and is written verbatim with
  neither escaping nor the shape check the create/update path applies. A `Key` or a `Body`
  written before validation landed can return unvalidated until the row is next edited.
  This mirrors the hotstring trust model.
- **VK/SC codes are accepted only in a narrow form.** `vkNN` and `scNNN` are each accepted;
  combined `vkNNscNNN` is not, because AHK raises an error for it in a hotkey definition
  (that form is supported only by `Send`, `GetKeyName`, `GetKeyVK`, `GetKeySC` and
  `A_MenuMaskKey`). `HotkeyKeys` also rejects an all-zero code (`vk0`, `vk00`, `sc000`) —
  it names no key — caps the digits at 2 hex for `vk` and 3 for `sc`, and rejects
  surrounding whitespace rather than trimming it. Accepted codes are canonicalized by
  lower-casing and zero-padding (`vk1` → `vk01`, `sc1` → `sc001`), so one physical key
  cannot survive as two rows.

### Keys to avoid in examples

`CapsLock`, `ScrollLock`, `RAlt`, and `Pause` are all valid registry keys, but don't reach for them
when writing samples, seeded catalog rows, or doc examples — they are absent or already remapped on a
laptop keyboard, so the example can't be tried as written. Prefer a modifier plus a key that is
physically present. (`Pause` is separately excluded as a remap destination; see `HotkeyKeys`.)

### Right-hand side per action

Each `HotkeyActionKind` owns its own stored field(s) and exactly one emitted form:

| Action | Stored | Emits |
|---|---|---|
| `SendText` | `Text` | `SendText("<escaped>")` |
| `SendKeys` | `SendKeysContent` | `Send("<escaped>")` — plus the `$` prefix |
| `Run` | `RunTarget`, `RunTargetKind` | `Run("<escaped>")`, but the three user folder names become `EnvGet(...)` (see below) — `RunTargetKind` is a display label and changes nothing |
| `Window` | `WindowOp` | five one-line ops — `WinMinimize("A")`, `WinMaximize("A")`, `WinRestore("A")`, `WinClose("A")`, `WinSetAlwaysOnTop(-1, "A")` — plus two block-bodied snap ops (see below) |
| `Remap` | `RemapDest` | the destination key name, bare |
| `Disable` | — | `return` |
| `Raw` | `Body` | `Body`, verbatim |

```ahk
#n::Run("notepad")
^!s::SendText("Jane Smith`nAcme")
$#p::Send("{Media_Play_Pause}")
^Space::WinSetAlwaysOnTop(-1, "A")
CapsLock::Ctrl
F1::return
```

`Window`'s two snap ops (`SnapLeft`, `SnapRight`) are the only non-one-line emit: each is a
brace block that restores the window, reads the **primary** monitor's work area
(`MonitorGetWorkArea(MonitorGetPrimary(), &l, &t, &r, &b)`), then `WinMove`s to the left or right
half. SnapRight's width is measured back from `r` rather than repeating the left half's
`(r - l) // 2`, so an odd work-area width still reaches `r` instead of leaving an uncovered column
at the far-right edge. Both bodies in full — these are the emitted strings verbatim:

```ahk
^!Left::{
    WinRestore("A")
    MonitorGetWorkArea(MonitorGetPrimary(), &l, &t, &r, &b)
    WinMove(l, t, (r - l) // 2, b - t, "A")
}

^!Right::{
    WinRestore("A")
    MonitorGetWorkArea(MonitorGetPrimary(), &l, &t, &r, &b)
    WinMove(l + (r - l) // 2, t, r - (l + (r - l) // 2), b - t, "A")
}
```

Only the three kinds that embed user text in a quoted literal — `SendText`, `SendKeys`, `Run` — pass
through `AhkEscaping.EscapeStringLiteral`. `Remap` emits a bare key name with no literal to escape,
`Disable` emits a fixed word, `Window` emits from an enum, and `Raw` is verbatim by definition.
`Run` escapes each quoted part separately, because an `EnvGet` call can stand between two parts.

**Token validation and literal escaping are separate layers.** `"` and `` ` `` are legal
one-character `SendKeys` tokens — `Send` types them — so a token that passed validation still has to
be escaped or it terminates the string literal. A lone backtick emits:

```ahk
$a::Send("``")
```

`RunTarget` is a **command line**, not a path: AHK's `Run` takes arguments and existing rows rely on
it (`rundll32.exe user32.dll,LockWorkStation`), so there is no path-shaped validation.

An action kind the emitter doesn't know throws rather than emitting a broken line, as do `Window`
without a `WindowOp` and `Remap` without a `RemapDest`. The rest degrade instead of throwing: the
three quoted-literal kinds emit an empty literal (`a::Run("")`) when their column is null, and `Raw`
with a null `Body` emits a bare `a::`. Deliberate, and unreachable through the API.

#### User folders in a Run target

A `Run` target can hold `%USERPROFILE%`, `%APPDATA%` or `%LOCALAPPDATA%`, in upper or lower case.
Each name becomes an `EnvGet` call, and a space joins the parts. So the script finds the folder on
the computer that runs it. A target of `%USERPROFILE%\Documents` emits:

```ahk
F1::Run(EnvGet("USERPROFILE") "\Documents")
```

A target of `notepad.exe "%USERPROFILE%\notes.txt"` emits:

```ahk
F2::Run("notepad.exe `"" EnvGet("USERPROFILE") "\notes.txt`"")
```

Only these three names are replaced, for two reasons:

- `Run` does not replace `%NAME%` itself. So the emitter has to do it.
- A general rule would break web addresses. `https://example.com/a%20b%20c` holds `%20b%`, which
  looks like a name.

A target without one of the three names emits the same line as before.

#### `Raw` is unchecked

`Body` is emitted exactly as stored: no wrapper, no braces added, no escaping. A block body carries
its own braces, and because the emitter concatenates it straight after `::` the result is the
one-true-brace form:

```ahk
^+v::{
	SendText A_Clipboard
}
```

Validation checks shape only — non-empty, balanced `{`/`}`, no line starting with a `#` directive
(also not one that follows a `*/` at the start of the line), no stray control characters, and no line
that opens a new top-level hotkey or hotstring definition
(`RawHotkeyBodyScanner`, backlog 037). It does not check that the body is valid AutoHotkey otherwise,
and the brace count `HotkeyRules.BracesBalanced` uses is as naive as the hotstring one (see *Known
limitations*). `RawHotkeyBodyScanner` cannot reuse that naive count: a naive count reads a brace
inside a line comment or a string as real, which would either hide an injected definition
(`; {` on one line, the injection on the next) or reject a genuinely balanced body. It keeps its own
depth from code only — braces inside a string, a line comment, or a block comment (`/* ... */`) do
not count. AHK parses the whole file at load, so a mistake here aborts the **entire** generated
profile, not just this binding. Verbatim emission is also what keeps legacy `Send` rows migrated onto
`Raw` byte-identical to what the app emitted before the typed actions landed.

#### Why `SendText` and `SendKeys` are separate

`Send` reads its argument as a key sequence, so AHK re-reads `^ ! + #` as modifiers and `{...}` as
key names. Escaping does not — and must not — prevent this: `AhkEscaping` covers the string-literal
layer only, and by the time `Send` parses the string those characters are ordinary text that `Send`
is entitled to interpret. Prose therefore does not survive `Send`:

```ahk
^a::Send("50% off! a+b {note}")
```

types `50% off` in Notepad++ and `50% ` in Notepad — `!` becomes Alt, so the remainder turns into
Alt+key accelerators that each application resolves differently, `+b` sends Shift+b, and `{note}` is
parsed as a key name. (Backticks and `%` are unaffected: `` he said "hi" 100`% `` round-trips
exactly, because neither is special to `Send`.)

That is why prose belongs to `SendText`, which types its argument literally, while `SendKeys` accepts
only a validated token — optional `^ ! + #` modifiers, each at most once, then exactly one key: a
single printable character bare (`c`), or a registry key braced (`{Volume_Up}`). A named key
unbraced, two keys, or a nested brace are all rejected.

## Input limits

From `HotstringRules`:

| Field | Limit |
|---|---|
| Trigger (structured kinds) | 50 |
| Trigger (Raw) | 40 — AHK's own documented abbreviation cap |
| Replacement (Text, explicit `Type`) | 4,000 |
| Replacement (Text, `Auto` / `ClipboardPaste`) | 100,000 |
| Replacement (Macro) | 4,000 |
| Raw definition | 4,200 — 4,000 body plus option/trigger/brace overhead |
| Description | 200 |
| DateTimeFormat | 50 |
| Date offset amount | ±3,650 |
| ContextValue | 200 |

From `HotkeyRules`:

| Field | Limit |
|---|---|
| Description | 200 |
| Key | 20 |
| `Text`, `RunTarget`, `Body` | 4,000 (`HotkeyRules.PayloadMaxLength`) |

The 4,000 is a validation policy, not a column ceiling: it is the cap the retired `ValidParameters`
rule enforced, carried onto the typed columns so the limit survived the move. Only `RunTarget` is
actually `nvarchar(4000)` — `Text` and `Body` are `nvarchar(max)`.

## Known limitations

Raw brace-balance checking counts `{` and `}` naively, with no awareness of string literals or
comments (decision D12). The heuristic errs in both directions: `SendText "{"` counts the brace
inside the quotes and can be rejected despite being valid AHK, and a comment line ending in `}`
counts toward the balance and can mask a genuinely missing closing brace — an invalid definition
accepted. This is deliberate: a string/comment-aware scanner would drift toward being a script IDE
(D8). If a user hits the false rejection, the workaround is to restructure the definition, not to
loosen the check.
