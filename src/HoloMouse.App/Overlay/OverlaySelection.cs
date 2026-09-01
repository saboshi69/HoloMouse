using HoloMouse.App.Services;
using HoloMouse.Core;

namespace HoloMouse.App.Overlay;

internal sealed record OverlaySelectionResult(CursorProfile? Profile, CursorTheme? Theme);

internal static class OverlaySelection
{
    public static OverlaySelectionResult Resolve(OverlaySnapshot snapshot, ForegroundApplication? foreground)
    {
        if (snapshot.DesignerPreviewProfile is not null && snapshot.DesignerPreviewTheme is not null)
        {
            return new OverlaySelectionResult(snapshot.DesignerPreviewProfile, snapshot.DesignerPreviewTheme);
        }

        var profile = foreground is null
            ? null
            : ProfileMatcher.Match(
                snapshot.Configuration.Profiles,
                foreground.ExecutableName,
                foreground.FullPath);
        var theme = profile is null
            ? null
            : snapshot.Configuration.Themes.FirstOrDefault(candidate => candidate.Id == profile.ThemeId);
        return new OverlaySelectionResult(profile, theme);
    }
}
