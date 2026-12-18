using System;
using System.Text.RegularExpressions;
using LISSTech.Billboard.Services;
using Xunit;

namespace LISSTech.Billboard.Tests;

public class RestartTimeParserTests
{
    // Friday 2026-12-18, 10:11 AM, local time
    private static readonly DateTime Now = new(2026, 12, 18, 10, 11, 0);

    private static DateTime Ok(string text)
    {
        var result = RestartTimeParser.Parse(text, Now);
        Assert.True(result.Ok, $"'{text}' was rejected: {result.Error}");
        return result.When;
    }

    [Theory]
    [InlineData("next tue 3:00pm", "2026-12-22 15:00")]
    [InlineData("Sunday 8:00am", "2026-12-20 08:00")]
    [InlineData("sun 8am", "2026-12-20 08:00")]
    [InlineData("Fri 9pm", "2026-12-18 21:00")]
    [InlineData("friday 9am", "2026-12-25 09:00")]        // today's name, time already passed: +7 days
    [InlineData("next friday 9am", "2026-12-25 09:00")]
    [InlineData("tuesday at 3:00 PM", "2026-12-22 15:00")]
    [InlineData("8:00 PM", "2026-12-18 20:00")]
    [InlineData("tomorrow 7:30 AM", "2026-12-19 07:30")]
    [InlineData("tonight 9 PM", "2026-12-18 21:00")]
    [InlineData("in 30 minutes", "2026-12-18 10:41")]
    [InlineData("in 2 hours", "2026-12-18 12:11")]
    [InlineData("Saturday, 2pm", "2026-12-19 14:00")]
    [InlineData("this saturday 6:15 pm", "2026-12-19 18:15")]
    [InlineData("Mon at 1:30pm", "2026-12-21 13:30")]
    [InlineData("wed 20:30", "2026-12-23 20:30")]
    [InlineData("9:00 AM", "2026-12-19 09:00")]            // a bare time that has passed rolls to tomorrow
    [InlineData("today 8 pm", "2026-12-18 20:00")]
    public void Parse_AcceptsTheSameInputAsTheScript(string text, string expected)
    {
        Assert.Equal(DateTime.ParseExact(expected, "yyyy-MM-dd HH:mm", null), Ok(text));
    }

    [Theory]
    [InlineData("garbage")]
    [InlineData("month 3pm")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("25:99")]
    public void Parse_RejectsWhatItCannotRead(string text)
    {
        var result = RestartTimeParser.Parse(text, Now);
        Assert.False(result.Ok);
        Assert.NotEmpty(result.Error);
    }

    [Fact]
    public void Parse_EmptyInputAsksForADayAndTime()
    {
        Assert.Equal("Please type a day and time.", RestartTimeParser.Parse("  ", Now).Error);
    }

    [Fact]
    public void Parse_UnreadableInputNamesTheTextAndSuggestsFormats()
    {
        var error = RestartTimeParser.Parse("garbage", Now).Error;
        Assert.Equal("We couldn't read \"garbage\". Try 8:00 PM, tomorrow 7:30 AM or Sunday 9 AM.", error);
    }

    [Fact]
    public void Parse_UnreadableInputIsTrimmedAndShortenedInTheMessage()
    {
        // surrounding spaces never reach the message
        Assert.Contains("\"second tue\"", RestartTimeParser.Parse("  second tue  ", Now).Error);

        // a long entry is cut to about 30 characters with an ellipsis
        var error = RestartTimeParser.Parse(new string('x', 80), Now).Error;
        Assert.Contains("\"" + new string('x', 30) + "\u2026\"", error);
        Assert.True(error.Length < 100);
    }

    [Theory]
    [InlineData("in 5 minutes")]
    [InlineData("today 10:20 AM")]      // 10:20 is before 10:26
    [InlineData("tonight 10:25 AM")]
    public void Parse_RequiresTheMinimumLead(string text)
    {
        var result = RestartTimeParser.Parse(text, Now);
        Assert.False(result.Ok);
        Assert.Contains("at least 15 minutes from now", result.Error);
        Assert.Contains("after 10:26 AM", result.Error);
    }

