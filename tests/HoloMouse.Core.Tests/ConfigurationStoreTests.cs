using HoloMouse.Core;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace HoloMouse.Core.Tests;

public sealed class ConfigurationStoreTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "HoloMouseTests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void FirstLoadCreatesDefaultsAndBackup()
    {
        var store = new ConfigurationStore(_root);

        var configuration = store.Load();

        Assert.NotEmpty(configuration.Themes);
        Assert.True(configuration.Settings.LowLatencyTracking);
        Assert.True(File.Exists(store.ConfigurationPath));
        Assert.True(File.Exists(store.BackupPath));
    }

    [Fact]
    public void CorruptPrimaryRecoversFromBackup()
    {
        var store = new ConfigurationStore(_root);
        var configuration = store.Load();
        configuration.Profiles[0].Name = "Recovered profile";
        store.Save(configuration);
        File.WriteAllText(store.ConfigurationPath, "{ not-json");

        var recovered = store.Load();

        Assert.True(store.RecoveredFromBackup);
        Assert.NotEmpty(recovered.Profiles);
    }

    [Fact]
    public void SaveClampsUnsafeThemeValues()
    {
        var store = new ConfigurationStore(_root);
        var configuration = BuiltInConfiguration.Create();
        configuration.Themes[0].Size = 1000;
        configuration.Themes[0].TrailLength = 100;

        store.Save(configuration);

        Assert.Equal(192, configuration.Themes[0].Size);
        Assert.Equal(24, configuration.Themes[0].TrailLength);
    }

    [Fact]
    public void VersionOneConfigurationAddsPresetsAndDisablesDefaultTrails()
    {
        Directory.CreateDirectory(_root);
        var store = new ConfigurationStore(_root);
        var legacy = BuiltInConfiguration.Create();
        legacy.SchemaVersion = 1;
        legacy.Themes = legacy.Themes.Take(4).ToList();
        foreach (var theme in legacy.Themes)
        {
            theme.TrailLength = 8;
            theme.TrailDurationMs = 140;
        }
        File.WriteAllText(store.ConfigurationPath,
            JsonSerializer.Serialize(legacy, ConfigurationStore.CreateJsonOptions()));

        var migrated = store.Load();

        Assert.Equal(AppConfiguration.CurrentSchemaVersion, migrated.SchemaVersion);
        Assert.Equal(16, migrated.Themes.Count);
        Assert.All(migrated.Themes.Take(4), theme =>
        {
            Assert.Equal(0, theme.TrailLength);
            Assert.Equal(0, theme.TrailDurationMs);
        });
        Assert.True(File.Exists(store.BackupPath));
    }

    [Fact]
    public void VersionTwoConfigurationAddsGlowOnlyPresets()
    {
        Directory.CreateDirectory(_root);
        var store = new ConfigurationStore(_root);
        var versionTwo = BuiltInConfiguration.Create();
        versionTwo.SchemaVersion = 2;
        versionTwo.Themes = versionTwo.Themes.Take(14).ToList();
        File.WriteAllText(store.ConfigurationPath,
            JsonSerializer.Serialize(versionTwo, ConfigurationStore.CreateJsonOptions()));

        var migrated = store.Load();

        Assert.Equal(AppConfiguration.CurrentSchemaVersion, migrated.SchemaVersion);
        Assert.Equal(16, migrated.Themes.Count);
        Assert.Contains(migrated.Themes, theme => theme.Name == "Aurora Glow Circle" && theme.OutlineWidth == 0);
        Assert.Contains(migrated.Themes, theme => theme.Name == "Spectral Glow Arrow" && theme.OutlineWidth == 0);
    }

    [Fact]
    public void VersionThreeConfigurationEnablesLowLatencyTracking()
    {
        Directory.CreateDirectory(_root);
        var store = new ConfigurationStore(_root);
        var versionThree = BuiltInConfiguration.Create();
        var node = JsonSerializer.SerializeToNode(versionThree, ConfigurationStore.CreateJsonOptions())!.AsObject();
        node["schemaVersion"] = 3;
        node["settings"]!.AsObject().Remove("lowLatencyTracking");
        File.WriteAllText(store.ConfigurationPath,
            node.ToJsonString(ConfigurationStore.CreateJsonOptions()));

        var migrated = store.Load();

        Assert.Equal(AppConfiguration.CurrentSchemaVersion, migrated.SchemaVersion);
        Assert.True(migrated.Settings.LowLatencyTracking);
    }

    [Fact]
    public void VersionFourMovesUntouchedLeagueDefaultToCurrentAurora()
    {
        Directory.CreateDirectory(_root);
        var store = new ConfigurationStore(_root);
        var versionFour = BuiltInConfiguration.Create();
        var aurora = versionFour.Themes.Single(theme => theme.Name == "Aurora Glow Circle");
        aurora.FillColor = "#FFB8FBFF";
        aurora.GlowColor = "#FF00E5FF";
        aurora.GlowRadius = 20;
        var focus = versionFour.Themes.Single(theme => theme.Name == "Focus Halo");
        versionFour.Profiles.Single().ThemeId = focus.Id;
        versionFour.SchemaVersion = 4;
        File.WriteAllText(store.ConfigurationPath,
            JsonSerializer.Serialize(versionFour, ConfigurationStore.CreateJsonOptions()));

        var migrated = store.Load();

        var migratedAurora = migrated.Themes.Single(theme => theme.Name == "Aurora Glow Circle");
        Assert.Equal(AppConfiguration.CurrentSchemaVersion, migrated.SchemaVersion);
        Assert.Equal("#FFFFFFFF", migratedAurora.FillColor);
        Assert.Equal("#FFFF0000", migratedAurora.GlowColor);
        Assert.Equal(24.47768395657422, migratedAurora.GlowRadius);
        Assert.Equal(CursorDisplayMode.HaloAssist, migrated.Profiles.Single().DisplayMode);
        Assert.Equal(migratedAurora.Id, migrated.Profiles.Single().ThemeId);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
