using AHKFlowApp.Application.Commands.Hotkeys;
using AHKFlowApp.Application.DTOs;
using AHKFlowApp.Domain.Enums;
using FluentAssertions;
using FluentValidation.Results;
using Xunit;

namespace AHKFlowApp.Application.Tests.Validation;

public sealed class HotkeyRulesTests
{
    private const string UnknownKeyMessage =
        "Key must be a known key name (for example a, F5, Escape, Numpad0) "
      + "or a vkNN / scNNN code. Combined vkNNscNNN is not valid in a hotkey.";

    private static ValidationResult ValidateKey(string key)
    {
        CreateHotkeyDto dto = new(
            Description: "d",
            Key: key,
            ActionKind: HotkeyActionKind.Run,
            Ctrl: true,
            RunTarget: "notepad.exe",
            RunTargetKind: RunTargetKind.Application,
            AppliesToAllProfiles: true);

        return new CreateHotkeyCommandValidator().Validate(new CreateHotkeyCommand(dto));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("F5")]
    [InlineData("Escape")]
    [InlineData("Esc")]
    [InlineData("Numpad0")]
    [InlineData("Volume_Up")]
    [InlineData("vk1B")]
    [InlineData("sc001")]
    public void ValidKey_KnownKeyOrCode_IsAccepted(string key)
    {
        ValidationResult result = ValidateKey(key);

        result.Errors.Should().NotContain(e => e.PropertyName.EndsWith("Key"));
    }

    [Theory]
    [InlineData("NotAKey", UnknownKeyMessage)]
    [InlineData("vk1Bsc001", UnknownKeyMessage)]
    [InlineData("Joy1", UnknownKeyMessage)]
    [InlineData("", "Key is required.")]
    public void ValidKey_UnknownKey_IsRejected(string key, string message)
    {
        ValidationResult result = ValidateKey(key);

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Input.Key" && e.ErrorMessage == message);
    }

    [Theory]
    [InlineData(" a")]
    [InlineData("a ")]
    public void ValidKey_SurroundingWhitespace_IsStillRejected(string key)
    {
        ValidationResult result = ValidateKey(key);

        result.IsValid.Should().BeFalse();
    }

    // The free-text Parameters rules retired with the legacy column; the typed per-kind payload
    // grammars are covered by HotkeyKindConditionalRulesTests.
}
