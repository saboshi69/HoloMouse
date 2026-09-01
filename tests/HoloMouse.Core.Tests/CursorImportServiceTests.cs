using System.IO.Compression;
using HoloMouse.App.Services;
using HoloMouse.Core;

namespace HoloMouse.Core.Tests;

public sealed class CursorImportServiceTests : IDisposable
{
    private static readonly byte[] PngBytes = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=");

    private readonly string _root = Path.Combine(Path.GetTempPath(), "HoloMouseImportTests", Guid.NewGuid().ToString("N"));
    private readonly ConfigurationStore _store;
    private readonly CursorImportService _service;

    public CursorImportServiceTests()
    {
        Directory.CreateDirectory(_root);
        _store = new ConfigurationStore(_root);
        _service = new CursorImportService(_store);
    }

    [Fact]
    public void ImportsPngWithCenteredHotspot()
    {
        var theme = ImportFile("cursor.png", PngBytes);

        AssertImportedPng(theme);
        Assert.Equal(0.5, theme.HotspotX);
        Assert.Equal(0.5, theme.HotspotY);
    }

    [Fact]
    public void ImportsCurAndReadsDirectoryHotspot()
    {
        var theme = ImportFile("cursor.cur", CreateCur(PngBytes, 4, 12, 16, 16));

        AssertImportedPng(theme);
        Assert.Equal(0.25, theme.HotspotX);
        Assert.Equal(0.75, theme.HotspotY);
    }

    [Fact]
    public void ImportsFirstAniCursorFrame()
    {
        var cur = CreateCur(PngBytes, 2, 6, 8, 8);
        var theme = ImportFile("cursor.ani", CreateAni(cur));

        AssertImportedPng(theme);
    }

    [Theory]
    [InlineData("skin.osk")]
    [InlineData("skin.zip")]
    public void ImportsOsuArchivesWithAvailableButDisabledHighResolutionTrail(string fileName)
    {
        var path = Path.Combine(_root, fileName);
        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "cursor.png", PngBytes);
            WriteEntry(archive, "hd/cursor@2x.png", PngBytes);
            WriteEntry(archive, "cursortrail@2x.png", PngBytes);
        }

        var theme = _service.Import(path);

        AssertImportedPng(theme);
        Assert.True(File.Exists(theme.TrailAssetPath));
        Assert.Equal(0, theme.TrailLength);
        Assert.Equal(0, theme.TrailDurationMs);
    }

    [Fact]
    public void ImportsHoloCursorMetadata()
    {
        var path = Path.Combine(_root, "licensed.holocursor");
        var manifest = new CursorPackManifest
        {
            Name = "Licensed cursor",
            Author = "Artist",
            SourceUrl = "https://example.invalid/source",
            License = "CC-BY-4.0",
            BaseImage = "cursor.png",
            HotspotX = 0.2,
            HotspotY = 0.8
        };
        using (var image = new MemoryStream(PngBytes))
        {
            CursorPack.Write(path, manifest, image, null);
        }

        var theme = _service.Import(path);

        AssertImportedPng(theme);
        Assert.Equal("Artist", theme.Author);
        Assert.Equal("CC-BY-4.0", theme.License);
        Assert.Equal(0.2, theme.HotspotX);
        Assert.Equal(0.8, theme.HotspotY);
    }

    private CursorTheme ImportFile(string fileName, byte[] bytes)
    {
        var path = Path.Combine(_root, fileName);
        File.WriteAllBytes(path, bytes);
        return _service.Import(path);
    }

    private static void AssertImportedPng(CursorTheme theme)
    {
        Assert.Equal(CursorShape.Imported, theme.Shape);
        Assert.True(File.Exists(theme.AssetPath));
        var signature = File.ReadAllBytes(theme.AssetPath!).Take(8).ToArray();
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, signature);
    }

    private static byte[] CreateCur(byte[] png, ushort hotspotX, ushort hotspotY, byte width, byte height)
    {
        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output);
        writer.Write((ushort)0);
        writer.Write((ushort)2);
        writer.Write((ushort)1);
        writer.Write(width);
        writer.Write(height);
        writer.Write((byte)0);
        writer.Write((byte)0);
        writer.Write(hotspotX);
        writer.Write(hotspotY);
        writer.Write(png.Length);
        writer.Write(22);
        writer.Write(png);
        return output.ToArray();
    }

    private static byte[] CreateAni(byte[] cursor)
    {
        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output);
        writer.Write("RIFF"u8.ToArray());
        writer.Write(4 + 8 + cursor.Length + (cursor.Length & 1));
        writer.Write("ACON"u8.ToArray());
        writer.Write("icon"u8.ToArray());
        writer.Write(cursor.Length);
        writer.Write(cursor);
        if ((cursor.Length & 1) != 0)
        {
            writer.Write((byte)0);
        }
        return output.ToArray();
    }

    private static void WriteEntry(ZipArchive archive, string name, byte[] bytes)
    {
        var entry = archive.CreateEntry(name);
        using var stream = entry.Open();
        stream.Write(bytes);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }
}
