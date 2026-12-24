using AHKFlowApp.Application.Commands.Hotstrings;
using AHKFlowApp.Application.DTOs;
using AHKFlowApp.Domain.Enums;
using FluentAssertions;
using FluentValidation.Results;
using Xunit;

namespace AHKFlowApp.Application.Tests.Hotstrings;

public sealed class CreateHotstringCommandValidatorTests
{
    private readonly CreateHotstringCommandValidator _sut = new();

    private static CreateHotstringCommand Cmd(
        string trigger = "btw",
        string replacement = "by the way",
        bool appliesToAllProfiles = true,
        Guid[]? profileIds = null,
        string? description = null,
        HotstringKind kind = HotstringKind.Text,
        string? dateTimeFormat = null,
        int? dateOffsetAmount = null,
        DateOffsetUnit? dateOffsetUnit = null,
        WindowMatchType? contextMatchType = null,
        string? contextValue = null,
        HotstringDelivery delivery = HotstringDelivery.Auto)
        => new(new CreateHotstringDto(
            trigger,
            replacement,
            profileIds,
            appliesToAllProfiles,
            Description: description,
            Kind: kind,
            DateTimeFormat: dateTimeFormat,
            DateOffsetAmount: dateOffsetAmount,
            DateOffsetUnit: dateOffsetUnit,
            ContextMatchType: contextMatchType,
            ContextValue: contextValue,
            Delivery: delivery));

