using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using LISSTech.Billboard.Models;

namespace LISSTech.Billboard.Services;

public static class CliParser
{
    private static T ParseEnum<T>(string value, string fieldName) where T : struct, Enum
    {
        if (!Enum.TryParse<T>(value, ignoreCase: true, out var result))
        {
            var valid = string.Join(", ", Enum.GetNames(typeof(T)).Select(n => n.ToLowerInvariant()));
            throw new ArgumentException($"Invalid {fieldName} '{value}'. Valid values are: {valid}.");
        }
        return result;
    }

    private static TimeSpan ParseDefer(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("Defer duration cannot be empty.");

        var span = value.Trim().ToLowerInvariant();
        if (span.EndsWith("m") && int.TryParse(span.Substring(0, span.Length - 1), out var minutes))
            return minutes > 0 ? TimeSpan.FromMinutes(minutes)
                : throw new ArgumentException($"Invalid defer duration '{value}'. Duration must be positive.");
        if (span.EndsWith("h") && int.TryParse(span.Substring(0, span.Length - 1), out var hours))
            return hours > 0 ? TimeSpan.FromHours(hours)
                : throw new ArgumentException($"Invalid defer duration '{value}'. Duration must be positive.");
        if (span.EndsWith("d") && int.TryParse(span.Substring(0, span.Length - 1), out var days))
            return days > 0 ? TimeSpan.FromDays(days)
                : throw new ArgumentException($"Invalid defer duration '{value}'. Duration must be positive.");

        throw new ArgumentException($"Invalid defer duration '{value}'. Use format: 30m, 1h, 4h, 1d, 7d.");
    }

    public static bool IsHelpRequested(string[] args)
    {
        if (args.Length == 0) return true;
        foreach (var arg in args)
        {
            if (arg is "--help" or "-h" or "-?" or "/?" or "help")
                return true;
        }
        return false;
    }

