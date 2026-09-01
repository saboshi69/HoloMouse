using HoloMouse.Core;

namespace HoloMouse.Core.Tests;

public sealed class ProfileMatcherTests
{
    [Fact]
    public void DefaultsContainLeagueAndOriginalThemes()
    {
        var configuration = BuiltInConfiguration.Create();

        Assert.Equal(16, configuration.Themes.Count);
        Assert.All(configuration.Themes, theme => Assert.Equal(0, theme.TrailLength));
        Assert.All(configuration.Themes.Where(theme => theme.Name.Contains("Glow", StringComparison.Ordinal)),
            theme => Assert.Equal(0, theme.OutlineWidth));
        var league = Assert.Single(configuration.Profiles);
        Assert.Equal(CursorDisplayMode.HaloAssist, league.DisplayMode);
        Assert.Equal("Aurora Glow Circle", configuration.Themes.Single(theme => theme.Id == league.ThemeId).Name);
        var aurora = configuration.Themes.Single(theme => theme.Name == "Aurora Glow Circle");
        Assert.Equal("#FFFFFFFF", aurora.FillColor);
        Assert.Equal("#FFFF0000", aurora.GlowColor);
        Assert.Equal(24.47768395657422, aurora.GlowRadius);
        Assert.Equal("League of Legends.exe", Assert.Single(league.Targets).ExecutableName);
    }

    [Fact]
    public void NameOnlyRuleMatchesAnyPathIgnoringCase()
    {
        var configuration = BuiltInConfiguration.Create();

        var result = ProfileMatcher.Match(
            configuration.Profiles,
            "league OF legends.EXE",
            @"D:\Games\Riot\League of Legends.exe");

        Assert.NotNull(result);
    }

    [Fact]
    public void FullPathRuleRequiresExactPath()
    {
        var profile = new CursorProfile
        {
            Targets = [new TargetRule { ExecutableName = "game.exe", FullPath = @"C:\Games\One\game.exe" }]
        };

        Assert.Null(ProfileMatcher.Match([profile], "game.exe", @"C:\Games\Two\game.exe"));
        Assert.Same(profile, ProfileMatcher.Match([profile], "game.exe", @"C:\Games\One\game.exe"));
    }

    [Fact]
    public void AssignTargetMovesDuplicateToDestination()
    {
        var configuration = BuiltInConfiguration.Create();
        var destination = new CursorProfile { Name = "Other", ThemeId = configuration.Themes[0].Id };
        configuration.Profiles.Add(destination);

        ProfileMatcher.AssignTarget(configuration, destination.Id,
            new TargetRule { ExecutableName = "League of Legends.exe" });

        Assert.Empty(configuration.Profiles[0].Targets);
        Assert.Single(destination.Targets);
    }
}
