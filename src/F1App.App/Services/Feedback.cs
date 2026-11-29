namespace F1App.Services;

/// <summary>
/// Haptic feedback that can never break a flow.
/// </summary>
/// <remarks>
/// <see cref="HapticFeedback.Default"/> throws on Android when the app has not declared
/// <c>android.permission.VIBRATE</c> (a <see cref="Microsoft.Maui.ApplicationModel.PermissionException"/>) and on platforms
/// without a vibrator (<see cref="FeatureNotSupportedException"/>). Both call sites used it *before* the work they were
/// acknowledging, so a missing permission silently replaced "open the report screen" and "replay this weekend" with
/// nothing — and the season hub reported it as "replay unavailable", which sent the reader after the wrong cause.
/// Feedback is a courtesy; it must never be a precondition.
/// </remarks>
public static class Feedback
{
    /// <summary>A click, where the platform supports one. Failures are ignored on purpose.</summary>
    public static void Click()
    {
        try
        {
            HapticFeedback.Default.Perform(HapticFeedbackType.Click);
        }
        catch (FeatureNotSupportedException)
        {
        }
        catch (Microsoft.Maui.ApplicationModel.PermissionException)
        {
        }
    }
}
