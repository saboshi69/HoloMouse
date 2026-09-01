using HoloMouse.App.Overlay;
using HoloMouse.App.Services;
using HoloMouse.Core;

namespace HoloMouse.Core.Tests;

public sealed class OverlaySelectionTests
{
    [Fact]
    public void DesignerPreviewWorksWithoutMatchingForegroundApplication()
    {
        var configuration = BuiltInConfiguration.Create();
        var previewTheme = configuration.Themes[1].Clone();
        var previewProfile = new CursorProfile
        {
            Id = Guid.Empty,
            Name = "Designer preview",
            DisplayMode = CursorDisplayMode.Replacement,
            ThemeId = previewTheme.Id
        };
        var snapshot = new OverlaySnapshot(configuration, false, false, previewProfile, previewTheme);

        var selection = OverlaySelection.Resolve(snapshot, foreground: null);

        Assert.Same(previewProfile, selection.Profile);
        Assert.Same(previewTheme, selection.Theme);
    }

    [Fact]
    public void SavedProfileIsRestoredWhenDesignerPreviewIsOff()
    {
        var configuration = BuiltInConfiguration.Create();
        var snapshot = new OverlaySnapshot(configuration, false, false, null, null);
        var foreground = new ForegroundApplication("League of Legends.exe", null, 0);

        var selection = OverlaySelection.Resolve(snapshot, foreground);

        Assert.Same(configuration.Profiles[0], selection.Profile);
        Assert.Same(configuration.Themes.Single(theme => theme.Id == selection.Profile!.ThemeId), selection.Theme);
    }
}
