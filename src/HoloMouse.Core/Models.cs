using System.Text.Json.Serialization;

namespace HoloMouse.Core;

public enum CursorDisplayMode
{
    Replacement,
    HaloAssist
}

public enum CursorShape
{
    Arrow,
    Ring,
    Dot,
    Crosshair,
    Diamond,
    Chevron,
    Brackets,
    Bullseye,
    Triangle,
    Hexagon,
    Star,
    Orbit,
    Beacon,
    SplitRing,
    Imported
}

public sealed class AppConfiguration
{
    public const int CurrentSchemaVersion = 5;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;
    public AppSettings Settings { get; set; } = new();
    public List<CursorProfile> Profiles { get; set; } = [];
    public List<CursorTheme> Themes { get; set; } = [];
}

public sealed class AppSettings
{
    public bool StartWithWindows { get; set; }
    public bool StartMinimized { get; set; } = true;
    public bool HideWhenSystemCursorHidden { get; set; } = true;
    public bool LowLatencyTracking { get; set; } = true;
    public HotkeyGesture PauseHotkey { get; set; } = HotkeyGesture.Default;
}

public sealed class HotkeyGesture
{
    public int VirtualKey { get; set; } = 0x48; // H
    public uint Modifiers { get; set; } = 0x0001 | 0x0002 | 0x0004; // Alt + Control + Shift

    [JsonIgnore]
    public static HotkeyGesture Default => new();

    public HotkeyGesture Clone() => new() { VirtualKey = VirtualKey, Modifiers = Modifiers };
}

public sealed class CursorProfile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New profile";
    public bool Enabled { get; set; } = true;
    public CursorDisplayMode DisplayMode { get; set; } = CursorDisplayMode.HaloAssist;
    public Guid ThemeId { get; set; }
    public List<TargetRule> Targets { get; set; } = [];

    public CursorProfile Clone() => new()
    {
        Id = Id,
        Name = Name,
        Enabled = Enabled,
        DisplayMode = DisplayMode,
        ThemeId = ThemeId,
        Targets = Targets.Select(x => x.Clone()).ToList()
    };
}

public sealed class TargetRule
{
    public string ExecutableName { get; set; } = string.Empty;
    public string? FullPath { get; set; }

    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(FullPath)
        ? ExecutableName
        : $"{ExecutableName}  —  {FullPath}";

    public TargetRule Clone() => new() { ExecutableName = ExecutableName, FullPath = FullPath };
}

public sealed class CursorTheme
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "New theme";
    public CursorShape Shape { get; set; } = CursorShape.Ring;
    public string? AssetPath { get; set; }
    public string? TrailAssetPath { get; set; }
    public double Size { get; set; } = 52;
    public double HotspotX { get; set; } = 0.5;
    public double HotspotY { get; set; } = 0.5;
    public string FillColor { get; set; } = "#FFFFFFFF";
    public string OutlineColor { get; set; } = "#FF050816";
    public double OutlineWidth { get; set; } = 3;
    public string GlowColor { get; set; } = "#FF00E5FF";
    public double GlowRadius { get; set; } = 10;
    public double GlowIntensity { get; set; } = 0.8;
    public double Opacity { get; set; } = 1;
    public bool PulseEnabled { get; set; }
    public double PulseSpeed { get; set; } = 1.5;
    public bool HueCycleEnabled { get; set; }
    public double HueSpeed { get; set; } = 0.15;
    public int TrailLength { get; set; }
    public int TrailDurationMs { get; set; }
    public string? Author { get; set; }
    public string? SourceUrl { get; set; }
    public string? License { get; set; }

    public CursorTheme Clone() => (CursorTheme)MemberwiseClone();

    public void Clamp()
    {
        Size = Math.Clamp(Size, 16, 192);
        HotspotX = Math.Clamp(HotspotX, 0, 1);
        HotspotY = Math.Clamp(HotspotY, 0, 1);
        OutlineWidth = Math.Clamp(OutlineWidth, 0, 12);
        GlowRadius = Math.Clamp(GlowRadius, 0, 32);
        GlowIntensity = Math.Clamp(GlowIntensity, 0, 1);
        Opacity = Math.Clamp(Opacity, 0.1, 1);
        PulseSpeed = Math.Clamp(PulseSpeed, 0.1, 4);
        HueSpeed = Math.Clamp(HueSpeed, 0.02, 2);
        TrailLength = Math.Clamp(TrailLength, 0, 24);
        TrailDurationMs = Math.Clamp(TrailDurationMs, 0, 250);
    }
}

