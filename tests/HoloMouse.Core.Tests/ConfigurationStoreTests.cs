using HoloMouse.Core;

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

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
