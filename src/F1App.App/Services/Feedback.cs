namespace F1App.Services;

/// <summary>
/// Haptic feedback that can never break a flow.
/// </summary>
/// <remarks>
/// <para>
/// The app does not request <c>android.permission.VIBRATE</c>: a vibration is not worth a permission prompt, an entry in
/// the store listing's permission list, or the trust of a reader who wonders why a timing app wants to use the motor.
/// Android answers <see cref="Microsoft.Maui.ApplicationModel.PermissionException"/> without it, and other platforms answer
/// <see cref="FeatureNotSupportedException"/>, so on those there is simply no buzz.
/// </para>
/// <para>
/// Both call sites used to run the call *before* the work it acknowledged, so that exception replaced "open the report
/// screen" and "replay this weekend" with nothing — and the season hub reported it as "replay unavailable", sending the
/// reader after the wrong cause. Feedback is a courtesy; it must never be a precondition.
/// </para>
/// </remarks>
public static class Feedback
{
    /// <summary>A click, where the platform allows one. Failures are ignored on purpose.</summary>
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
