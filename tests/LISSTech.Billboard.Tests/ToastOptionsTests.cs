using System;
using System.IO;
using LISSTech.Billboard.Models;
using LISSTech.Billboard.Services;
using Xunit;

namespace LISSTech.Billboard.Tests;

public class ToastOptionsParsingTests
{
    private static readonly string[] Base = { "--type", "info", "--title", "T", "--message", "M" };

    private static string[] With(params string[] extra)
    {
        var all = new string[Base.Length + extra.Length];
        Base.CopyTo(all, 0);
        extra.CopyTo(all, Base.Length);
        return all;
    }

    [Fact]
    public void Defaults_MatchOriginalToastBehaviour()
    {
        var config = CliParser.Parse(Base);

        Assert.Equal(ToastButtonLayout.Stacked, config.ButtonLayout);
        Assert.Equal(BillboardDesign.Classic, config.Design);
        Assert.Null(config.TitleAside);
        Assert.Null(config.Hint);
        Assert.Null(config.Note);
        Assert.False(config.CountdownRing);
        Assert.Null(config.HeaderLabel);
        Assert.Null(config.FooterText);
        Assert.False(config.BrandBadge);
        Assert.Null(config.AppIconPath);
        Assert.Equal(420, config.Width);
        Assert.False(config.ShowInTaskbar);
        Assert.False(config.FlashTaskbar);
        Assert.Equal(-1, config.TopmostSeconds);
        Assert.False(config.ReleaseTopmostOnForeground);
        Assert.Equal(ToastMonitor.Primary, config.Monitor);
        Assert.Null(config.CountdownTo);
        Assert.Null(config.TopmostFrom);
    }

    [Fact]
    public void Flags_AllToastOptions_Parse()
    {
        var config = CliParser.Parse(With(
            "--width", "380",
            "--show-in-taskbar",
            "--flash-taskbar",
            "--topmost-seconds", "30",
            "--release-topmost-on-foreground",
            "--monitor", "foreground",
            "--countdown-to", "2026-12-18T09:55:00-05:00",
            "--topmost-from", "2026-12-18T09:53:00-05:00"));

        Assert.Equal(380, config.Width);
        Assert.True(config.ShowInTaskbar);
        Assert.True(config.FlashTaskbar);
        Assert.Equal(30, config.TopmostSeconds);
        Assert.True(config.ReleaseTopmostOnForeground);
        Assert.Equal(ToastMonitor.Foreground, config.Monitor);
        Assert.Equal(new DateTime(2026, 12, 18, 14, 55, 0, DateTimeKind.Utc), config.CountdownTo);
        Assert.Equal(new DateTime(2026, 12, 18, 14, 53, 0, DateTimeKind.Utc), config.TopmostFrom);
    }

    [Fact]
    public void Flags_HeaderOptions_Parse()
    {
        var config = CliParser.Parse(With(
            "--header-label", "LISS Technologies",
            "--footer-text", "LISS Technologies support: helpdesk@lissconsulting.com \u00b7 +1 844 454 7743",
            "--brand-badge",
            "--app-icon", @"C:\ProgramData\LISS\icon.ico"));

        Assert.Equal("LISS Technologies", config.HeaderLabel);
        Assert.Equal("LISS Technologies support: helpdesk@lissconsulting.com \u00b7 +1 844 454 7743", config.FooterText);
        Assert.True(config.BrandBadge);
        Assert.Equal(@"C:\ProgramData\LISS\icon.ico", config.AppIconPath);
    }

    [Fact]
    public void Json_HeaderOptions_Parse()
    {
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(
            """{"type":"info","title":"T","message":"M","HeaderLabel":"LISS Technologies","footerText":"Call us","brandBadge":true,"AppIconPath":"x.ico"}"""));