    public static string GetUsage()
    {
        return """
            Billboard — LISSTech notification system

            USAGE:
              Billboard.exe --type <type> --title <text> --message <text> [options]
              Billboard.exe --payload <base64>
              Billboard.exe --json < config.json

            REQUIRED:
              --type <type>        info, warn, alert, critical, question
              --title <text>       Heading text
              --message <text>     Body text (bold, italic, code, bullets, HTTPS links)

            OPTIONS:
              --timeout <seconds>  Auto-dismiss (default: 10s info/warn, 15s alert, 0 critical/question)
              --modal              Show as centered modal instead of bottom-right toast
              --theme <theme>      auto, light, dark, starrynight, waterlilies, greatwave
              --pipe <name>        Named pipe for IPC result (JSON)
              --buttons <spec>     Semicolon-separated: Label:value[:style][:defer=duration]
              --illustration <src> Built-in name, local path, or public HTTPS PNG/JPG/GIF
              --input-label <text> Add one text input to a modal
              --input-placeholder <text> Input hint shown while empty
              --input-default <text> Initial input value
              --input-required     Require a non-blank response
              --input-multiline    Use a multiline text input
              --input-max-length <n> Character limit (1-10000; default 1024)
              --input-kind <kind>  text (default) or restarttime: validates a day and time inline (modern; needs --modal)
              --input-min-lead-minutes <n> Earliest restart time, minutes from now (restarttime; default 15)
              --input-max-days <n> Latest restart time, days from now (restarttime; default 7)
              --input-default-hour <h> Hour (0-23) of the suggested time when no default is given (restarttime; default 20)
              --header-label <text> Header text replacing the type label (e.g. "LISS Technologies")
              --footer-text <text> Footer line replacing the default "Sent by ... Contact ..." text
              --brand-badge        Show the brand logo in the header badge instead of the type glyph
              --app-icon <path>    Local .ico/.png for the window/taskbar icon (default: LISS mark)
              --design <d>         classic (default) or modern: UI font scale, leading icon, filled/outlined/link buttons
              --title-aside <text> Muted label right-aligned on the title line (modern)
              --hint <text>        Muted line under the input / body (modern)
              --note <text>        Muted note under the hint (modal) or under the buttons (toast) (modern)
              --countdown-ring     Ring with live mm:ss in the leading slot; needs --countdown-to (modern)
              --button-layout <l>  stacked (default) or compact: sentence-case, normal-height buttons (toast only)
              --width <px>         Toast width in DIPs (240-1200; default 420; toast only)
              --show-in-taskbar    Give the toast a taskbar button (toast only)
              --flash-taskbar      Flash the taskbar button on show / topmost-from (toast only)
              --topmost-seconds <n> -1 topmost until closed (default), 0 never, N seconds (toast only)
              --release-topmost-on-foreground Drop topmost when another app takes focus (toast only)
              --monitor <name>     primary (default) or foreground monitor (toast only)
              --countdown-to <iso> ISO-8601 instant; {remaining} in the message shows m:ss (toast only)
              --topmost-from <iso> ISO-8601 instant at which the toast becomes topmost (toast only)
              --msp-name <text>    MSP/organization name woven into context footer
              --msp-logo <path>   Logo image file path or public HTTPS PNG/JPG/GIF
              --payload <base64>   Base64-encoded argument vector for safe process forwarding
              --json               Read config from stdin as JSON
              --help               Show this help

            EXAMPLES:
              Billboard.exe --type info --title "Update" --message "New version available"
              Billboard.exe --type critical --title "Alert" --message "Account locked" --modal
              Billboard.exe --type question --title "Restart?" --message "Save work" \
                --buttons "Restart Now:restart:primary;Later:snooze:ghost:defer=4h" --modal --pipe Billboard.abc123

            EXIT CODES:
              0    Button clicked
              1    Dismissed (close button or backdrop click)
              2    Timed out
              100  Error

            LISS Technologies — https://lisstech.com
            """;
    }
    public static string EncodePayload(string[] args)
    {
        if (args is null)
            throw new ArgumentNullException(nameof(args));

        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, new UTF8Encoding(false, true), leaveOpen: true))
        {
            writer.Write(args.Length);
            foreach (var arg in args)
            {
                if (arg is null)
                    throw new ArgumentException("Payload arguments cannot contain null values.", nameof(args));
                writer.Write(arg);
            }
        }
        return Convert.ToBase64String(stream.ToArray());
    }

    private static string[] DecodePayload(string[] args)
    {
        var payloadIndex = Array.FindIndex(
            args,
            arg => arg.Equals("--payload", StringComparison.OrdinalIgnoreCase));

        if (payloadIndex < 0)
            return args;
        if (payloadIndex != 0 || args.Length != 2)
            throw new ArgumentException("--payload must be the only command-line option.");

        try
        {
            var bytes = Convert.FromBase64String(args[1]);
            using var stream = new MemoryStream(bytes, writable: false);
            using var reader = new BinaryReader(stream, new UTF8Encoding(false, true));

            var count = reader.ReadInt32();
            if (count < 0 || count > 128)
                throw new InvalidDataException("Payload argument count is invalid.");

            var decoded = new string[count];
            for (var i = 0; i < count; i++)
                decoded[i] = reader.ReadString();
            if (stream.Position != stream.Length)
                throw new InvalidDataException("Payload contains trailing data.");
            return decoded;
        }
        catch (Exception ex) when (
            ex is FormatException or IOException or DecoderFallbackException)
        {
            throw new ArgumentException("--payload is not a valid Billboard argument payload.", ex);
        }
    }

    public static BillboardConfig Parse(string[] args, System.IO.TextReader? stdinReader = null)
    {
        args = DecodePayload(args);
        var flags = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        var boolFlags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--"))
                continue;

            var key = args[i].Substring(2);
            if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
            {
                flags[key] = args[i + 1];
                i++;
            }
            else
            {
                boolFlags.Add(key);
                flags[key] = null;
            }
        }

        NotificationType? type = null;
        string? title = null;
        string? message = null;
        int? timeout = null;
        bool modal = false;
        ThemeMode theme = ThemeMode.Auto;
        string? pipeName = null;
        List<ButtonDefinition> buttons = new();
        string? illustration = null;
        string? mspName = null;
        string? mspLogo = null;
        var inputSpecified = false;
        var inputLabel = "Response";
        var inputLabelGiven = false;
        string? inputPlaceholder = null;
        string? inputDefault = null;
        var inputRequired = false;
        var inputMultiline = false;
        var inputMaxLength = 1024;
        var inputKind = InputKind.Text;
        var inputMinLead = RestartTimeParser.DefaultMinLeadMinutes;
        var inputMaxDays = RestartTimeParser.DefaultMaxDays;
        var inputDefaultHour = RestartTimeParser.DefaultHour;
        string? headerLabel = null;
        string? footerText = null;
        var brandBadge = false;
        string? appIconPath = null;
        var buttonLayout = ToastButtonLayout.Stacked;
        var design = BillboardDesign.Classic;
        string? titleAside = null;
        string? hint = null;
        string? note = null;
        var countdownRing = false;
        var width = BillboardConfig.DefaultToastWidth;
        var showInTaskbar = false;
        var flashTaskbar = false;
        var topmostSeconds = -1;
        var releaseTopmostOnForeground = false;
        var monitor = ToastMonitor.Primary;
        DateTime? countdownTo = null;
        DateTime? topmostFrom = null;


        if (boolFlags.Contains("json") || flags.ContainsKey("json"))
        {
            var reader = stdinReader ?? Console.In;
            if (stdinReader == null && !Console.IsInputRedirected)
                throw new ArgumentException("--json requires input to be piped via stdin (e.g., Billboard.exe --json < config.json).");

            var json = reader.ReadToEnd();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Both PascalCase and camelCase are checked intentionally for compatibility
            // with PowerShell's ConvertTo-Json (PascalCase) and manual/JS JSON input (camelCase).
            if (root.TryGetProperty("Type", out var typeProp) || root.TryGetProperty("type", out typeProp))
                type = ParseEnum<NotificationType>(typeProp.GetString()!, "notification type");

            if (root.TryGetProperty("Title", out var titleProp) || root.TryGetProperty("title", out titleProp))
                title = titleProp.GetString();

            if (root.TryGetProperty("Message", out var messageProp) || root.TryGetProperty("message", out messageProp))
                message = messageProp.GetString();

            if (root.TryGetProperty("Timeout", out var timeoutProp) || root.TryGetProperty("timeout", out timeoutProp))
            {
                var val = timeoutProp.ValueKind == JsonValueKind.Null ? null : (int?)timeoutProp.GetInt32();
                if (val.HasValue && val.Value < 0)
                    throw new ArgumentException("Timeout must be a non-negative integer.");
                timeout = val;
            }

            if (root.TryGetProperty("Modal", out var modalProp) || root.TryGetProperty("modal", out modalProp))
                modal = modalProp.GetBoolean();

            if (root.TryGetProperty("Theme", out var themeProp) || root.TryGetProperty("theme", out themeProp))
                theme = ParseEnum<ThemeMode>(themeProp.GetString()!, "theme");

            if (root.TryGetProperty("PipeName", out var pipeProp) || root.TryGetProperty("pipeName", out pipeProp))
                pipeName = pipeProp.GetString();

            if (root.TryGetProperty("Illustration", out var illustProp) || root.TryGetProperty("illustration", out illustProp))
                illustration = illustProp.GetString();

            if (root.TryGetProperty("MspName", out var mspNameProp) || root.TryGetProperty("mspName", out mspNameProp))
                mspName = mspNameProp.GetString();

            if (root.TryGetProperty("MspLogo", out var mspLogoProp) || root.TryGetProperty("mspLogo", out mspLogoProp))
                mspLogo = mspLogoProp.GetString();

            if (root.TryGetProperty("HeaderLabel", out var headerLabelProp) || root.TryGetProperty("headerLabel", out headerLabelProp))
                headerLabel = headerLabelProp.GetString();
            if (root.TryGetProperty("FooterText", out var footerProp) || root.TryGetProperty("footerText", out footerProp))
                footerText = footerProp.GetString();
            if (root.TryGetProperty("BrandBadge", out var brandBadgeProp) || root.TryGetProperty("brandBadge", out brandBadgeProp))
                brandBadge = brandBadgeProp.GetBoolean();
            if (root.TryGetProperty("AppIconPath", out var appIconProp) || root.TryGetProperty("appIconPath", out appIconProp))
                appIconPath = appIconProp.GetString();
            if (root.TryGetProperty("Design", out var designProp) || root.TryGetProperty("design", out designProp))
                design = ParseEnum<BillboardDesign>(designProp.GetString()!, "design");
            if (root.TryGetProperty("TitleAside", out var asideProp) || root.TryGetProperty("titleAside", out asideProp))
                titleAside = asideProp.GetString();
            if (root.TryGetProperty("Hint", out var hintProp) || root.TryGetProperty("hint", out hintProp))
                hint = hintProp.GetString();
            if (root.TryGetProperty("Note", out var noteProp) || root.TryGetProperty("note", out noteProp))
                note = noteProp.GetString();
            if (root.TryGetProperty("CountdownRing", out var ringProp) || root.TryGetProperty("countdownRing", out ringProp))
                countdownRing = ringProp.GetBoolean();
            if (root.TryGetProperty("ButtonLayout", out var layoutProp) || root.TryGetProperty("buttonLayout", out layoutProp))
                buttonLayout = ParseEnum<ToastButtonLayout>(layoutProp.GetString()!, "button layout");
            if (root.TryGetProperty("Width", out var widthProp) || root.TryGetProperty("width", out widthProp))
                width = widthProp.GetInt32();
            if (root.TryGetProperty("ShowInTaskbar", out var taskbarProp) || root.TryGetProperty("showInTaskbar", out taskbarProp))
                showInTaskbar = taskbarProp.GetBoolean();
            if (root.TryGetProperty("FlashTaskbar", out var flashProp) || root.TryGetProperty("flashTaskbar", out flashProp))
                flashTaskbar = flashProp.GetBoolean();
            if (root.TryGetProperty("TopmostSeconds", out var topmostProp) || root.TryGetProperty("topmostSeconds", out topmostProp))
                topmostSeconds = topmostProp.GetInt32();
            if (root.TryGetProperty("ReleaseTopmostOnForeground", out var releaseProp) ||
                root.TryGetProperty("releaseTopmostOnForeground", out releaseProp))
                releaseTopmostOnForeground = releaseProp.GetBoolean();
            if (root.TryGetProperty("Monitor", out var monitorProp) || root.TryGetProperty("monitor", out monitorProp))
                monitor = ParseEnum<ToastMonitor>(monitorProp.GetString()!, "monitor");
            if ((root.TryGetProperty("CountdownTo", out var countdownProp) || root.TryGetProperty("countdownTo", out countdownProp)) &&
                countdownProp.ValueKind != JsonValueKind.Null)
                countdownTo = ToastBehavior.ParseInstant(countdownProp.GetString() ?? "", "CountdownTo");
            if ((root.TryGetProperty("TopmostFrom", out var topmostFromProp) || root.TryGetProperty("topmostFrom", out topmostFromProp)) &&
                topmostFromProp.ValueKind != JsonValueKind.Null)
                topmostFrom = ToastBehavior.ParseInstant(topmostFromProp.GetString() ?? "", "TopmostFrom");
            if ((root.TryGetProperty("Input", out var inputProp) ||
                 root.TryGetProperty("input", out inputProp)) &&
                inputProp.ValueKind != JsonValueKind.Null)
            {
                if (inputProp.ValueKind != JsonValueKind.Object)
                    throw new ArgumentException("Input must be a JSON object.");

                inputSpecified = true;
                if (inputProp.TryGetProperty("Label", out var inputLabelProp) ||
                    inputProp.TryGetProperty("label", out inputLabelProp))
                {
                    inputLabel = inputLabelProp.GetString() ?? "";
                    inputLabelGiven = true;
                }
                if (inputProp.TryGetProperty("Placeholder", out var placeholderProp) ||
                    inputProp.TryGetProperty("placeholder", out placeholderProp))
                    inputPlaceholder = placeholderProp.GetString();
                if (inputProp.TryGetProperty("DefaultValue", out var defaultProp) ||
                    inputProp.TryGetProperty("defaultValue", out defaultProp))
                    inputDefault = defaultProp.GetString();
                if (inputProp.TryGetProperty("Required", out var requiredProp) ||
                    inputProp.TryGetProperty("required", out requiredProp))
                    inputRequired = requiredProp.GetBoolean();
                if (inputProp.TryGetProperty("Multiline", out var multilineProp) ||
                    inputProp.TryGetProperty("multiline", out multilineProp))
                    inputMultiline = multilineProp.GetBoolean();
                if (inputProp.TryGetProperty("MaxLength", out var maxLengthProp) ||
                    inputProp.TryGetProperty("maxLength", out maxLengthProp))
                    inputMaxLength = maxLengthProp.GetInt32();
                if (inputProp.TryGetProperty("Kind", out var kindProp) || inputProp.TryGetProperty("kind", out kindProp))
                    inputKind = ParseEnum<InputKind>(kindProp.GetString()!, "input kind");
                if (inputProp.TryGetProperty("MinLeadMinutes", out var leadProp) || inputProp.TryGetProperty("minLeadMinutes", out leadProp))
                    inputMinLead = leadProp.GetInt32();
                if (inputProp.TryGetProperty("MaxDays", out var daysProp) || inputProp.TryGetProperty("maxDays", out daysProp))
                    inputMaxDays = daysProp.GetInt32();
                if (inputProp.TryGetProperty("DefaultHour", out var hourProp) || inputProp.TryGetProperty("defaultHour", out hourProp))
                    inputDefaultHour = hourProp.GetInt32();
            }


            if (root.TryGetProperty("Buttons", out var buttonsProp) || root.TryGetProperty("buttons", out buttonsProp))
            {
                foreach (var btn in buttonsProp.EnumerateArray())
                {
                    var label = (btn.TryGetProperty("Label", out var lp) || btn.TryGetProperty("label", out lp) ? lp.GetString()! : "").Trim();
                    var value = (btn.TryGetProperty("Value", out var vp) || btn.TryGetProperty("value", out vp) ? vp.GetString()! : "").Trim();
                    if (string.IsNullOrWhiteSpace(label))
                        throw new ArgumentException("Each button must have a non-empty label.");
                    if (string.IsNullOrWhiteSpace(value))
                        throw new ArgumentException("Each button must have a non-empty value.");
                    var style = ButtonStyle.Ghost;
                    if (btn.TryGetProperty("Style", out var sp) || btn.TryGetProperty("style", out sp))
                        style = ParseEnum<ButtonStyle>(sp.GetString()!, "button style");
                    TimeSpan? defer = null;
                    if (btn.TryGetProperty("Defer", out var dp) || btn.TryGetProperty("defer", out dp))
                    {
                        var deferStr = dp.GetString();
                        if (!string.IsNullOrWhiteSpace(deferStr))
                            defer = ParseDefer(deferStr!);
                    }
                    buttons.Add(new ButtonDefinition { Label = label, Value = value, Style = style, Defer = defer });
                }
            }
        }

        // Flags override JSON values
        if (flags.TryGetValue("type", out var typeStr) && typeStr != null)
            type = ParseEnum<NotificationType>(typeStr, "notification type");

        if (flags.TryGetValue("title", out var titleStr) && titleStr != null)
            title = titleStr;

        if (flags.TryGetValue("message", out var messageStr) && messageStr != null)
            message = messageStr;

        if (flags.TryGetValue("timeout", out var timeoutStr) && timeoutStr != null)
        {
            if (!int.TryParse(timeoutStr, out var timeoutVal))
                throw new ArgumentException("--timeout must be a valid integer.");
            if (timeoutVal < 0)
                throw new ArgumentException("--timeout must be a non-negative integer.");
            timeout = timeoutVal;
        }

        if (boolFlags.Contains("modal"))
            modal = true;

        if (flags.TryGetValue("theme", out var themeStr) && themeStr != null)
            theme = ParseEnum<ThemeMode>(themeStr, "theme");

        if (flags.TryGetValue("pipe", out var pipeStr) && pipeStr != null)
            pipeName = pipeStr;

        if (flags.TryGetValue("illustration", out var illustStr) && illustStr != null)
            illustration = illustStr;

        if (flags.TryGetValue("msp-name", out var mspNameStr) && mspNameStr != null)
            mspName = mspNameStr;

        if (flags.TryGetValue("msp-logo", out var mspLogoStr) && mspLogoStr != null)
            mspLogo = mspLogoStr;

        if (flags.TryGetValue("header-label", out var headerLabelStr) && headerLabelStr != null)
            headerLabel = headerLabelStr;
        if (flags.TryGetValue("footer-text", out var footerStr) && footerStr != null)
            footerText = footerStr;
        if (boolFlags.Contains("brand-badge"))
            brandBadge = true;
        if (flags.TryGetValue("app-icon", out var appIconStr) && appIconStr != null)
            appIconPath = appIconStr;
        if (flags.TryGetValue("design", out var designStr) && designStr != null)
            design = ParseEnum<BillboardDesign>(designStr, "design");
        if (flags.TryGetValue("title-aside", out var asideStr) && asideStr != null)
            titleAside = asideStr;
        if (flags.TryGetValue("hint", out var hintStr) && hintStr != null)
            hint = hintStr;
        if (flags.TryGetValue("note", out var noteStr) && noteStr != null)
            note = noteStr;
        if (boolFlags.Contains("countdown-ring"))
            countdownRing = true;
        if (flags.TryGetValue("button-layout", out var layoutStr) && layoutStr != null)
            buttonLayout = ParseEnum<ToastButtonLayout>(layoutStr, "button layout");
        if (flags.TryGetValue("width", out var widthStr) && widthStr != null)
        {
            if (!int.TryParse(widthStr, out width))
                throw new ArgumentException("--width must be a valid integer.");
        }
        if (boolFlags.Contains("show-in-taskbar"))
            showInTaskbar = true;
        if (boolFlags.Contains("flash-taskbar"))
            flashTaskbar = true;
        if (flags.TryGetValue("topmost-seconds", out var topmostStr) && topmostStr != null)
        {
            if (!int.TryParse(topmostStr, out topmostSeconds))
                throw new ArgumentException("--topmost-seconds must be a valid integer.");
        }
        if (boolFlags.Contains("release-topmost-on-foreground"))
            releaseTopmostOnForeground = true;
        if (flags.TryGetValue("monitor", out var monitorStr) && monitorStr != null)
            monitor = ParseEnum<ToastMonitor>(monitorStr, "monitor");
        if (flags.TryGetValue("countdown-to", out var countdownStr) && countdownStr != null)
            countdownTo = ToastBehavior.ParseInstant(countdownStr, "--countdown-to");
        if (flags.TryGetValue("topmost-from", out var topmostFromStr) && topmostFromStr != null)
            topmostFrom = ToastBehavior.ParseInstant(topmostFromStr, "--topmost-from");
        if (flags.TryGetValue("input-label", out var inputLabelStr) && inputLabelStr != null)
        {
            inputSpecified = true;
            inputLabel = inputLabelStr;
            inputLabelGiven = true;
        }
        if (flags.TryGetValue("input-placeholder", out var inputPlaceholderStr) &&
            inputPlaceholderStr != null)
        {
            inputSpecified = true;
            inputPlaceholder = inputPlaceholderStr;
        }
        if (flags.TryGetValue("input-default", out var inputDefaultStr) && inputDefaultStr != null)
        {
            inputSpecified = true;
            inputDefault = inputDefaultStr;
        }
        if (boolFlags.Contains("input-required"))
        {
            inputSpecified = true;
            inputRequired = true;
        }
        if (boolFlags.Contains("input-multiline"))
        {
            inputSpecified = true;
            inputMultiline = true;
        }
        if (flags.TryGetValue("input-kind", out var inputKindStr) && inputKindStr != null)
        {
            inputSpecified = true;
            inputKind = ParseEnum<InputKind>(inputKindStr, "input kind");
        }
        if (flags.TryGetValue("input-min-lead-minutes", out var leadStr) && leadStr != null)
        {
            inputSpecified = true;
            if (!int.TryParse(leadStr, out inputMinLead))
                throw new ArgumentException("--input-min-lead-minutes must be a valid integer.");
        }
        if (flags.TryGetValue("input-max-days", out var daysStr) && daysStr != null)
        {
            inputSpecified = true;
            if (!int.TryParse(daysStr, out inputMaxDays))
                throw new ArgumentException("--input-max-days must be a valid integer.");
        }
        if (flags.TryGetValue("input-default-hour", out var hourStr) && hourStr != null)
        {
            inputSpecified = true;
            if (!int.TryParse(hourStr, out inputDefaultHour))
                throw new ArgumentException("--input-default-hour must be a valid integer.");
        }
        if (flags.TryGetValue("input-max-length", out var inputMaxLengthStr) &&
            inputMaxLengthStr != null)
        {
            inputSpecified = true;
            if (!int.TryParse(inputMaxLengthStr, out inputMaxLength))
                throw new ArgumentException("--input-max-length must be a valid integer.");
        }


        if (flags.TryGetValue("buttons", out var buttonsStr) && buttonsStr != null)
        {
            buttons = new List<ButtonDefinition>();
            foreach (var part in buttonsStr.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var segments = part.Split(':');
                var label = segments[0].Trim();

                var lastSegment = segments[segments.Length - 1].Trim();
                TimeSpan? defer = null;
                int styleIndex = segments.Length - 1;

                if (lastSegment.StartsWith("defer=", StringComparison.OrdinalIgnoreCase))
                {
                    defer = ParseDefer(lastSegment.Substring(6));
                    styleIndex = segments.Length - 2;
                }

                ButtonStyle parsedStyle = ButtonStyle.Ghost;
                bool hasStyle = styleIndex > 1 &&
                    Enum.TryParse<ButtonStyle>(segments[styleIndex].Trim(), ignoreCase: true, out parsedStyle);

                int valueEnd = hasStyle ? styleIndex : (defer != null ? styleIndex + 1 : segments.Length);
                var value = string.Join(":", segments, 1, valueEnd - 1).Trim();
                var style = hasStyle ? parsedStyle : ButtonStyle.Ghost;

                if (string.IsNullOrWhiteSpace(label))
                    throw new ArgumentException("Each button must have a non-empty label.");
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Each button must have a non-empty value.");
                buttons.Add(new ButtonDefinition { Label = label, Value = value, Style = style, Defer = defer });
            }
        }

        if (type is null)
            throw new ArgumentException("--type is required.");
        if (title is null)
            throw new ArgumentException("--title is required.");
        if (message is null)
            throw new ArgumentException("--message is required.");

        // Default OK button for Question type when no buttons specified
        if (type == NotificationType.Question && buttons.Count == 0)
            buttons.Add(new ButtonDefinition { Label = "OK", Value = "ok", Style = ButtonStyle.Primary });

        BrandingConfig? branding = null;
        if (mspName != null || mspLogo != null)
            branding = new BrandingConfig { Name = mspName, Logo = mspLogo };
        InputDefinition? input = null;
        if (inputSpecified)
        {
            if (!modal)
                throw new ArgumentException("Input options require --modal.");
            if (!inputLabelGiven && inputKind == InputKind.RestartTime)
                inputLabel = "Restart time";
            if (string.IsNullOrWhiteSpace(inputLabel))
                throw new ArgumentException("Input label cannot be empty.");
            if (inputMaxLength < 1 || inputMaxLength > 10000)
                throw new ArgumentException("Input max length must be between 1 and 10000.");
            if ((inputDefault?.Length ?? 0) > inputMaxLength)
                throw new ArgumentException("Input default value exceeds its max length.");
            if (inputKind == InputKind.RestartTime)
            {
                if (design != BillboardDesign.Modern)
                    throw new ArgumentException("A restarttime input needs --design Modern.");
                if (inputMultiline)
                    throw new ArgumentException("A restarttime input cannot be multiline.");
                if (inputMinLead < 0 || inputMinLead > 1440)
                    throw new ArgumentException("Input min lead minutes must be between 0 and 1440.");
                if (inputMaxDays < 1 || inputMaxDays > 60)
                    throw new ArgumentException("Input max days must be between 1 and 60.");
                if (inputDefaultHour < 0 || inputDefaultHour > 23)
                    throw new ArgumentException("Input default hour must be between 0 and 23.");
            }

            input = new InputDefinition
            {
                Label = inputLabel,
                Placeholder = inputPlaceholder,
                DefaultValue = inputDefault,
                Required = inputRequired,
                Multiline = inputMultiline,
                MaxLength = inputMaxLength,
                Kind = inputKind,
                MinLeadMinutes = inputMinLead,
                MaxDays = inputMaxDays,
                DefaultHour = inputDefaultHour
            };
        }


        var config = new BillboardConfig
        {
            Type = type.Value,
            Title = title,
            Message = message,
            Timeout = timeout,
            Modal = modal,
            Theme = theme,
            Buttons = buttons,
            Illustration = illustration,
            Branding = branding,
            Input = input,
            HeaderLabel = headerLabel,
            FooterText = footerText,
            BrandBadge = brandBadge,
            AppIconPath = appIconPath,
            ButtonLayout = buttonLayout,
            Design = design,
            TitleAside = titleAside,
            Hint = hint,
            Note = note,
            CountdownRing = countdownRing,
            Width = width,
            ShowInTaskbar = showInTaskbar,
            FlashTaskbar = flashTaskbar,
            TopmostSeconds = topmostSeconds,
            ReleaseTopmostOnForeground = releaseTopmostOnForeground,
            Monitor = monitor,
            CountdownTo = countdownTo,
            TopmostFrom = topmostFrom,
        };
        ToastBehavior.ValidateToastOptions(config);
        config.PipeName = pipeName;
        return config;
    }
}
