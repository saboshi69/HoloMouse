using System.Text.Json;
using System.Text.Json.Serialization;

namespace HoloMouse.Core;

public sealed class ConfigurationStore
{
    private readonly object _gate = new();
    private readonly JsonSerializerOptions _jsonOptions = CreateJsonOptions();

    public ConfigurationStore(string? rootDirectory = null)
    {
        RootDirectory = rootDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "HoloMouse");
        ConfigurationPath = Path.Combine(RootDirectory, "config.json");
        BackupPath = Path.Combine(RootDirectory, "config.bak.json");
        AssetsDirectory = Path.Combine(RootDirectory, "Assets");
    }

    public string RootDirectory { get; }
    public string ConfigurationPath { get; }
    public string BackupPath { get; }
    public string AssetsDirectory { get; }
    public bool RecoveredFromBackup { get; private set; }

    public AppConfiguration Load()
    {
        lock (_gate)
        {
            Directory.CreateDirectory(RootDirectory);
            Directory.CreateDirectory(AssetsDirectory);
            RecoveredFromBackup = false;

            if (!File.Exists(ConfigurationPath))
            {
                var created = BuiltInConfiguration.Create();
                Save(created);
                return created;
            }

            try
            {
                var configuration = Deserialize(ConfigurationPath);
                var needsMigration = configuration.SchemaVersion < AppConfiguration.CurrentSchemaVersion;
                var normalized = Normalize(configuration);
                if (needsMigration)
                {
                    Save(normalized);
                }
                return normalized;
            }
            catch (Exception) when (File.Exists(BackupPath))
            {
                var recovered = Normalize(Deserialize(BackupPath));
                RecoveredFromBackup = true;
                return recovered;
            }
        }
    }

    public void Save(AppConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        lock (_gate)
        {
            Directory.CreateDirectory(RootDirectory);
            Directory.CreateDirectory(AssetsDirectory);
            configuration.SchemaVersion = AppConfiguration.CurrentSchemaVersion;
            foreach (var theme in configuration.Themes)
            {
                theme.Clamp();
            }

            var tempPath = ConfigurationPath + ".tmp";
            var json = JsonSerializer.Serialize(configuration, _jsonOptions);
            File.WriteAllText(tempPath, json);

            if (File.Exists(ConfigurationPath))
            {
                File.Copy(ConfigurationPath, BackupPath, overwrite: true);
                File.Move(tempPath, ConfigurationPath, overwrite: true);
            }
            else
            {
                File.Move(tempPath, ConfigurationPath);
                File.Copy(ConfigurationPath, BackupPath, overwrite: true);
            }
        }
    }

    public AppConfiguration Clone(AppConfiguration configuration)
    {
        var json = JsonSerializer.Serialize(configuration, _jsonOptions);
        return JsonSerializer.Deserialize<AppConfiguration>(json, _jsonOptions)
               ?? throw new InvalidDataException("Could not clone HoloMouse configuration.");
    }

    private AppConfiguration Deserialize(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<AppConfiguration>(json, _jsonOptions)
               ?? throw new InvalidDataException("The HoloMouse configuration is empty.");
    }

    private static AppConfiguration Normalize(AppConfiguration configuration)
    {
        if (configuration.SchemaVersion > AppConfiguration.CurrentSchemaVersion)
        {
            throw new InvalidDataException(
                $"Configuration schema {configuration.SchemaVersion} is newer than this app supports.");
        }

        configuration.Settings ??= new AppSettings();
        configuration.Profiles ??= [];
        configuration.Themes ??= [];
        if (configuration.Themes.Count == 0)
        {
            configuration.Themes.AddRange(BuiltInConfiguration.Create().Themes);
        }

        if (configuration.SchemaVersion < 2)
        {
            var builtIns = BuiltInConfiguration.Create().Themes;
            var originalNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Prism Arrow", "Focus Halo", "Comet Dot", "Compact Crosshair"
            };
            foreach (var theme in configuration.Themes.Where(x =>
                         string.Equals(x.Author, "HoloMouse", StringComparison.OrdinalIgnoreCase) &&
                         originalNames.Contains(x.Name)))
            {
                theme.TrailLength = 0;
                theme.TrailDurationMs = 0;
                if (string.Equals(theme.Name, "Focus Halo", StringComparison.OrdinalIgnoreCase) &&
                    theme.FillColor.StartsWith("#00", StringComparison.OrdinalIgnoreCase))
                {
                    theme.FillColor = "#FFFFFFFF";
                }
            }
            foreach (var preset in builtIns.Where(preset => configuration.Themes.All(existing =>
                         !string.Equals(existing.Name, preset.Name, StringComparison.OrdinalIgnoreCase))))
            {
                configuration.Themes.Add(preset);
            }
            configuration.SchemaVersion = 2;
        }

        if (configuration.SchemaVersion < 3)
        {
            var builtIns = BuiltInConfiguration.Create().Themes;
            foreach (var preset in builtIns.Where(preset => configuration.Themes.All(existing =>
                         !string.Equals(existing.Name, preset.Name, StringComparison.OrdinalIgnoreCase))))
            {
                configuration.Themes.Add(preset);
            }
            configuration.SchemaVersion = 3;
        }

        if (configuration.SchemaVersion < 4)
        {
            configuration.Settings.LowLatencyTracking = true;
            configuration.SchemaVersion = 4;
        }

        if (configuration.SchemaVersion < 5)
        {
            var aurora = configuration.Themes.FirstOrDefault(IsHoloMouseAurora);
            if (aurora is null)
            {
                aurora = BuiltInConfiguration.Create().Themes.Single(IsHoloMouseAurora);
                configuration.Themes.Add(aurora);
            }
            else if (IsPreviousAuroraDefault(aurora))
            {
                aurora.FillColor = "#FFFFFFFF";
                aurora.GlowColor = "#FFFF0000";
                aurora.GlowRadius = 24.47768395657422;
            }

            var focus = configuration.Themes.FirstOrDefault(theme =>
                string.Equals(theme.Name, "Focus Halo", StringComparison.OrdinalIgnoreCase) &&
                string.Equals(theme.Author, "HoloMouse", StringComparison.OrdinalIgnoreCase));
            if (focus is not null)
            {
                var defaultLeague = configuration.Profiles.FirstOrDefault(profile =>
                    string.Equals(profile.Name, "League of Legends", StringComparison.OrdinalIgnoreCase) &&
                    profile.DisplayMode == CursorDisplayMode.HaloAssist &&
                    profile.ThemeId == focus.Id &&
                    profile.Targets is { Count: 1 } &&
                    string.Equals(profile.Targets[0].ExecutableName, "League of Legends.exe",
                        StringComparison.OrdinalIgnoreCase) &&
                    string.IsNullOrWhiteSpace(profile.Targets[0].FullPath));
                if (defaultLeague is not null)
                {
                    defaultLeague.ThemeId = aurora.Id;
                }
            }

            configuration.SchemaVersion = 5;
        }

        var themeIds = configuration.Themes.Select(x => x.Id).ToHashSet();
        foreach (var profile in configuration.Profiles)
        {
            profile.Targets ??= [];
            if (!themeIds.Contains(profile.ThemeId))
            {
                profile.ThemeId = configuration.Themes[0].Id;
            }
        }

        return configuration;
    }

    private static bool IsHoloMouseAurora(CursorTheme theme) =>
        string.Equals(theme.Name, "Aurora Glow Circle", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(theme.Author, "HoloMouse", StringComparison.OrdinalIgnoreCase);

    private static bool IsPreviousAuroraDefault(CursorTheme theme) =>
        theme.Shape == CursorShape.Ring &&
        Math.Abs(theme.Size - 60) < 0.0001 &&
        string.Equals(theme.FillColor, "#FFB8FBFF", StringComparison.OrdinalIgnoreCase) &&
        string.Equals(theme.OutlineColor, "#00000000", StringComparison.OrdinalIgnoreCase) &&
        Math.Abs(theme.OutlineWidth) < 0.0001 &&
        string.Equals(theme.GlowColor, "#FF00E5FF", StringComparison.OrdinalIgnoreCase) &&
        Math.Abs(theme.GlowRadius - 20) < 0.0001 &&
        Math.Abs(theme.GlowIntensity - 1) < 0.0001 &&
        theme.PulseEnabled &&
        Math.Abs(theme.PulseSpeed - 0.8) < 0.0001 &&
        !theme.HueCycleEnabled &&
        theme.TrailLength == 0 &&
        theme.TrailDurationMs == 0;

    public static JsonSerializerOptions CreateJsonOptions() => new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
}