        Assert.Equal("LISS Technologies", config.HeaderLabel);
        Assert.Equal("Call us", config.FooterText);
        Assert.True(config.BrandBadge);
        Assert.Equal("x.ico", config.AppIconPath);
    }

    [Theory]
    [InlineData("-1", -1)]
    [InlineData("0", 0)]
    [InlineData("90", 90)]
    public void TopmostSeconds_AcceptsMinusOneZeroAndPositive(string value, int expected)
    {
        var config = CliParser.Parse(With("--topmost-seconds", value));
        Assert.Equal(expected, config.TopmostSeconds);
    }

    [Fact]
    public void Json_AcceptsPascalAndCamelCase()
    {
        var pascal = CliParser.Parse(new[] { "--json" }, new StringReader(
            """
            {"Type":"info","Title":"T","Message":"M","Width":500,"ShowInTaskbar":true,
             "FlashTaskbar":true,"TopmostSeconds":0,"ReleaseTopmostOnForeground":true,
             "Monitor":"Foreground","CountdownTo":"2026-12-18T14:55:00Z","TopmostFrom":"2026-12-18T14:53:00Z"}
            """));
        var camel = CliParser.Parse(new[] { "--json" }, new StringReader(
            """
            {"type":"info","title":"T","message":"M","width":500,"showInTaskbar":true,
             "flashTaskbar":true,"topmostSeconds":0,"releaseTopmostOnForeground":true,
             "monitor":"foreground","countdownTo":"2026-12-18T14:55:00Z","topmostFrom":"2026-12-18T14:53:00Z"}
            """));

        foreach (var config in new[] { pascal, camel })
        {
            Assert.Equal(500, config.Width);
            Assert.True(config.ShowInTaskbar);
            Assert.True(config.FlashTaskbar);
            Assert.Equal(0, config.TopmostSeconds);
            Assert.True(config.ReleaseTopmostOnForeground);
            Assert.Equal(ToastMonitor.Foreground, config.Monitor);
            Assert.Equal(new DateTime(2026, 12, 18, 14, 55, 0, DateTimeKind.Utc), config.CountdownTo);
            Assert.Equal(new DateTime(2026, 12, 18, 14, 53, 0, DateTimeKind.Utc), config.TopmostFrom);
        }
    }

    [Fact]
    public void Flags_OverrideJson()
    {
        var config = CliParser.Parse(
            new[] { "--json", "--width", "300" },
            new StringReader("""{"type":"info","title":"T","message":"M","Width":500,"TopmostSeconds":5}"""));

        Assert.Equal(300, config.Width);
        Assert.Equal(5, config.TopmostSeconds);
    }

    [Theory]
    [InlineData("--width", "239")]
    [InlineData("--width", "1201")]
    [InlineData("--width", "wide")]
    [InlineData("--topmost-seconds", "-2")]
    [InlineData("--topmost-seconds", "soon")]
    [InlineData("--monitor", "secondary")]
    [InlineData("--countdown-to", "tomorrow-ish")]
    [InlineData("--topmost-from", "25:99")]
    public void InvalidToastOptions_AreRejected(string flag, string value)
    {
        Assert.ThrowsAny<ArgumentException>(() => CliParser.Parse(With(flag, value)));
    }

    [Fact]
    public void ToastOptions_OnModal_AreAcceptedAndIgnoredByParser()
    {
        var config = CliParser.Parse(With("--modal", "--width", "300", "--flash-taskbar"));
        Assert.True(config.Modal);
        Assert.Equal(300, config.Width);
    }

    [Fact]
    public void Instant_WithoutOffset_IsLocalTime()
    {
        var parsed = ToastBehavior.ParseInstant("2026-12-18T09:55:00", "--countdown-to");
        var expected = new DateTime(2026, 12, 18, 9, 55, 0, DateTimeKind.Local).ToUniversalTime();
        Assert.Equal(expected, parsed);
        Assert.Equal(DateTimeKind.Utc, parsed.Kind);
    }

    [Theory]
    [InlineData(DateTimeKind.Utc)]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Instant_FormatThenParse_PreservesTheInstant(DateTimeKind kind)
    {
        var original = new DateTime(2026, 12, 18, 9, 55, 7, 250, kind);
        var roundTripped = ToastBehavior.ParseInstant(ToastBehavior.FormatInstant(original), "x");
        Assert.Equal(ToastBehavior.ToUtc(original), roundTripped);
    }

    [Fact]
    public void Validate_RejectsConfigsBuiltWithoutTheParser()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ToastBehavior.ValidateToastOptions(new BillboardConfig { Width = 100 }));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ToastBehavior.ValidateToastOptions(new BillboardConfig { TopmostSeconds = -5 }));
        ToastBehavior.ValidateToastOptions(new BillboardConfig());
    }
}

