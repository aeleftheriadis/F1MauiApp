using Microsoft.Maui.Handlers;

namespace F1App.Platforms.Android;

/// <summary>
/// Turns off the platform's underlined text field, so a field can sit inside the app's own surface.
/// </summary>
/// <remarks>
/// <para>
/// Android draws an underline under every <see cref="Entry"/>, <see cref="Editor"/> and <see cref="Picker"/> — the
/// Material idiom. This app is flat cards on a background, so an underlined field inside a bordered surface reads as
/// two designs in one row: the search box and the decade filter looked like raw widgets beside the rounded panels.
/// </para>
/// <para>
/// The underline is the native view's background drawable, so removing it is one assignment. It belongs here rather
/// than in each page: the field is the platform's, and every screen should get the same one. Other platforms have no
/// underline to remove and do not call this.
/// </para>
/// </remarks>
internal static class FlatFields
{
    /// <summary>Registers the mapping. Call once, from <c>MauiProgram</c>.</summary>
    internal static void Install()
    {
        EntryHandler.Mapper.AppendToMapping("Flat", (handler, _) => handler.PlatformView.Background = null);
        EditorHandler.Mapper.AppendToMapping("Flat", (handler, _) => handler.PlatformView.Background = null);
        PickerHandler.Mapper.AppendToMapping("Flat", (handler, _) => handler.PlatformView.Background = null);
    }
}