public sealed class CursorPackManifest
{
    public int FormatVersion { get; set; } = 1;
    public string Name { get; set; } = string.Empty;
    public string? Author { get; set; }
    public string? SourceUrl { get; set; }
    public string? License { get; set; }
    public string BaseImage { get; set; } = "cursor.png";
    public string? TrailImage { get; set; }
    public double HotspotX { get; set; } = 0.5;
    public double HotspotY { get; set; } = 0.5;
}

public static class BuiltInConfiguration
{
    public static AppConfiguration Create()
    {
        var prism = new CursorTheme
        {
            Name = "Prism Arrow",
            Shape = CursorShape.Arrow,
            Size = 56,
            HotspotX = 0.06,
            HotspotY = 0.06,
            FillColor = "#FFFFFFFF",
            OutlineColor = "#FF030712",
            OutlineWidth = 4,
            GlowColor = "#FF00E5FF",
            GlowRadius = 12,
            GlowIntensity = 0.9,
            HueCycleEnabled = true,
            HueSpeed = 0.12,
            TrailLength = 0,
            TrailDurationMs = 0,
            Author = "HoloMouse"
        };

        var focus = new CursorTheme
        {
            Name = "Focus Halo",
            Shape = CursorShape.Ring,
            Size = 58,
            FillColor = "#FFFFFFFF",
            OutlineColor = "#FF030712",
            OutlineWidth = 5,
            GlowColor = "#FFFFFF00",
            GlowRadius = 12,
            GlowIntensity = 0.95,
            PulseEnabled = true,
            PulseSpeed = 1.2,
            TrailLength = 0,
            Author = "HoloMouse"
        };

        var comet = new CursorTheme
        {
            Name = "Comet Dot",
            Shape = CursorShape.Dot,
            Size = 30,
            FillColor = "#FFFFFFFF",
            OutlineColor = "#FF030712",
            OutlineWidth = 4,
            GlowColor = "#FFFF3BD4",
            GlowRadius = 14,
            GlowIntensity = 0.9,
            HueCycleEnabled = true,
            HueSpeed = 0.2,
            TrailLength = 0,
            TrailDurationMs = 0,
            Author = "HoloMouse"
        };

        var crosshair = new CursorTheme
        {
            Name = "Compact Crosshair",
            Shape = CursorShape.Crosshair,
            Size = 44,
            FillColor = "#FFFFFFFF",
            OutlineColor = "#FF020617",
            OutlineWidth = 3,
            GlowColor = "#FF39FF88",
            GlowRadius = 8,
            GlowIntensity = 0.8,
            TrailLength = 0,
            TrailDurationMs = 0,
            Author = "HoloMouse"
        };

        var solarDiamond = new CursorTheme
        {
            Name = "Solar Diamond",
            Shape = CursorShape.Diamond,
            Size = 42,
            FillColor = "#FFFFFF00",
            OutlineColor = "#FF171006",
            OutlineWidth = 3,
            GlowColor = "#FFFF7A00",
            GlowRadius = 13,
            GlowIntensity = 0.92,
            Author = "HoloMouse"
        };

        var aquaChevron = new CursorTheme
        {
            Name = "Aqua Chevron",
            Shape = CursorShape.Chevron,
            Size = 54,
            FillColor = "#FF7DF9FF",
            OutlineColor = "#FF02131F",
            OutlineWidth = 4,
            GlowColor = "#FF00D9FF",
            GlowRadius = 10,
            GlowIntensity = 0.85,
            Author = "HoloMouse"
        };

        var magentaBrackets = new CursorTheme
        {
            Name = "Magenta Brackets",
            Shape = CursorShape.Brackets,
            Size = 52,
            FillColor = "#FFFFB3F2",
            OutlineColor = "#FF1A0618",
            OutlineWidth = 4,
            GlowColor = "#FFFF2BD6",
            GlowRadius = 12,
            GlowIntensity = 0.9,
            Author = "HoloMouse"
        };

        var whiteBullseye = new CursorTheme
        {
            Name = "White Bullseye",
            Shape = CursorShape.Bullseye,
            Size = 48,
            FillColor = "#FFFFFFFF",
            OutlineColor = "#FF020617",
            OutlineWidth = 3,
            GlowColor = "#FF60A5FA",
            GlowRadius = 8,
            GlowIntensity = 0.72,
            Author = "HoloMouse"
        };

        var emberTriangle = new CursorTheme
        {
            Name = "Ember Triangle",
            Shape = CursorShape.Triangle,
            Size = 46,
            HotspotX = 0.5,
            HotspotY = 0.08,
            FillColor = "#FFFF6B35",
            OutlineColor = "#FF190A04",
            OutlineWidth = 3,
            GlowColor = "#FFFFB000",
            GlowRadius = 13,
            GlowIntensity = 0.88,
            PulseEnabled = true,
            PulseSpeed = 1.1,
            Author = "HoloMouse"
        };

        var limeHex = new CursorTheme
        {
            Name = "Lime Hex",
            Shape = CursorShape.Hexagon,
            Size = 44,
            FillColor = "#FFB7FF3C",
            OutlineColor = "#FF071406",
            OutlineWidth = 3,
            GlowColor = "#FF55FF66",
            GlowRadius = 10,
            GlowIntensity = 0.82,
            Author = "HoloMouse"
        };

        var violetStar = new CursorTheme
        {
            Name = "Violet Star",
            Shape = CursorShape.Star,
            Size = 48,
            FillColor = "#FFE9D5FF",
            OutlineColor = "#FF130522",
            OutlineWidth = 3,
            GlowColor = "#FFB34DFF",
            GlowRadius = 14,
            GlowIntensity = 0.9,
            HueCycleEnabled = true,
            HueSpeed = 0.08,
            Author = "HoloMouse"
        };

        var iceOrbit = new CursorTheme
        {
            Name = "Ice Orbit",
            Shape = CursorShape.Orbit,
            Size = 56,
            FillColor = "#FFE6FCFF",
            OutlineColor = "#FF03141C",
            OutlineWidth = 3,
            GlowColor = "#FF67E8F9",
            GlowRadius = 11,
            GlowIntensity = 0.85,
            Author = "HoloMouse"
        };

        var rubyBeacon = new CursorTheme
        {
            Name = "Ruby Beacon",
            Shape = CursorShape.Beacon,
            Size = 58,
            HotspotX = 0.5,
            HotspotY = 0.95,
            FillColor = "#FFFFE4E6",
            OutlineColor = "#FF200407",
            OutlineWidth = 3,
            GlowColor = "#FFFF1744",
            GlowRadius = 15,
            GlowIntensity = 0.94,
            PulseEnabled = true,
            PulseSpeed = 1.4,
            Author = "HoloMouse"
        };

        var spectrumSplitRing = new CursorTheme
        {
            Name = "Spectrum Split Ring",
            Shape = CursorShape.SplitRing,
            Size = 58,
            FillColor = "#FFFFFFFF",
            OutlineColor = "#FF080B16",
            OutlineWidth = 4,
            GlowColor = "#FF00E5FF",
            GlowRadius = 14,
            GlowIntensity = 0.92,
            HueCycleEnabled = true,
            HueSpeed = 0.18,
            Author = "HoloMouse"
        };

        var auroraGlowCircle = new CursorTheme
        {
            Name = "Aurora Glow Circle",
            Shape = CursorShape.Ring,
            Size = 60,
            FillColor = "#FFFFFFFF",
            OutlineColor = "#00000000",
            OutlineWidth = 0,
            GlowColor = "#FFFF0000",
            GlowRadius = 24.47768395657422,
            GlowIntensity = 1,
            PulseEnabled = true,
            PulseSpeed = 0.8,
            Author = "HoloMouse"
        };

        var spectralGlowArrow = new CursorTheme
        {
            Name = "Spectral Glow Arrow",
            Shape = CursorShape.Arrow,
            Size = 58,
            HotspotX = 0.06,
            HotspotY = 0.06,
            FillColor = "#FFFFFFFF",
            OutlineColor = "#00000000",
            OutlineWidth = 0,
            GlowColor = "#FFA855F7",
            GlowRadius = 20,
            GlowIntensity = 1,
            HueCycleEnabled = true,
            HueSpeed = 0.1,
            Author = "HoloMouse"
        };

        return new AppConfiguration
        {
            Themes =
            [
                prism, focus, comet, crosshair, solarDiamond, aquaChevron, magentaBrackets,
                whiteBullseye, emberTriangle, limeHex, violetStar, iceOrbit, rubyBeacon,
                spectrumSplitRing, auroraGlowCircle, spectralGlowArrow
            ],
            Profiles =
            [
                new CursorProfile
                {
                    Name = "League of Legends",
                    DisplayMode = CursorDisplayMode.HaloAssist,
                    ThemeId = auroraGlowCircle.Id,
                    Targets = [new TargetRule { ExecutableName = "League of Legends.exe" }]
                }
            ]
        };
    }
}