public class CountdownFormattingTests
{
    [Theory]
    [InlineData(-5, "0:00")]
    [InlineData(0, "0:00")]
    [InlineData(0.2, "0:01")]
    [InlineData(1, "0:01")]
    [InlineData(1.01, "0:02")]
    [InlineData(59, "0:59")]
    [InlineData(59.1, "1:00")]
    [InlineData(60, "1:00")]
    [InlineData(119.9, "2:00")]
    [InlineData(125, "2:05")]
    [InlineData(600, "10:00")]
    [InlineData(3600, "60:00")]
    public void FormatRemaining_RendersMinutesAndSecondsRoundingUp(double seconds, string expected)
    {
        Assert.Equal(expected, ToastBehavior.FormatRemaining(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void ApplyCountdown_ReplacesEveryPlaceholder()
    {
        var text = ToastBehavior.ApplyCountdown(
            "Restarting in **{remaining}**. {remaining} left.", TimeSpan.FromSeconds(125));
        Assert.Equal("Restarting in **2:05**. 2:05 left.", text);
    }

    [Fact]
    public void ApplyCountdown_WithoutPlaceholder_LeavesMessageUntouched()
    {
        Assert.Equal("No timer here.", ToastBehavior.ApplyCountdown("No timer here.", TimeSpan.FromSeconds(5)));
    }
}

public class TopmostPlanTests
{
    private static readonly DateTime Now = new(2026, 12, 18, 14, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Default_IsTopmostUntilClosed()
    {
        var plan = ToastBehavior.PlanTopmost(-1, null, Now);
        Assert.True(plan.InitialTopmost);
        Assert.Null(plan.ReleaseAfter);
        Assert.Null(plan.RaiseAfter);
        Assert.False(plan.RaisedAtShow);
    }

    [Fact]
    public void Zero_IsNeverTopmost()
    {
        var plan = ToastBehavior.PlanTopmost(0, null, Now);
        Assert.False(plan.InitialTopmost);
        Assert.Null(plan.ReleaseAfter);
        Assert.Null(plan.RaiseAfter);
    }

    [Fact]
    public void Positive_ReleasesAfterThatManySeconds()
    {
        var plan = ToastBehavior.PlanTopmost(30, null, Now);
        Assert.True(plan.InitialTopmost);
        Assert.Equal(TimeSpan.FromSeconds(30), plan.ReleaseAfter);
    }

    [Fact]
    public void FutureTopmostFrom_WithNeverTopmost_RaisesLater()
    {
        var plan = ToastBehavior.PlanTopmost(0, Now.AddMinutes(8), Now);
        Assert.False(plan.InitialTopmost);
        Assert.Equal(TimeSpan.FromMinutes(8), plan.RaiseAfter);
        Assert.Null(plan.ReleaseAfter);
        Assert.False(plan.RaisedAtShow);
    }

    [Fact]
    public void Release_BeforeRaise_IsKept()
    {
        var plan = ToastBehavior.PlanTopmost(30, Now.AddMinutes(8), Now);
        Assert.True(plan.InitialTopmost);
        Assert.Equal(TimeSpan.FromSeconds(30), plan.ReleaseAfter);
        Assert.Equal(TimeSpan.FromMinutes(8), plan.RaiseAfter);
    }

    [Fact]
    public void Release_AfterRaise_IsSuperseded()
    {
        var plan = ToastBehavior.PlanTopmost(600, Now.AddMinutes(2), Now);
        Assert.Null(plan.ReleaseAfter);
        Assert.Equal(TimeSpan.FromMinutes(2), plan.RaiseAfter);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    [InlineData(-1)]
    public void PastTopmostFrom_IsTopmostImmediatelyWithNoTimers(int topmostSeconds)
    {
        var plan = ToastBehavior.PlanTopmost(topmostSeconds, Now.AddSeconds(-1), Now);
        Assert.True(plan.InitialTopmost);
        Assert.True(plan.RaisedAtShow);
        Assert.Null(plan.RaiseAfter);
        Assert.Null(plan.ReleaseAfter);
    }

    [Fact]
    public void TopmostFrom_UnspecifiedKind_IsLocalTime()
    {
        var local = new DateTime(2026, 12, 18, 9, 0, 0, DateTimeKind.Unspecified);
        var now = ToastBehavior.ToUtc(local).AddMinutes(-5);
        Assert.Equal(TimeSpan.FromMinutes(5), ToastBehavior.PlanTopmost(0, local, now).RaiseAfter);
    }

    [Theory]
    [InlineData(true, false, 200u, 100u, true)]   // another process takes the foreground
    [InlineData(true, false, 100u, 100u, false)]  // our own process
    [InlineData(true, false, 0u, 100u, false)]    // no owning process (transition)
    [InlineData(false, false, 200u, 100u, false)] // feature off
    [InlineData(true, true, 200u, 100u, false)]   // after the TopmostFrom raise
    public void ShouldReleaseOnForeground_DecidesPerProcessAndRaiseState(
        bool enabled, bool raised, uint foreground, uint own, bool expected)
    {
        Assert.Equal(expected, ToastBehavior.ShouldReleaseOnForeground(enabled, raised, foreground, own));
    }

    [Fact]
    public void BottomRight_AnchorsInsideWorkAreaWithMargin()
    {
        var (left, top) = ToastBehavior.BottomRight(3840, 1040, 380, 200, 16);
        Assert.Equal(3444, left);
        Assert.Equal(824, top);
    }
}

public class WindowTitleTests
{
    [Fact]
    public void WindowTitle_UsesLissBrandByDefault()
    {
        var config = new BillboardConfig { Title = "Restart" };
        Assert.Equal("LISS Technologies \u2013 Restart", Helpers.AppIdentity.WindowTitle(config));
    }

    [Fact]
    public void WindowTitle_UsesBrandingNameWhenProvided()
    {
        var config = new BillboardConfig
        {
            Title = "Restart",
            Branding = new BrandingConfig { Name = "Contoso IT" }
        };
        Assert.Equal("Contoso IT \u2013 Restart", Helpers.AppIdentity.WindowTitle(config));
    }
}

public class ButtonLayoutTests
{
    private static readonly string[] Base = { "--type", "question", "--title", "T", "--message", "M" };

    [Theory]
    [InlineData("compact", ToastButtonLayout.Compact)]
    [InlineData("Stacked", ToastButtonLayout.Stacked)]
    public void Flag_ParsesLayout(string value, ToastButtonLayout expected)
    {
        var args = new string[Base.Length + 2];
        Base.CopyTo(args, 0);
        args[Base.Length] = "--button-layout";
        args[Base.Length + 1] = value;
        Assert.Equal(expected, CliParser.Parse(args).ButtonLayout);
    }

    [Fact]
    public void Flag_RejectsUnknownLayout()
    {
        Assert.ThrowsAny<ArgumentException>(() => CliParser.Parse(new[]
        {
            "--type", "info", "--title", "T", "--message", "M", "--button-layout", "wide"
        }));
    }

    [Fact]
    public void Json_ParsesLayout()
    {
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(
            """{"type":"info","title":"T","message":"M","ButtonLayout":"Compact"}"""));
        Assert.Equal(ToastButtonLayout.Compact, config.ButtonLayout);
    }

    [Fact]
    public void Rows_AllFitInOneRow()
    {
        var rows = ToastBehavior.PlanCompactRows(new[] { 90.0, 80.0, 70.0 }, primaryIndex: 0, available: 300, gap: 8);
        Assert.Single(rows);
        Assert.Equal(new[] { 0, 1, 2 }, rows[0]);
    }

    [Fact]
    public void Rows_PrimaryFullWidthThenSecondariesSideBySide()
    {
        // 3 buttons of ~130 px on a 312 px row: 130*3 + 16 > 312.
        var rows = ToastBehavior.PlanCompactRows(new[] { 130.0, 130.0, 130.0 }, primaryIndex: 0, available: 312, gap: 8);
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { 0 }, rows[0]);
        Assert.Equal(new[] { 1, 2 }, rows[1]);
    }

    [Fact]
    public void Rows_PrimaryInTheMiddleStillLeadsItsOwnRow()
    {
        var rows = ToastBehavior.PlanCompactRows(new[] { 130.0, 130.0, 130.0 }, primaryIndex: 1, available: 312, gap: 8);
        Assert.Equal(new[] { 1 }, rows[0]);
        Assert.Equal(new[] { 0, 2 }, rows[1]);
    }

    [Fact]
    public void Rows_SecondariesWrapWhenTheyDoNotFitTogether()
    {
        var rows = ToastBehavior.PlanCompactRows(new[] { 200.0, 180.0, 180.0 }, primaryIndex: 0, available: 312, gap: 8);
        Assert.Equal(3, rows.Count);
        Assert.Equal(new[] { 0 }, rows[0]);
        Assert.Equal(new[] { 1 }, rows[1]);
        Assert.Equal(new[] { 2 }, rows[2]);
    }

    [Fact]
    public void Rows_WithoutPrimary_PackLeftToRight()
    {
        var rows = ToastBehavior.PlanCompactRows(new[] { 150.0, 150.0, 150.0 }, primaryIndex: -1, available: 312, gap: 8);
        Assert.Equal(2, rows.Count);
        Assert.Equal(new[] { 0, 1 }, rows[0]);
        Assert.Equal(new[] { 2 }, rows[1]);
    }

    [Fact]
    public void Rows_NoButtons_NoRows()
    {
        Assert.Empty(ToastBehavior.PlanCompactRows(Array.Empty<double>(), -1, 300, 8));
    }
}

public class ModernDesignTests
{
    private static readonly string[] Base = { "--type", "question", "--title", "T", "--message", "M" };

    private static string[] With(params string[] extra)
    {
        var all = new string[Base.Length + extra.Length];
        Base.CopyTo(all, 0);
        extra.CopyTo(all, Base.Length);
        return all;
    }

    [Fact]
    public void Flags_ParseModernOptions()
    {
        var config = CliParser.Parse(With(
            "--design", "modern",
            "--title-aside", "Reminder 2",
            "--hint", "Type a day and time.",
            "--note", "We'll give you a 10-minute heads-up.",
            "--countdown-ring"));

        Assert.Equal(BillboardDesign.Modern, config.Design);
        Assert.Equal("Reminder 2", config.TitleAside);
        Assert.Equal("Type a day and time.", config.Hint);
        Assert.Equal("We'll give you a 10-minute heads-up.", config.Note);
        Assert.True(config.CountdownRing);
    }

    [Fact]
    public void Json_ParsesModernOptions()
    {
        var config = CliParser.Parse(new[] { "--json" }, new StringReader(
            """{"type":"info","title":"T","message":"M","Design":"Modern","titleAside":"Reminder 2","Hint":"h","note":"n","CountdownRing":true}"""));

        Assert.Equal(BillboardDesign.Modern, config.Design);
        Assert.Equal("Reminder 2", config.TitleAside);
        Assert.Equal("h", config.Hint);
        Assert.Equal("n", config.Note);
        Assert.True(config.CountdownRing);
    }

    [Fact]
    public void Flag_RejectsUnknownDesign()
    {
        Assert.ThrowsAny<ArgumentException>(() => CliParser.Parse(With("--design", "fancy")));
    }

    [Fact]
    public void ButtonSpec_LinkStyleParses()
    {
        var config = CliParser.Parse(With("--buttons", "Restart in 10 minutes:in10:link;Choose a time:choose:ghost"));
        Assert.Equal(ButtonStyle.Link, config.Buttons[0].Style);
        Assert.Equal(ButtonStyle.Ghost, config.Buttons[1].Style);
    }

    [Theory]
    [InlineData(600, 600, 1.0)]
    [InlineData(300, 600, 0.5)]
    [InlineData(0, 600, 0.0)]
    [InlineData(-5, 600, 0.0)]
    [InlineData(700, 600, 1.0)]
    [InlineData(10, 0, 0.0)]
    public void RingFraction_ClampsToUnitInterval(double remaining, double total, double expected)
    {
        Assert.Equal(expected, ToastBehavior.RingFraction(TimeSpan.FromSeconds(remaining), TimeSpan.FromSeconds(total)), 6);
    }
}

public class TextFlowTests
{
    private const string N = "\u00A0";

    [Theory]
    [InlineData("Time to restart", "Time to" + N + "restart")]
    [InlineData("New updates wait until it's done.", "New updates wait until it's" + N + "done.")]
    [InlineData("Restart", "Restart")]
    [InlineData("see supercalifragilistic", "see supercalifragilistic")]      // last word longer than 12
    [InlineData("exactly twelve!", "exactly" + N + "twelve!")]
    [InlineData("ends with space ", "ends with" + N + "space ")]
    public void Apply_BindsTheLastTwoWordsWhenTheLastWordIsShort(string input, string expected)
    {
        Assert.Equal(expected, TextFlow.Apply(input));
    }

    [Theory]
    // A number and its unit never split; when they end the text, the word before them is bound too.
    [InlineData("check back in about 6 hours.", "check back in about" + N + "6" + N + "hours.")]
    [InlineData("in 10 minutes and 1 minute", "in 10" + N + "minutes and" + N + "1" + N + "minute")]
    [InlineData("Tonight at 8:00 PM or 9 am today", "Tonight at 8:00" + N + "PM or 9" + N + "am" + N + "today")]
    [InlineData("about 3 days later in 2 dayz", "about 3" + N + "days later in 2" + N + "dayz")]
    public void Apply_KeepsNumbersWithTheirUnit(string input, string expected)
    {
        Assert.Equal(expected, TextFlow.Apply(input));
    }

    [Fact]
    public void ApplyMarkdown_BindsEveryParagraphAndListItemButNotTheListMarker()
    {
        var input = "First paragraph is done.\n\nSecond one ends here.\nstill second para\n- Edge\n- two words";
        var expected = "First paragraph is" + N + "done.\n\nSecond one ends here.\nstill second" + N + "para\n- Edge\n- two" + N + "words";
        Assert.Equal(expected, TextFlow.ApplyMarkdown(input));
    }

    [Fact]
    public void ApplyMarkdown_EmphasisMarkersDoNotCountTowardsWordLength()
    {
        Assert.Equal("choose **Schedule" + N + "restart**.", TextFlow.ApplyMarkdown("choose **Schedule restart**."));
    }

    [Fact]
    public void ApplyMarkdown_PreservesCarriageReturns()
    {
        Assert.Equal("one" + N + "two\r\n\r\nthree" + N + "four\r", TextFlow.ApplyMarkdown("one two\r\n\r\nthree four\r"));
    }

    [Fact]
    public void Apply_HonoursHardLineBreaks_AndNeverBindsAcrossThem()
    {
        // two lines: the support text and the phone number
        var footer = "Questions? helpdesk@lissconsulting.com\n+1 844 454 7743";
        Assert.Equal("Questions? helpdesk@lissconsulting.com\n+1 844 454" + N + "7743", TextFlow.Apply(footer));

        // a one-word second line stays alone: "us" must not be glued to "now" across the newline
        Assert.Equal("Call" + N + "us\nnow", TextFlow.Apply("Call us\nnow"));
        Assert.Equal("Call" + N + "us\r\nnow" , TextFlow.Apply("Call us\r\nnow"));
    }

    [Fact]
    public void Apply_NullAndEmpty_AreSafe()
    {
        Assert.Equal("", TextFlow.Apply(null));
        Assert.Equal("", TextFlow.Apply(""));
        Assert.Equal("", TextFlow.ApplyMarkdown(null));
    }
}
