using System;
using LISSTech.Billboard.Models;

namespace LISSTech.Billboard.Controls;

/// <summary>The card surface hosted by ToastWindow and ModalWindow (Classic or Modern design).</summary>
internal interface IBillboardCard
{
    BillboardConfig? Config { get; set; }
    ThemeMode Theme { get; set; }
    bool IsModal { get; set; }
    string? InputText { get; }

    /// <summary>A RestartTime input's validated time, ISO 8601 local; null for other cards.</summary>
    string? RestartAt { get; }

    event EventHandler<ButtonClickedEventArgs>? ButtonClicked;
    event EventHandler? CloseClicked;

    /// <summary>Re-renders the message body (live countdown text).</summary>
    void SetMessage(string message);

    /// <summary>Updates the countdown ring: m:ss text and the share of time left (0..1).</summary>
    void SetCountdown(string text, double fraction);

    /// <summary>Clicks the first button (Tag 0) if there is one.</summary>
    bool ActivatePrimary();
}
