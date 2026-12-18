using System.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using LISSTech.Billboard.Models;
using LISSTech.Billboard.Services;
using Xunit;

namespace LISSTech.Billboard.Tests;

public class CliParserTests
{
    [Fact]
    public void ParseFlags_MinimalArgs_ReturnsConfig()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Info",
            "--title", "Hello",
            "--message", "World"
        });

        Assert.Equal(NotificationType.Info, config.Type);
        Assert.Equal("Hello", config.Title);
        Assert.Equal("World", config.Message);
        Assert.Null(config.Timeout);
        Assert.False(config.Modal);
        Assert.Equal(ThemeMode.Auto, config.Theme);
        Assert.Null(config.PipeName);
        Assert.Empty(config.Buttons);
    }

    [Fact]
    public void ParseFlags_AllFlags_ReturnsConfig()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Warn",
            "--title", "My Title",
            "--message", "My Message",
            "--timeout", "30",
            "--modal",
            "--theme", "Dark",
            "--pipe", "my-pipe",
            "--buttons", "OK:ok:Primary;Cancel:cancel:Ghost"
        });

        Assert.Equal(NotificationType.Warn, config.Type);
        Assert.Equal("My Title", config.Title);
        Assert.Equal("My Message", config.Message);
        Assert.Equal(30, config.Timeout);
        Assert.True(config.Modal);
        Assert.Equal(ThemeMode.Dark, config.Theme);
        Assert.Equal("my-pipe", config.PipeName);
        Assert.Equal(2, config.Buttons.Count);
        Assert.Equal("OK", config.Buttons[0].Label);
        Assert.Equal("ok", config.Buttons[0].Value);
        Assert.Equal(ButtonStyle.Primary, config.Buttons[0].Style);
        Assert.Equal("Cancel", config.Buttons[1].Label);
        Assert.Equal("cancel", config.Buttons[1].Value);
        Assert.Equal(ButtonStyle.Ghost, config.Buttons[1].Style);
    }

    [Fact]
    public void ParseFlags_CaseInsensitive()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "CRITICAL",
            "--title", "Alert",
            "--message", "Something critical",
            "--theme", "Light"
        });

        Assert.Equal(NotificationType.Critical, config.Type);
        Assert.Equal(ThemeMode.Light, config.Theme);
    }

    [Fact]
    public void ParseFlags_ButtonsWithoutStyle_DefaultsToGhost()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Question",
            "--title", "Choose",
            "--message", "Pick one",
            "--buttons", "Yes:yes;No:no"
        });

        Assert.Equal(2, config.Buttons.Count);
        Assert.Equal(ButtonStyle.Ghost, config.Buttons[0].Style);
        Assert.Equal(ButtonStyle.Ghost, config.Buttons[1].Style);
    }

    [Fact]
    public void ParseFlags_MissingRequired_Throws()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[]
            {
                "--type", "Alert",
                "--title", "My Title"
                // --message missing
            })
        );

        Assert.Contains("message", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseFlags_QuestionType_DefaultsToOkButton()
    {
        var config = CliParser.Parse(new[] { "--type", "Question", "--title", "T", "--message", "M" });
        Assert.Single(config.Buttons);
        Assert.Equal("OK", config.Buttons[0].Label);
        Assert.Equal("ok", config.Buttons[0].Value);
        Assert.Equal(ButtonStyle.Primary, config.Buttons[0].Style);
    }

    [Fact]
    public void ParseFlags_QuestionType_WithExplicitButtons_DoesNotAddDefault()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Question",
            "--title", "T",
            "--message", "M",
            "--buttons", "Yes:yes:primary;No:no:ghost"
        });
        Assert.Equal(2, config.Buttons.Count);
        Assert.Equal("Yes", config.Buttons[0].Label);
        Assert.Equal("No", config.Buttons[1].Label);
    }

    [Fact]
    public void ParseFlags_IllustrationNone_SetsNullIllustration()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Info",
            "--title", "T",
            "--message", "M",
            "--illustration", "none"
        });
        Assert.Equal("none", config.Illustration);
    }

    [Fact]
    public void EffectiveTimeout_UsesPerTypeDefaults()
    {
        var info = CliParser.Parse(new[] { "--type", "Info", "--title", "T", "--message", "M" });
        var critical = CliParser.Parse(new[] { "--type", "Critical", "--title", "T", "--message", "M" });
        var alert = CliParser.Parse(new[] { "--type", "Alert", "--title", "T", "--message", "M" });

        Assert.Equal(10, info.EffectiveTimeout);
        Assert.Equal(0, critical.EffectiveTimeout);
        Assert.Equal(15, alert.EffectiveTimeout);
    }

    [Fact]
    public void EffectiveTimeout_ExplicitOverridesDefault()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Critical",
            "--title", "T",
            "--message", "M",
            "--timeout", "60"
        });

        Assert.Equal(60, config.EffectiveTimeout);
    }

    // JSON stdin tests

    [Fact]
    public void ParseJson_PascalCase_ReturnsConfig()
    {
        var json = """{"Type":"Info","Title":"Hello","Message":"World"}""";
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(json));

        Assert.Equal(NotificationType.Info, config.Type);
        Assert.Equal("Hello", config.Title);
        Assert.Equal("World", config.Message);
        Assert.Null(config.Timeout);
        Assert.False(config.Modal);
    }

    [Fact]
    public void ParseJson_CamelCase_ReturnsConfig()
    {
        var json = """{"type":"warn","title":"Warning","message":"Something went wrong"}""";
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(json));

        Assert.Equal(NotificationType.Warn, config.Type);
        Assert.Equal("Warning", config.Title);
    }

    [Fact]
    public void ParseJson_AllOptionalFields_Parsed()
    {
        var json = """{"Type":"Alert","Title":"T","Message":"M","Timeout":30,"Modal":true,"Theme":"Dark","PipeName":"my-pipe","MspName":"Acme IT","MspLogo":"C:\\logo.png"}""";
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(json));

        Assert.Equal(30, config.Timeout);
        Assert.True(config.Modal);
        Assert.Equal(ThemeMode.Dark, config.Theme);
        Assert.Equal("my-pipe", config.PipeName);
        Assert.Equal("Acme IT", config.Branding?.Name);
        Assert.Equal("C:\\logo.png", config.Branding?.Logo);
    }

    [Fact]
    public void ParseJson_WithButtons_ParsesButtonArray()
    {
        var json = """{"Type":"Question","Title":"T","Message":"M","Buttons":[{"Label":"Yes","Value":"yes","Style":"Primary"},{"Label":"No","Value":"no"}]}""";
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(json));

        Assert.Equal(2, config.Buttons.Count);
        Assert.Equal("Yes", config.Buttons[0].Label);
        Assert.Equal("yes", config.Buttons[0].Value);
        Assert.Equal(ButtonStyle.Primary, config.Buttons[0].Style);
        Assert.Equal("No", config.Buttons[1].Label);
        Assert.Equal(ButtonStyle.Ghost, config.Buttons[1].Style);
    }

    [Fact]
    public void ParseJson_IllustrationNone_SetsNullIllustration()
    {
        var json = """{"Type":"Info","Title":"T","Message":"M","Illustration":"none"}""";
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(json));

        Assert.Equal("none", config.Illustration);
    }

    [Fact]
    public void ParseJson_MissingRequired_Throws()
    {
        var json = """{"Type":"Info","Title":"T"}""";
        Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--json" }, new StringReader(json)));
    }

    [Fact]
    public void ParseJson_FlagsOverrideJsonValues()
    {
        var json = """{"Type":"Info","Title":"From JSON","Message":"JSON message"}""";
        var config = CliParser.Parse(new[] { "--json", "--title", "Flag Override" }, new StringReader(json));

        Assert.Equal("Flag Override", config.Title);
        Assert.Equal("JSON message", config.Message);
    }

    [Fact]
    public void ParseFlags_MspNameAndLogo_Parsed()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Info",
            "--title", "T",
            "--message", "M",
            "--msp-name", "Acme IT",
            "--msp-logo", @"C:\logo.png"
        });

        Assert.Equal("Acme IT", config.Branding?.Name);
        Assert.Equal(@"C:\logo.png", config.Branding?.Logo);
    }

    [Fact]
    public void ParseFlags_IllustrationCustomName_Preserved()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Info",
            "--title", "T",
            "--message", "M",
            "--illustration", "custom-banner"
        });

        Assert.Equal("custom-banner", config.Illustration);
    }

    [Fact]
    public void ParseFlags_NegativeTimeout_Throws()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[]
            {
                "--type", "Info",
                "--title", "T",
                "--message", "M",
                "--timeout", "-1"
            })
        );
        Assert.Contains("timeout", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseJson_NegativeTimeout_Throws()
    {
        var json = """{"Type":"Info","Title":"T","Message":"M","Timeout":-1}""";
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--json" }, new StringReader(json)));
        Assert.Contains("timeout", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseFlags_NonNumericTimeout_ThrowsArgumentException()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[]
            {
                "--type", "Info",
                "--title", "T",
                "--message", "M",
                "--timeout", "abc"
            })
        );
        Assert.Contains("timeout", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseFlags_ButtonWithEmptyLabel_Throws()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[]
            {
                "--type", "Info",
                "--title", "T",
                "--message", "M",
                "--buttons", ":ok:primary"
            })
        );
        Assert.Contains("label", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseFlags_ButtonWithEmptyValue_Throws()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[]
            {
                "--type", "Info",
                "--title", "T",
                "--message", "M",
                "--buttons", "OK::primary"
            })
        );
        Assert.Contains("value", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseJson_ButtonWithEmptyLabel_Throws()
    {
        var json = """{"Type":"Info","Title":"T","Message":"M","Buttons":[{"Label":"","Value":"ok"}]}""";
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--json" }, new StringReader(json)));
        Assert.Contains("label", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseJson_ButtonWithEmptyValue_Throws()
    {
        var json = """{"Type":"Info","Title":"T","Message":"M","Buttons":[{"Label":"OK","Value":""}]}""";
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--json" }, new StringReader(json)));
        Assert.Contains("value", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseFlags_ButtonValueWithColons_ParsedCorrectly()
    {
        // Button values can contain colons (e.g. URLs); only split on first two colons
        var config = CliParser.Parse(new[]
        {
            "--type", "Info",
            "--title", "T",
            "--message", "M",
            "--buttons", "Open Site:https://example.com/path:primary;Dismiss:dismiss"
        });

        Assert.Equal(2, config.Buttons.Count);
        Assert.Equal("Open Site", config.Buttons[0].Label);
        Assert.Equal("https://example.com/path", config.Buttons[0].Value);
        Assert.Equal(ButtonStyle.Primary, config.Buttons[0].Style);
        Assert.Equal("Dismiss", config.Buttons[1].Label);
        Assert.Equal("dismiss", config.Buttons[1].Value);
    }

    [Fact]
    public void ParseFlags_ButtonLabelAndValueWithWhitespace_AreTrimmed()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Info",
            "--title", "T",
            "--message", "M",
            "--buttons", "  OK  :  ok  :primary"
        });

        Assert.Single(config.Buttons);
        Assert.Equal("OK", config.Buttons[0].Label);
        Assert.Equal("ok", config.Buttons[0].Value);
    }

    [Fact]
    public void ParseJson_ButtonLabelAndValueWithWhitespace_AreTrimmed()
    {
        var json = """{"Type":"Info","Title":"T","Message":"M","Buttons":[{"Label":"  OK  ","Value":"  ok  "}]}""";
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(json));

        Assert.Single(config.Buttons);
        Assert.Equal("OK", config.Buttons[0].Label);
        Assert.Equal("ok", config.Buttons[0].Value);
    }

    [Fact]
    public void ParseFlags_InvalidType_ThrowsWithHelpfulMessage()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--type", "badtype", "--title", "T", "--message", "M" }));
        Assert.Contains("badtype", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("info", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseFlags_InvalidTheme_ThrowsWithHelpfulMessage()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--type", "Info", "--title", "T", "--message", "M", "--theme", "neon" }));
        Assert.Contains("neon", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("light", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseJson_InvalidType_ThrowsWithHelpfulMessage()
    {
        var json = """{"Type":"badtype","Title":"T","Message":"M"}""";
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--json" }, new StringReader(json)));
        Assert.Contains("badtype", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("info", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseJson_InvalidButtonStyle_ThrowsWithHelpfulMessage()
    {
        var json = """{"Type":"Info","Title":"T","Message":"M","Buttons":[{"Label":"OK","Value":"ok","Style":"badstyle"}]}""";
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--json" }, new StringReader(json)));
        Assert.Contains("badstyle", ex.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("ghost", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Parse_MspNameAndLogo_CreatesBrandingConfig()
    {
        var args = new[] { "--type", "info", "--title", "T", "--message", "M",
            "--msp-name", "LISS Consulting", "--msp-logo", "C:\\logo.png" };
        var config = CliParser.Parse(args);

        Assert.NotNull(config.Branding);
        Assert.Equal("LISS Consulting", config.Branding!.Name);
        Assert.Equal("C:\\logo.png", config.Branding.Logo);
    }

    [Fact]
    public void Parse_NoMspFlags_BrandingIsNull()
    {
        var args = new[] { "--type", "info", "--title", "T", "--message", "M" };
        var config = CliParser.Parse(args);

        Assert.Null(config.Branding);
    }

    [Fact]
    public void ParsePayload_RoundTripsServiceUiUnsafeText()
    {
        var originalArgs = new[]
        {
            "--type", "Info",
            "--title", "RMM maintenance \"window\"",
            "--message", "🚀 Path: C:\\Program Files\\LISS\\\r\nHe said \"hello\"; A&B's test — café ✓ 完了; $(calc.exe) | <script>",
            "--timeout", "30",
            "--msp-name", "LISS Consulting"
        };

        var payload = CliParser.EncodePayload(originalArgs);
        Assert.DoesNotContain(payload, char.IsWhiteSpace);
        Assert.DoesNotContain('"', payload);
        var config = CliParser.Parse(new[] { "--payload", payload });

        Assert.Equal("RMM maintenance \"window\"", config.Title);
        Assert.Equal("🚀 Path: C:\\Program Files\\LISS\\\r\nHe said \"hello\"; A&B's test — café ✓ 完了; $(calc.exe) | <script>", config.Message);
        Assert.Equal("LISS Consulting", config.Branding?.Name);
        Assert.Equal(30, config.Timeout);
    }

    [Fact]
    public void ParsePayload_WithMixedOptions_Throws()
    {
        var payload = CliParser.EncodePayload(new[]
        {
            "--type", "Info", "--title", "T", "--message", "M"
        });

        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--payload", payload, "--modal" }));

        Assert.Contains("only command-line option", ex.Message);
    }

    [Fact]
    public void EncodePayload_WithUnpairedSurrogate_Throws()
    {
        Assert.Throws<System.Text.EncoderFallbackException>(() =>
            CliParser.EncodePayload(new[] { "--message", "\uD800" }));
    }

    [Fact]
    public void ParsePayload_WithMalformedBase64_ThrowsHelpfulError()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            CliParser.Parse(new[] { "--payload", "not-base64!" }));

        Assert.Contains("valid Billboard argument payload", ex.Message);
    }

    [Theory]
    [InlineData("StarryNight", ThemeMode.StarryNight)]
    [InlineData("WaterLilies", ThemeMode.WaterLilies)]
    [InlineData("GreatWave", ThemeMode.GreatWave)]
    public void ParseFlags_ArtisticTheme_ReturnsTheme(string value, ThemeMode expected)
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Info", "--title", "T", "--message", "M",
            "--theme", value
        });

        Assert.Equal(expected, config.Theme);
    }

    [Fact]
    public void ParseFlags_InputOptions_ReturnInputDefinition()
    {
        var config = CliParser.Parse(new[]
        {
            "--type", "Question", "--title", "T", "--message", "M", "--modal",
            "--input-label", "الاسم",
            "--input-placeholder", "اكتب اسمك",
            "--input-default", "ليلى",
            "--input-required",
            "--input-multiline",
            "--input-max-length", "80"
        });

        var input = Assert.IsType<InputDefinition>(config.Input);
        Assert.Equal("الاسم", input.Label);
        Assert.Equal("اكتب اسمك", input.Placeholder);
        Assert.Equal("ليلى", input.DefaultValue);
        Assert.True(input.Required);
        Assert.True(input.Multiline);
        Assert.Equal(80, input.MaxLength);
    }

    [Fact]
    public void ParseFlags_InputWithoutModal_Throws()
    {
        var ex = Assert.Throws<ArgumentException>(() => CliParser.Parse(new[]
        {
            "--type", "Question", "--title", "T", "--message", "M",
            "--input-label", "Response"
        }));

        Assert.Contains("modal", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ParseJson_InputObject_ReturnsInputDefinition()
    {
        var json = """
            {"Type":"Question","Title":"T","Message":"M","Modal":true,
             "Input":{"Label":"Reason","Placeholder":"Explain","Required":true,"MaxLength":64}}
            """;
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(json));

        Assert.Equal("Reason", config.Input?.Label);
        Assert.Equal("Explain", config.Input?.Placeholder);
        Assert.True(config.Input?.Required);
        Assert.Equal(64, config.Input?.MaxLength);
    }

    [Fact]
    public void BillboardResult_FromButton_PreservesInput()
    {
        var result = BillboardResult.FromButton(
            new ButtonDefinition { Label = "OK", Value = "ok" },
            0,
            "typed response");

        Assert.Equal("typed response", result.Input);
    }


    private static string[] RestartArgs(params string[] extra) =>
        new[]
        {
            "--type", "Question", "--title", "T", "--message", "M", "--modal", "--input-label", "Restart time",
            "--input-kind", "restarttime"
        }.Concat(extra).ToArray();

    [Fact]
    public void ParseFlags_RestartTimeInput_CarriesItsLimits()
    {
        var config = CliParser.Parse(RestartArgs(
            "--design", "Modern", "--input-min-lead-minutes", "30", "--input-max-days", "3", "--input-default-hour", "7"));

        Assert.Equal(InputKind.RestartTime, config.Input!.Kind);
        Assert.Equal(30, config.Input.MinLeadMinutes);
        Assert.Equal(3, config.Input.MaxDays);
        Assert.Equal(7, config.Input.DefaultHour);
    }

    [Fact]
    public void ParseFlags_RestartTimeInput_DefaultsToTheScriptLimits()
    {
        var input = CliParser.Parse(RestartArgs("--design", "Modern")).Input!;

        Assert.Equal(15, input.MinLeadMinutes);
        Assert.Equal(7, input.MaxDays);
        Assert.Equal(20, input.DefaultHour);
    }

    [Fact]
    public void ParseFlags_RestartTimeInput_NeedsModernAndSaneLimits()
    {
        Assert.Throws<ArgumentException>(() => CliParser.Parse(RestartArgs()));                       // Classic
        Assert.Throws<ArgumentException>(() => CliParser.Parse(RestartArgs("--design", "Modern", "--input-max-days", "0")));
        Assert.Throws<ArgumentException>(() => CliParser.Parse(RestartArgs("--design", "Modern", "--input-default-hour", "24")));
        Assert.Throws<ArgumentException>(() => CliParser.Parse(RestartArgs("--design", "Modern", "--input-multiline")));
    }

    [Fact]
    public void ParseFlags_RestartTimeInput_LabelDefaultsToRestartTimeButCanBeSet()
    {
        var plain = new[] { "--type", "Question", "--title", "T", "--message", "M", "--modal", "--design", "Modern", "--input-kind", "restarttime" };
        Assert.Equal("Restart time", CliParser.Parse(plain).Input!.Label);
        Assert.Equal("When?", CliParser.Parse(plain.Concat(new[] { "--input-label", "When?" }).ToArray()).Input!.Label);
        Assert.Equal("Response", CliParser.Parse(new[] { "--type", "Question", "--title", "T", "--message", "M", "--modal", "--input-required" }).Input!.Label);
    }
}