    [Fact]
    public void Parse_MinimumLeadIsInclusive()
    {
        Assert.Equal(new DateTime(2026, 12, 18, 10, 26, 0), Ok("today 10:26 AM"));
    }

    [Fact]
    public void Parse_HonoursACustomLead()
    {
        var result = RestartTimeParser.Parse("in 20 minutes", Now, minLeadMinutes: 30);
        Assert.False(result.Ok);
        Assert.Contains("at least 30 minutes from now", result.Error);
    }

    // The window runs to the end of the 7th day (the day after today + 7 starts at midnight): both sides.
    [Theory]
    [InlineData("next friday 9am")]
    [InlineData("next friday 1:33pm")]        // the live-demo case: typed on a Friday afternoon
    [InlineData("next friday 11:59pm")]       // last minute of the 7th day
    [InlineData("in 168 hours")]              // 7 days exactly
    [InlineData("in 181 hours")]              // 2026-12-25 23:11
    public void Parse_AcceptsUntilTheEndOfTheSeventhDay(string text)
    {
        Ok(text);
    }

    [Theory]
    [InlineData("in 182 hours")]              // 2026-12-26 00:11, the 8th day
    [InlineData("in 190 hours")]
    [InlineData("in 200 hours")]
    [InlineData("in 999 hours")]
    public void Parse_RejectsFromTheStartOfTheEighthDay(string text)
    {
        var result = RestartTimeParser.Parse(text, Now);
        Assert.False(result.Ok);
        Assert.Equal("Please choose a time within the next 7 days.", result.Error);
    }

    [Fact]
    public void Parse_HonoursACustomWindow()
    {
        Assert.False(RestartTimeParser.Parse("in 90 hours", Now, maxDays: 3).Ok);   // 12-22 04:11
        Assert.True(RestartTimeParser.Parse("in 81 hours", Now, maxDays: 3).Ok);    // 12-21 19:11
    }

    [Theory]
    [InlineData("2026-12-18 15:14", "at 3:14\u00A0PM")]
    [InlineData("2026-12-19 07:30", "tomorrow at 7:30\u00A0AM")]
    [InlineData("2026-12-21 15:14", "on Monday, Dec 21 at 3:14\u00A0PM")]
    [InlineData("2026-12-18 00:05", "at 12:05\u00A0AM")]
    public void FormatWhen_MatchesTheScriptWording(string when, string expected)
    {
        Assert.Equal(expected, RestartTimeParser.FormatWhen(DateTime.ParseExact(when, "yyyy-MM-dd HH:mm", null), Now));
    }

    [Theory]
    [InlineData("2026-12-18 10:11", 20, "Today 8:00 PM")]
    [InlineData("2026-12-18 19:30", 20, "Tomorrow 8:00 PM")]   // within the hour: tomorrow
    [InlineData("2026-12-18 18:59", 20, "Today 8:00 PM")]
    [InlineData("2026-12-18 10:11", 7, "Tomorrow 7:00 AM")]
    public void SuggestText_MatchesTheScript(string now, int hour, string expected)
    {
        Assert.Equal(expected, RestartTimeParser.SuggestText(DateTime.ParseExact(now, "yyyy-MM-dd HH:mm", null), hour));
    }

    [Fact]
    public void ToIsoLocal_IsIso8601WithTheLocalOffset()
    {
        var iso = RestartTimeParser.ToIsoLocal(new DateTime(2026, 12, 21, 15, 14, 0));
        Assert.Matches(new Regex(@"^2026-12-21T15:14:00[+-]\d{2}:\d{2}$"), iso);
        Assert.Equal(new DateTime(2026, 12, 21, 15, 14, 0), DateTimeOffset.Parse(iso).LocalDateTime);
    }
}
