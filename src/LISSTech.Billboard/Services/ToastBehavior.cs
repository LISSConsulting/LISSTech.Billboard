using System;
using System.Collections.Generic;
using System.Globalization;
using LISSTech.Billboard.Models;

namespace LISSTech.Billboard.Services;

/// <summary>
/// Pure (UI-free) decisions behind the toast options: validation, countdown text,
/// topmost scheduling, foreground release, and placement geometry.
/// </summary>
internal static class ToastBehavior
{
    public const string RemainingPlaceholder = "{remaining}";

    /// <summary>Topmost schedule derived from TopmostSeconds and TopmostFrom at show time.</summary>
    internal readonly struct TopmostPlan
    {
        public TopmostPlan(bool initialTopmost, TimeSpan? releaseAfter, TimeSpan? raiseAfter, bool raisedAtShow)
        {
            InitialTopmost = initialTopmost;
            RaisedAtShow = raisedAtShow;
            ReleaseAfter = releaseAfter;
            RaiseAfter = raiseAfter;
        }

        /// <summary>Topmost state when the toast is first shown.</summary>
        public bool InitialTopmost { get; }

        /// <summary>True when TopmostFrom had already passed at show time.</summary>
        public bool RaisedAtShow { get; }

        /// <summary>Delay after which topmost is dropped, or null for never.</summary>
        public TimeSpan? ReleaseAfter { get; }

        /// <summary>Delay after which topmost is set again, or null for never.</summary>
        public TimeSpan? RaiseAfter { get; }
    }

    public static void ValidateToastOptions(BillboardConfig config)
    {
        if (config.Width < BillboardConfig.MinToastWidth || config.Width > BillboardConfig.MaxToastWidth)
            throw new ArgumentOutOfRangeException(
                nameof(config),
                $"Width must be between {BillboardConfig.MinToastWidth} and {BillboardConfig.MaxToastWidth}.");
        if (config.TopmostSeconds < -1)
            throw new ArgumentOutOfRangeException(
                nameof(config),
                "TopmostSeconds must be -1 (until closed), 0 (never), or a positive number of seconds.");
    }

    public static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        // PowerShell hands over Unspecified values; they are wall-clock times on this machine.
        _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
    };

    /// <summary>Parses an ISO-8601 instant. A value without an offset is local time.</summary>
    public static DateTime ParseInstant(string value, string optionName)
    {
        if (!DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeLocal | DateTimeStyles.AllowWhiteSpaces,
                out var parsed))
            throw new ArgumentException(
                $"{optionName} must be an ISO-8601 date and time (for example 2026-12-18T09:55:00-05:00).");
        return parsed.UtcDateTime;
    }

    public static string FormatInstant(DateTime value) =>
        ToUtc(value).ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", CultureInfo.InvariantCulture);

    /// <summary>Formats a remaining duration as m:ss. Rounds up so 0:00 means the target was reached.</summary>
    public static string FormatRemaining(TimeSpan remaining)
    {
        if (remaining <= TimeSpan.Zero)
            return "0:00";
        var totalSeconds = (long)Math.Ceiling(remaining.TotalSeconds);
        return string.Format(
            CultureInfo.InvariantCulture,
            "{0}:{1:00}",
            totalSeconds / 60,
            totalSeconds % 60);
    }

    /// <summary>Share of the countdown still left (1 = just started, 0 = reached), for the ring.</summary>
    public static double RingFraction(TimeSpan remaining, TimeSpan total)
    {
        if (total <= TimeSpan.Zero)
            return 0;
        var fraction = remaining.TotalSeconds / total.TotalSeconds;
        return fraction < 0 ? 0 : fraction > 1 ? 1 : fraction;
    }

    public static string ApplyCountdown(string message, TimeSpan remaining) =>
        message.Replace(RemainingPlaceholder, FormatRemaining(remaining));

    public static TopmostPlan PlanTopmost(int topmostSeconds, DateTime? topmostFrom, DateTime nowUtc)
    {
        TimeSpan? raise = null;
        if (topmostFrom.HasValue)
        {
            var delay = ToUtc(topmostFrom.Value) - nowUtc;
            raise = delay > TimeSpan.Zero ? delay : TimeSpan.Zero;
        }

        var initial = topmostSeconds != 0 || raise == TimeSpan.Zero;

        // A pending raise supersedes a release that would only fire after it.
        TimeSpan? release = null;
        if (topmostSeconds > 0 && raise != TimeSpan.Zero)
        {
            var window = TimeSpan.FromSeconds(topmostSeconds);
            if (raise == null || window < raise.Value)
                release = window;
        }

        var raisedAtShow = raise == TimeSpan.Zero;
        return new TopmostPlan(initial, release, raisedAtShow ? null : raise, raisedAtShow);
    }

    /// <summary>
    /// A foreground change releases topmost only for another process, and only until the
    /// TopmostFrom raise has fired (the raise exists to regain attention).
    /// </summary>
    public static bool ShouldReleaseOnForeground(
        bool releaseOnForeground, bool raised, uint foregroundProcessId, uint ownProcessId) =>
        releaseOnForeground && !raised && foregroundProcessId != 0 && foregroundProcessId != ownProcessId;

    /// <summary>
    /// Compact button rows. All buttons share one row when they fit; otherwise the primary button
    /// gets its own full-width row and the others pack left to right below it.
    /// </summary>
    public static IReadOnlyList<int[]> PlanCompactRows(
        IReadOnlyList<double> widths, int primaryIndex, double available, double gap)
    {
        var rows = new List<int[]>();
        var count = widths.Count;
        if (count == 0)
            return rows;

        double total = gap * (count - 1);
        foreach (var width in widths)
            total += width;
        if (total <= available)
        {
            var all = new int[count];
            for (var i = 0; i < count; i++)
                all[i] = i;
            rows.Add(all);
            return rows;
        }

        var hasPrimary = primaryIndex >= 0 && primaryIndex < count;
        if (hasPrimary)
            rows.Add(new[] { primaryIndex });

        var current = new List<int>();
        double used = 0;
        for (var i = 0; i < count; i++)
        {
            if (hasPrimary && i == primaryIndex)
                continue;
            var needed = current.Count == 0 ? widths[i] : used + gap + widths[i];
            if (current.Count > 0 && needed > available)
            {
                rows.Add(current.ToArray());
                current.Clear();
                needed = widths[i];
            }
            current.Add(i);
            used = needed;
        }
        if (current.Count > 0)
            rows.Add(current.ToArray());
        return rows;
    }

    /// <summary>Bottom-right anchored position inside a work area, in one consistent unit.</summary>
    public static (double Left, double Top) BottomRight(
        double workRight, double workBottom, double width, double height, double margin) =>
        (workRight - width - margin, workBottom - height - margin);
}
