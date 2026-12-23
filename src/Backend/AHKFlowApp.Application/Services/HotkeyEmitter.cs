using System.Text.RegularExpressions;
using AHKFlowApp.Domain.Entities;
using AHKFlowApp.Domain.Enums;

namespace AHKFlowApp.Application.Services;

/// <summary>
/// Single emission point for hotkey lines, mirroring <see cref="HotstringEmitter"/>. The left-hand
/// side is the auto <c>$</c> (SendKeys on a keyboard key) + modifiers in the fixed order <c>^ ! + #</c>
/// + the key; the right-hand side is per <see cref="HotkeyActionKind"/> (spec §1).
/// </summary>
/// <remarks>
/// Everything embedded in a quoted literal (<c>SendText</c>, <c>SendKeys</c>, <c>Run</c>) passes
/// through <see cref="AhkEscaping.EscapeStringLiteral"/>. Token validation and string-literal
/// escaping are separate layers: <c>"</c> and <c>`</c> are legal one-character SendKeys tokens
/// (Send types them), so a validated token still has to be escaped or it terminates the literal.
/// Remap emits a bare validated key name — no literal, nothing to escape. Raw emits <c>Body</c>
/// verbatim — the sole unchecked path; a block body carries its own braces (2026-07-22 decision,
/// see spec Raw emission note — preserves byte-identity for converted legacy <c>Send</c> rows).
/// A <c>Run</c> target is a quoted literal, except for <c>%USERPROFILE%</c>, <c>%APPDATA%</c> and
/// <c>%LOCALAPPDATA%</c>, which become <c>EnvGet</c> calls.
/// </remarks>
internal static partial class HotkeyEmitter
{
    private const string ActiveWindow = "\"A\"";

    public static string Emit(Hotkey hk)
    {
        string rhs = hk.ActionKind switch
        {
            HotkeyActionKind.SendText => $"SendText(\"{AhkEscaping.EscapeStringLiteral(hk.Text ?? "")}\")",
            HotkeyActionKind.SendKeys => $"Send(\"{AhkEscaping.EscapeStringLiteral(hk.SendKeysContent ?? "")}\")",
            HotkeyActionKind.Run => $"Run({RunArgument(hk.RunTarget ?? "")})",
            HotkeyActionKind.Window => WindowCall(hk.WindowOp),
            HotkeyActionKind.Remap => RemapRhs(hk.RemapDest),
            HotkeyActionKind.Disable => "return",
            HotkeyActionKind.Raw => hk.Body ?? "",
            _ => throw new InvalidOperationException($"Unsupported HotkeyActionKind: {hk.ActionKind}"),
        };

        return $"{Prefix(hk)}{BuildModifiers(hk)}{hk.Key}::{rhs}";
    }

    // Run does not replace %NAME% itself, so the three user folder names become EnvGet calls. The list
    // is fixed: https://example.com/a%20b%20c holds %20b%, which looks like a name.
    [GeneratedRegex("%(USERPROFILE|APPDATA|LOCALAPPDATA)%", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UserFolderName();

    private static string RunArgument(string target)
    {
        // Split keeps each captured name, so the parts alternate: text, name, text.
        string[] parts = UserFolderName().Split(target);
        IEnumerable<string> arguments = parts.Select((part, i) =>
            i % 2 == 1 ? $"EnvGet(\"{part.ToUpperInvariant()}\")"
            : part.Length == 0 && parts.Length > 1 ? ""
            : $"\"{AhkEscaping.EscapeStringLiteral(part)}\"");

        // AHK joins two values that have a space between them.
        return string.Join(' ', arguments.Where(argument => argument.Length > 0));
    }

    private static string WindowCall(WindowOp? op) => op switch
    {
        WindowOp.Minimize => $"WinMinimize({ActiveWindow})",
        WindowOp.Maximize => $"WinMaximize({ActiveWindow})",
        WindowOp.Restore => $"WinRestore({ActiveWindow})",
        WindowOp.Close => $"WinClose({ActiveWindow})",
        WindowOp.ToggleAlwaysOnTop => $"WinSetAlwaysOnTop(-1, {ActiveWindow})",
        WindowOp.SnapLeft => SnapBody("l", "(r - l) // 2"),
        WindowOp.SnapRight => SnapBody("l + (r - l) // 2", "r - (l + (r - l) // 2)"),
        _ => throw new InvalidOperationException($"Unsupported WindowOp: {op}"),
    };

    // Snap to one half of the PRIMARY monitor's work area (which excludes the taskbar). WinRestore
    // first so a maximized window can be moved; `//` is AHK integer division. The right half's width
    // is measured back from r instead of reusing the left half's, so an odd work-area width still
    // reaches the right edge instead of leaving an uncovered column there. Resolving the window's
    // own monitor is a later refinement (design non-goal).
    private static string SnapBody(string x, string width) =>
        "{\n" +
        $"    WinRestore({ActiveWindow})\n" +
        "    MonitorGetWorkArea(MonitorGetPrimary(), &l, &t, &r, &b)\n" +
        $"    WinMove({x}, t, {width}, b - t, {ActiveWindow})\n" +
        "}";

    private static string RemapRhs(string? dest) =>
        dest ?? throw new InvalidOperationException("Remap requires a RemapDest");

    // $ forces the keyboard hook so a SendKeys binding cannot retrigger the script's own hotkeys
    // (spec §5). Emitted for every SendKeys on a keyboard key. Mouse/wheel keys (Wave 2) use the
    // mouse hook already and get no $ — until then, all registry keys are keyboard keys.
    private static string Prefix(Hotkey hk) =>
        hk.ActionKind == HotkeyActionKind.SendKeys ? "$" : "";

    private static string BuildModifiers(Hotkey hk)
    {
        string modifiers = "";
        if (hk.Ctrl) modifiers += "^";
        if (hk.Alt) modifiers += "!";
        if (hk.Shift) modifiers += "+";
        if (hk.Win) modifiers += "#";
        return modifiers;
    }
}
