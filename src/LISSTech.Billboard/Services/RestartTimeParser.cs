using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LISSTech.Billboard.Services;

/// <summary>Outcome of parsing what the user typed as a restart time.</summary>
public readonly struct RestartTimeResult
{
    private RestartTimeResult(bool ok, DateTime when, string error)
    {
        Ok = ok;
        When = when;
        Error = error;
    }

    public bool Ok { get; }
    public DateTime When { get; }
    public string Error { get; }

    public static RestartTimeResult Success(DateTime when) => new(true, when, "");
    public static RestartTimeResult Fail(string error) => new(false, default, error);
}

/// <summary>
/// Free-text restart times: "in 30 minutes", "tonight 9 PM", "tomorrow 7:30 AM", "next tue 3:00pm",
/// "Saturday, 2pm", "8:00 PM", "Dec 25 3pm". Local time, invariant culture (en-US for the free-form
/// fallback). A port of the maintenance-restart script's parser, so both accept exactly the same input.
/// </summary>
public static class RestartTimeParser
{
    public const int DefaultMinLeadMinutes = 15;
    public const int DefaultMaxDays = 7;
    public const int DefaultHour = 20;

    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");
    private static readonly string[] TimeFormats =
        { "h:mm tt", "h:mmtt", "h tt", "htt", "H:mm", "HH:mm", "h:mm:ss tt", "HH:mm:ss" };
    private static readonly string[] DayNames = { "sun", "mon", "tue", "wed", "thu", "fri", "sat" };

    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex Relative = new Regex(@"^in\s+(\d{1,3})\s*(minutes?|mins?|m|hours?|hrs?|h)$", Options);
    private static readonly Regex Tomorrow = new Regex(@"\btomorrow\b", Options);
    private static readonly Regex Today = new Regex(@"\b(today|tonight)\b", Options);
    private static readonly Regex Weekday = new Regex(
        @"\b(?:(next|this)\s+)?(sun(?:day)?|mon(?:day)?|tue(?:s(?:day)?)?|wed(?:nesday)?|thu(?:r(?:s(?:day)?)?)?|fri(?:day)?|sat(?:urday)?)\.?(?=[\s,@]|$)",
        Options);
    private static readonly Regex Separators = new Regex(@"[,@]", Options);
    private static readonly Regex At = new Regex(@"\bat\b", Options);
    private static readonly Regex Spaces = new Regex(@"\s+", Options);

    public static RestartTimeResult Parse(
        string? text, DateTime now, int minLeadMinutes = DefaultMinLeadMinutes, int maxDays = DefaultMaxDays)
    {
        var t = text == null ? "" : text.Trim().ToLowerInvariant();
        if (t.Length == 0)
            return RestartTimeResult.Fail("Please type a day and time.");

        DateTime when;
        var relative = Relative.Match(t);
        if (relative.Success)
        {
            var n = int.Parse(relative.Groups[1].Value, Invariant);
            when = relative.Groups[2].Value.StartsWith("h", StringComparison.Ordinal) ? now.AddHours(n) : now.AddMinutes(n);
        }
        else
        {
            int? offset = null;
            if (Tomorrow.IsMatch(t))
            {
                offset = 1;
                t = Tomorrow.Replace(t, " ");
            }
            else if (Today.IsMatch(t))
            {
                offset = 0;
                t = Today.Replace(t, " ");
            }
            else
            {
                var day = Weekday.Match(t);
                if (day.Success)
                {
                    // "sunday 8am", "next tue 3:00pm", "Fri at 9": the next such day; today's name means today
                    // unless "next" or the time has passed.
                    var dow = Array.IndexOf(DayNames, day.Groups[2].Value.Substring(0, 3));
                    offset = ((dow - (int)now.DayOfWeek) % 7 + 7) % 7;
                    if (offset == 0 && string.Equals(day.Groups[1].Value, "next", StringComparison.OrdinalIgnoreCase))
                        offset = 7;
                    t = t.Remove(day.Index, day.Length);
                }
            }

            t = Spaces.Replace(At.Replace(Separators.Replace(t, " "), " "), " ").Trim();

            var earliest = now.AddMinutes(minLeadMinutes);
            if (DateTime.TryParseExact(t, TimeFormats, Invariant, DateTimeStyles.AllowWhiteSpaces, out var time))
            {
                var baseDay = now.Date;
                if (offset.HasValue)
                    baseDay = baseDay.AddDays(offset.Value);
                when = baseDay + time.TimeOfDay;
                if (when < earliest)
                {
                    if (!offset.HasValue)
                        when = when.AddDays(1);
                    else if (offset == 0 && !Today.IsMatch(text ?? ""))
                        when = when.AddDays(7);
                }
            }
            else
            {
                if (!DateTime.TryParse(t, EnUs, DateTimeStyles.AllowWhiteSpaces, out var parsed))
                    return RestartTimeResult.Fail(
                        $"We couldn't read \"{Shorten(text)}\". Try 8:00 PM, tomorrow 7:30 AM or Sunday 9 AM.");
                when = offset.HasValue ? now.Date.AddDays(offset.Value) + parsed.TimeOfDay : parsed;
            }
        }

        var min = now.AddMinutes(minLeadMinutes);
        if (when < min)
            return RestartTimeResult.Fail(
                $"Please choose a time at least {minLeadMinutes} minutes from now (after {min.ToString("h:mm tt", Invariant)}).");
        // The window runs to the end of the last day: "next <today's weekday> <any time>" is the 7th day.
        if (when >= now.Date.AddDays(maxDays + 1))
            return RestartTimeResult.Fail($"Please choose a time within the next {maxDays} days.");
        return RestartTimeResult.Success(when);
    }

    // What the user typed, trimmed and cut to about 30 characters, so a message never runs the full width.
    private static string Shorten(string? text)
    {
        var shown = (text ?? "").Trim();
        return shown.Length <= 30 ? shown : shown.Substring(0, 30).TrimEnd() + "\u2026";
    }

    /// <summary>"8:00 PM" with a no-break space so a line never wraps between the time and AM/PM.</summary>
    public static string FormatClock(DateTime when) => when.ToString("h:mm tt", Invariant).Replace(' ', '\u00A0');

    /// <summary>"at 8:00 PM" today, "tomorrow at 8:00 PM", otherwise "on Friday, Dec 19 at 8:00 PM".</summary>
    public static string FormatWhen(DateTime when, DateTime now)
    {
        var time = FormatClock(when);
        if (when.Date == now.Date)
            return "at " + time;
        if (when.Date == now.Date.AddDays(1))
            return "tomorrow at " + time;
        return "on " + when.ToString("dddd, MMM d", Invariant) + " at " + time;
    }

    /// <summary>The suggested default: today at the default hour, tomorrow when that is within the hour.</summary>
    public static string SuggestText(DateTime now, int defaultHour = DefaultHour)
    {
        var candidate = now.Date.AddHours(defaultHour);
        if (candidate < now.AddMinutes(60))
            candidate = candidate.AddDays(1);
        var label = candidate.Date == now.Date ? "Today" : "Tomorrow";
        return label + " " + candidate.ToString("h:mm tt", Invariant);
    }

    /// <summary>ISO 8601 with the local offset, e.g. 2026-12-21T15:14:00-05:00.</summary>
    public static string ToIsoLocal(DateTime when) =>
        DateTime.SpecifyKind(when, DateTimeKind.Local).ToString("yyyy-MM-dd'T'HH:mm:sszzz", Invariant);
}