    [Fact]
    public void Validate_WithAppliesToAllProfiles_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithValidProfileIds_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd(
            appliesToAllProfiles: false,
            profileIds: [Guid.NewGuid()]));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithEmptyTrigger_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(trigger: ""));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Trigger" &&
            e.ErrorMessage == "Trigger is required.");
    }

    [Fact]
    public void Validate_WithWhitespaceTrigger_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(trigger: "   "));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Trigger" &&
            e.ErrorMessage == "Trigger must not have leading or trailing whitespace.");
    }

    [Fact]
    public void Validate_WithTriggerAt50Chars_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd(trigger: new string('x', 50)));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithTriggerAt51Chars_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(trigger: new string('x', 51)));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Trigger" &&
            e.ErrorMessage == "Trigger must be 50 characters or fewer.");
    }

    [Theory]
    [InlineData(" btw")]
    [InlineData("btw ")]
    [InlineData(" btw ")]
    public void Validate_WithTriggerLeadingOrTrailingWhitespace_Fails(string trigger)
    {
        ValidationResult result = _sut.Validate(Cmd(trigger: trigger));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Trigger" &&
            e.ErrorMessage == "Trigger must not have leading or trailing whitespace.");
    }

    [Theory]
    [InlineData("bt\nw")]
    [InlineData("bt\rw")]
    [InlineData("bt\tw")]
    public void Validate_WithTriggerContainingControlChars_Fails(string trigger)
    {
        ValidationResult result = _sut.Validate(Cmd(trigger: trigger));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Trigger" &&
            e.ErrorMessage == "Trigger must not contain line breaks or tabs.");
    }

    [Theory]
    [InlineData("dür")]
    [InlineData("café")]
    [InlineData("niño")]
    public void Validate_WithUnicodeTrigger_Succeeds(string trigger)
    {
        ValidationResult result = _sut.Validate(Cmd(trigger: trigger));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithEmptyReplacement_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(replacement: ""));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Replacement" &&
            e.ErrorMessage == "Replacement is required.");
    }

    [Fact]
    public void Validate_WithReplacementAt4000Chars_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd(replacement: new string('x', 4000)));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithTypedReplacementAt4001Chars_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            replacement: new string('x', 4001),
            delivery: HotstringDelivery.Type));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Replacement" &&
            e.ErrorMessage == "Replacement must be 4000 characters or fewer.");
    }

    [Fact]
    public void Validate_TextAutoWithReplacementAt4001Chars_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd(
            replacement: new string('x', 4001),
            delivery: HotstringDelivery.Auto));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_TextTypeWithReplacementAt4001Chars_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            replacement: new string('x', 4001),
            delivery: HotstringDelivery.Type));

        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Replacement" &&
            e.ErrorMessage == "Replacement must be 4000 characters or fewer.");
    }

    [Fact]
    public void Validate_TextClipboardWithReplacementAt100000Chars_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd(
            replacement: new string('x', 100_000),
            delivery: HotstringDelivery.ClipboardPaste));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_TextClipboardWithReplacementAt100001Chars_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            replacement: new string('x', 100_001),
            delivery: HotstringDelivery.ClipboardPaste));

        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Replacement" &&
            e.ErrorMessage == "Replacement must be 100000 characters or fewer.");
    }

    [Fact]
    public void Validate_MacroWithReplacementAt4001Chars_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            replacement: new string('x', 4001)));

        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Replacement" &&
            e.ErrorMessage == "Replacement must be 4000 characters or fewer.");
    }

    [Fact]
    public void Validate_NonTextWithExplicitDelivery_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            delivery: HotstringDelivery.ClipboardPaste));

        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Delivery" &&
            e.ErrorMessage == "Delivery must be Auto unless Kind is Text.");
    }

    [Fact]
    public void Validate_InvalidDelivery_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(delivery: (HotstringDelivery)99));

        // Backlog 169: FluentValidation's default text named the property ("'Delivery' has a
        // range of values..."), and the UI shows the message without its key.
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Delivery" && e.ErrorMessage == "Choose an option in Delivery.");
    }

    [Fact]
    public void DateTimeKind_UndefinedOffsetUnit_FailsWithTheUnitLabel()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: "yyyy-MM-dd",
            dateOffsetAmount: 1,
            dateOffsetUnit: (DateOffsetUnit)99));

        // Backlog 169: the default text read "'Date Offset Unit' has a range of values...".
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.DateOffsetUnit"
            && e.ErrorMessage == "Choose an option in Unit under Adjust date.");
    }

    [Fact]
    public void Validate_WithNullDescription_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd(description: null));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithDescriptionAt200Chars_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd(description: new string('x', 200)));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithDescriptionAt201Chars_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(description: new string('x', 201)));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Description" &&
            e.ErrorMessage == "Description must be 200 characters or fewer.");
    }

    [Fact]
    public void Validate_AppliesToAllWithProfileIds_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            appliesToAllProfiles: true,
            profileIds: [Guid.NewGuid()]));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.ErrorMessage == "Profiles must be empty when Apply to all profiles is on.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // an empty list is no profile either, not only a missing one
    public void Validate_NotAppliesToAllWithNoProfileIds_Fails(bool sendEmptyList)
    {
        ValidationResult result = _sut.Validate(Cmd(
            appliesToAllProfiles: false,
            profileIds: sendEmptyList ? [] : null));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.ErrorMessage == "Choose at least one profile in Profiles, or turn on Apply to all profiles.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // a valid id in the list must not hide the empty one
    public void Validate_ProfileIdsContainsEmptyGuid_Fails(bool withValidId)
    {
        ValidationResult result = _sut.Validate(Cmd(
            appliesToAllProfiles: false,
            profileIds: withValidId ? [Guid.NewGuid(), Guid.Empty] : [Guid.Empty]));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.ErrorMessage == "Profiles must not contain an empty profile id.");
    }

    [Fact]
    public void Validate_ProfileIdsContainsDuplicates_Fails()
    {
        var id = Guid.NewGuid();

        ValidationResult result = _sut.Validate(Cmd(
            appliesToAllProfiles: false,
            profileIds: [id, id]));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.ErrorMessage == "Profiles must not list the same profile twice.");
    }

    [Fact]
    public void Kind_Text_Passes()
    {
        ValidationResult result = _sut.Validate(Cmd(kind: HotstringKind.Text));

        result.Errors.Should().NotContain(e => e.PropertyName == "Input.Kind");
    }

    [Fact]
    public void Kind_DateTime_Passes()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: "yyyy-MM-dd"));

        result.Errors.Should().NotContain(e => e.PropertyName == "Input.Kind");
        result.Errors.Should().NotContain(e => e.PropertyName == "Input.Replacement");
    }

    [Theory]
    [InlineData(":K1000 SE*:ftw::for the win")]
    [InlineData("::1234567890123456789012345678901234567890::x")] // trigger of exactly 40 characters
    public void RawKind_InlineDefinition_Accepted(string definition)
    {
        ValidationResult result = _sut.Validate(Cmd(
            trigger: "",
            kind: HotstringKind.Raw,
            replacement: definition));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void RawKind_BraceBodyDefinition_Accepted()
    {
        ValidationResult result = _sut.Validate(Cmd(
            trigger: "",
            kind: HotstringKind.Raw,
            replacement: ":*:rng::\n{\nSend String(Random(1, 100))\n}"));

        result.IsValid.Should().BeTrue();
    }

    // The Raw rules run in order and stop at the first broken one. A definition that breaks two rules
    // must show one message, so the Raw rule tests below assert a single error.
    [Theory]
    [InlineData("just some text")]
    [InlineData(null)] // a missing definition gets this message too, not an exception
    public void RawKind_Rule1_NotAHotstring_Fails(string? definition)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: definition!));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be(
            "Not a valid hotstring definition — expected `:options:trigger::replacement`.");
    }

    [Fact]
    public void RawKind_Rule2_MultipleDefinitions_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: "::a::1\n::b::2"));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be(
            "Multiple hotstrings detected — paste one definition at a time.");
    }

    // Regression: a pasted definition with nothing between the colons is saved with an empty trigger.
    // The client Trigger field is ignored for Raw, so no other rule catches it.
    [Theory]
    [InlineData("::::x")]
    [InlineData(":X0:::x")] // also has an unknown option
    public void RawKind_Rule3_EmptyTrigger_Fails(string definition)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: definition));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be("Trigger is required.");
    }

    [Theory]
    [InlineData("::")]
    [InlineData(":X0:")] // also has an unknown option
    public void RawKind_Rule3_TriggerOver40Chars_Fails(string options)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: $"{options}{new string('a', 41)}::x"));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be(
            "Trigger must be 40 characters or fewer.");
    }

    [Theory]
    [InlineData("::a`nb::x")]
    [InlineData("::`nb::x")] // the line break is the first character
    [InlineData(":X0:a`nb::x")] // also has an unknown option
    public void RawKind_Rule3_EscapedNewlineTrigger_Fails(string definition)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: definition));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be(
            "Trigger must not contain line breaks or tabs.");
    }

    [Theory]
    [InlineData(":X0:t::x")]
    [InlineData(":X0:t::")] // also has no body
    public void RawKind_Rule4_UnknownOption_X0_Fails(string definition)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: definition));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be("Unknown hotstring option 'X0'.");
    }

    [Theory]
    [InlineData(":*:t::\n{\n#Requires AutoHotkey v2.0\n}")]
    [InlineData(":*:t::\n{\n#Requires AutoHotkey v2.0")] // also has an unclosed brace
    public void RawKind_Rule5_DirectiveLine_Fails(string definition)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: definition));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be(
            "Raw definition must not contain directive lines starting with '#'.");
    }

    [Theory]
    [InlineData("")]
    [InlineData("; note\n")] // also has a comment that does not fit in the full Description
    public void RawKind_Rule6_UnbalancedBraces_Fails(string comment)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw,
            description: new string('d', 200),
            replacement: comment + ":*:t::\n{\nSend foo\n"));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be(
            "Raw definition must have balanced braces.");
    }

    [Fact]
    public void RawKind_OtbBrace_Passes()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: "::btw::{\nSend foo\n}"));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void RawKind_ContinuationSection_Passes()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: ":*:long::\n(\nline1\nline2\n)"));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(193)] // 193 + a line break + "a note" fills Description to exactly 200
    public void RawKind_LeadingComment_Passes(int descriptionLength)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw,
            description: new string('d', descriptionLength),
            replacement: "; a note\n::btw::by the way"));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void RawKind_LiftedCommentOverflowsDescription_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw,
            description: new string('d', 195),
            replacement: "; " + new string('c', 50) + "\n::btw::by the way"));

        result.Errors.Should().Contain(e =>
            e.ErrorMessage == "Pasted comment does not fit in Description (200-char max) — shorten it or remove the comment lines.");
    }

    [Fact]
    public void RawKind_LiftedCommentExcludedFrom4200_Passes()
    {
        // Definition body is exactly at the limit; a leading comment pushes the raw paste over 4200
        // but comment lines leave the definition, so length is measured without them.
        string comment = "; note\n";
        string definition = ":*:t::" + new string('x', 4194); // 6 + 4194 = 4200

        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: comment + definition));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(":*:t::")]
    [InlineData(":X0:t::")] // also has an unknown option
    public void RawKind_Rule8_OverMaxLength_Fails(string firstLine)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: firstLine + new string('x', 4201)));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should().Be(
            "Raw definition must be 4200 characters or fewer.");
    }

    [Fact]
    public void RawKind_ExactlyMaxLength_Passes()
    {
        // 6-char prefix + 4194 = 4200 total. The generic 4000 replacement cap must not shadow this.
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: ":*:t::" + new string('x', 4194)));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void RawKind_BetweenOldAndNewLimit_Passes()
    {
        // 4100 chars: over the old 4000 replacement cap, under Raw's 4200 limit. Regression guard for
        // ValidReplacement shadowing the Raw-specific limit.
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Raw, replacement: ":*:t::" + new string('x', 4094)));

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void RawKind_WhitespaceOnlyInlineReplacement_NormalizesToBareTrigger_Fails()
    {
        // "::t::    " validates as a non-empty inline replacement pre-normalization, but the handler
        // persists the normalized "::t::" (trailing spaces stripped). Validation must judge the
        // normalized form so it can't accept what save then persists as an invalid bare trigger.
        ValidationResult result = _sut.Validate(Cmd(
            trigger: "", kind: HotstringKind.Raw, replacement: "::t::    "));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.ErrorMessage == "Add a replacement after `::`, or put `{` (code) or `(` (multi-line text) on its own line below the trigger.");
    }

    [Fact]
    public void RawKind_LoneCrDirectiveLine_Fails()
    {
        // Directive line separated by lone CRs — undetected when the rule split on '\n' only.
        ValidationResult result = _sut.Validate(Cmd(
            trigger: "", kind: HotstringKind.Raw, replacement: ":*:t::\r{\r#foo\r}"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.ErrorMessage == "Raw definition must not contain directive lines starting with '#'.");
    }

    [Fact]
    public void RawKind_DirectiveAfterCommentCloser_Fails()
    {
        // AutoHotkey ends the comment at a leading "*/" and reads the rest of that line as code.
        ValidationResult result = _sut.Validate(Cmd(
            trigger: "", kind: HotstringKind.Raw, replacement: "::t::\n{\n/*\n*/ #SingleInstance Force\n}"));

        result.Errors.Should().ContainSingle().Which.ErrorMessage.Should()
            .Be("Raw definition must not contain directive lines starting with '#'.");
    }

    [Fact]
    public void RawKind_EmptyClientTrigger_PassesTriggerGate()
    {
        // The client-sent Trigger is ignored for Raw; an empty one must not raise "Trigger is required."
        ValidationResult result = _sut.Validate(Cmd(
            trigger: "", kind: HotstringKind.Raw, replacement: "::btw::by the way"));

        result.Errors.Should().NotContain(e => e.PropertyName == "Input.Trigger");
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("Dear {{cursor}},")]
    [InlineData("{{key:Enter}}{{cursor}}")] // a key press is only forbidden after the cursor
    public void Kind_Macro_Passes(string replacement)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            replacement: replacement));

        result.Errors.Should().NotContain(e => e.PropertyName == "Input.Kind");
        result.Errors.Should().NotContain(e => e.PropertyName == "Input.Replacement");
    }

    [Theory]
    [InlineData("{{key:Escape}}")]
    [InlineData("{{cursor}}{{cursor}}{{key:Escape}}")] // a malformed token stops the cursor checks
    public void MacroKind_MalformedToken_Fails(string replacement)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            replacement: replacement));

        result.Errors.Should().ContainSingle().Which.Should().Match<ValidationFailure>(e =>
            e.PropertyName == "Input.Replacement" &&
            e.ErrorMessage == "Unknown token '{{key:Escape}}'. Allowed: {{cursor}}, {{key:Enter}}, {{key:Tab}}.");
    }

    [Theory]
    [InlineData("{{cursor}}{{cursor}}")]
    [InlineData("{{cursor}}{{cursor}}{{key:Enter}}")] // one message, not a second one about the key
    public void MacroKind_TwoCursors_Fails(string replacement)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            replacement: replacement));

        result.Errors.Should().ContainSingle().Which.Should().Match<ValidationFailure>(e =>
            e.PropertyName == "Input.Replacement" &&
            e.ErrorMessage == "Macro replacement must contain at most one {{cursor}} token.");
    }

    [Fact]
    public void MacroKind_KeyAfterCursor_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            replacement: "{{cursor}}{{key:Enter}}"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Replacement" &&
            e.ErrorMessage == "Macro replacement must not contain {{key:...}} tokens after {{cursor}}.");
    }

    [Fact]
    public void MacroKind_WithNonNullDateTimeFormat_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            replacement: "Dear {{cursor}},",
            dateTimeFormat: "yyyy-MM-dd"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.DateTimeFormat" &&
            e.ErrorMessage == "Format must be empty unless Kind is Date & time.");
    }

    [Fact]
    public void MacroKind_CursorOnly_Passes()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            replacement: "{{cursor}}"));

        result.Errors.Should().NotContain(e => e.PropertyName == "Input.Replacement");
    }

    [Fact]
    public void MacroKind_EscapedLiteralOnly_Passes()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            replacement: "{{{{first_name}}}}"));

        result.Errors.Should().NotContain(e => e.PropertyName == "Input.Replacement");
    }

    [Fact]
    public void MacroKind_EscapedLiteralWithMalformedToken_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Macro,
            replacement: "{{{{first_name}}}} {{key:Entr}}"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.Replacement" &&
            e.ErrorMessage == "Unknown token '{{key:Entr}}'. Allowed: {{cursor}}, {{key:Enter}}, {{key:Tab}}.");
    }

    [Fact]
    public void DateTimeKind_WithNonEmptyReplacement_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "not empty",
            dateTimeFormat: "yyyy-MM-dd"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Input.Replacement");
    }

    [Fact]
    public void DateTimeKind_WithNullDateTimeFormat_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: null));

        result.IsValid.Should().BeFalse();
        // Backlog 169: in the UI only the Custom format field can leave the format empty.
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.DateTimeFormat" && e.ErrorMessage == "Custom format is required.");
    }

    [Fact]
    public void TextKind_WithNonNullDateTimeFormat_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Text,
            dateTimeFormat: "yyyy-MM-dd"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Input.DateTimeFormat");
    }

    [Theory]
    [InlineData(1, DateOffsetUnit.Days)]
    [InlineData(3651, (DateOffsetUnit)99)] // the range and unit checks belong to Date & time only
    public void TextKind_WithNonNullDateOffsetAmountOrUnit_Fails(int amount, DateOffsetUnit unit)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.Text,
            dateOffsetAmount: amount,
            dateOffsetUnit: unit));

        result.Errors.Should().ContainSingle(e => e.PropertyName == "Input.DateOffsetAmount")
            .Which.ErrorMessage.Should().Be("Amount under Adjust date must be empty unless Kind is Date & time.");
        result.Errors.Should().ContainSingle(e => e.PropertyName == "Input.DateOffsetUnit")
            .Which.ErrorMessage.Should().Be("Unit under Adjust date must be empty unless Kind is Date & time.");
    }

    [Fact]
    public void DateTimeKind_OffsetAmountZero_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: "yyyy-MM-dd",
            dateOffsetAmount: 0,
            dateOffsetUnit: DateOffsetUnit.Days));

        result.Errors.Should().NotContain(e =>
            e.PropertyName == "Input.DateOffsetAmount" || e.PropertyName == "Input.DateOffsetUnit");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3651)] // the range check waits until both fields are set
    public void DateTimeKind_OffsetAmountWithoutUnit_Fails(int amount)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: "yyyy-MM-dd",
            dateOffsetAmount: amount,
            dateOffsetUnit: null));

        result.Errors.Should().ContainSingle().Which.Should().Match<ValidationFailure>(e =>
            e.PropertyName == "Input.DateOffsetAmount" &&
            e.ErrorMessage == "Adjust date needs both an Amount and a Unit, or neither.");
    }

    [Theory]
    [InlineData(-3650)]
    [InlineData(3650)]
    public void DateTimeKind_OffsetAmountAtBounds_Succeeds(int amount)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: "yyyy-MM-dd",
            dateOffsetAmount: amount,
            dateOffsetUnit: DateOffsetUnit.Days));

        result.Errors.Should().NotContain(e => e.PropertyName == "Input.DateOffsetAmount");
    }

    [Theory]
    [InlineData(-3651)]
    [InlineData(3651)]
    public void DateTimeKind_OffsetAmountBeyondBounds_Fails(int amount)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: "yyyy-MM-dd",
            dateOffsetAmount: amount,
            dateOffsetUnit: DateOffsetUnit.Days));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Input.DateOffsetAmount");
    }

    [Theory]
    [InlineData("yyyy-MM-dd")]
    [InlineData("dd-MM-yyyy")]
    [InlineData("MM/dd/yyyy")]
    [InlineData("dddd d MMMM yyyy")]
    [InlineData("ddd d MMM yyyy")]
    [InlineData("MMMM yyyy")]
    [InlineData("HH:mm")]
    [InlineData("HH:mm:ss")]
    [InlineData("h:mm tt")]
    [InlineData("yyyy-MM-dd HH:mm")]
    [InlineData("yyyy-MM-dd HH:mm:ss")]
    [InlineData("yyyyMMdd-HHmmss")]
    public void DateTimeFormat_CuratedPresets_Pass(string format)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: format));

        result.Errors.Should().NotContain(e => e.PropertyName == "Input.DateTimeFormat");
    }

    [Theory]
    [InlineData("\"yyyy\"")]
    [InlineData("`yyyy`")]
    [InlineData("'yyyy'")]
    [InlineData("yyyy\\MM")]
    [InlineData("yyyy%MM")]
    [InlineData("yyyy;MM")]
    [InlineData("yyyy{0}")]
    [InlineData("yyyy\nMM")]
    [InlineData("yyyy fMM")]
    [InlineData("yyyy zMM")]
    [InlineData("yyyy KMM")]
    [InlineData("yyyy nMM")]
    [InlineData("")]
    [InlineData("---")]
    public void DateTimeFormat_InvalidValues_Fail(string format)
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: format));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Input.DateTimeFormat");
    }

    [Fact]
    public void DateTimeFormat_At51Chars_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: new string('y', 51)));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.DateTimeFormat"
            && e.ErrorMessage == "Custom format must be 50 characters or fewer.");
    }

    // Backlog 169: every Format preset passes, so only text typed into Custom format can fail
    // the token check. The message names that field, not the Format select.
    [Fact]
    public void DateTimeFormat_UnsupportedToken_NamesCustomFormat()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: "yyyy KMM"));

        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.DateTimeFormat"
            && e.ErrorMessage == "Custom format contains unsupported characters or tokens.");
    }

    [Fact]
    public void DateTimeFormat_At50Chars_Succeeds()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: new string('y', 50)));

        result.Errors.Should().NotContain(e => e.PropertyName == "Input.DateTimeFormat");
    }

    [Fact]
    public void Validate_ContextMatchTypeWithoutValue_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: WindowMatchType.Executable,
            contextValue: null));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.ContextMatchType" &&
            e.ErrorMessage == "Match by and Value under Window context must both be set, or both be empty.");
    }

    [Fact]
    public void Validate_ContextValueWithoutMatchType_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: null,
            contextValue: "notepad.exe"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.ContextMatchType" &&
            e.ErrorMessage == "Match by and Value under Window context must both be set, or both be empty.");
    }

    [Fact]
    public void Validate_ContextBothNull_Passes()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: null,
            contextValue: null));

        result.Errors.Should().NotContain(e =>
            e.PropertyName == "Input.ContextMatchType" || e.PropertyName == "Input.ContextValue");
    }

    [Fact]
    public void Validate_ContextValueEmpty_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: WindowMatchType.Executable,
            contextValue: ""));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.ContextValue" &&
            e.ErrorMessage == "Value under Window context must not be blank.");
    }

    [Fact]
    public void Validate_ContextValueWhitespaceOnly_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: WindowMatchType.Executable,
            contextValue: "   "));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.ContextValue" &&
            e.ErrorMessage == "Value under Window context must not be blank.");
    }

    [Fact]
    public void Validate_ContextMatchTypeOutOfRange_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: (WindowMatchType)99,
            contextValue: "notepad.exe"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Input.ContextMatchType");
    }

    [Fact]
    public void Validate_ContextValueOver200Chars_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: WindowMatchType.TitleContains,
            contextValue: new string('x', 201)));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e =>
            e.PropertyName == "Input.ContextValue" &&
            e.ErrorMessage == "Value under Window context must be 200 characters or fewer.");
    }

    [Fact]
    public void Validate_ContextValueWithDoubleQuote_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: WindowMatchType.TitleContains,
            contextValue: "some \"title\""));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Input.ContextValue");
    }

    [Fact]
    public void Validate_ContextValueWithBacktick_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: WindowMatchType.TitleContains,
            contextValue: "some `title`"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Input.ContextValue");
    }

    [Fact]
    public void Validate_ContextValueWithControlChar_Fails()
    {
        ValidationResult result = _sut.Validate(Cmd(
            contextMatchType: WindowMatchType.TitleContains,
            contextValue: "sometitle"));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Input.ContextValue");
    }

    [Fact]
    public void Validate_ContextOnDateTimeKind_Passes()
    {
        ValidationResult result = _sut.Validate(Cmd(
            kind: HotstringKind.DateTime,
            replacement: "",
            dateTimeFormat: "yyyy-MM-dd",
            contextMatchType: WindowMatchType.WindowClass,
            contextValue: "Notepad"));

        result.Errors.Should().NotContain(e =>
            e.PropertyName == "Input.ContextMatchType" || e.PropertyName == "Input.ContextValue");
    }
}
