using System.IO.Compression;
using HoloMouse.Core;

namespace HoloMouse.Core.Tests;

public sealed class CursorPackTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "HoloMousePackTests", Guid.NewGuid().ToString("N"));

    public CursorPackTests() => Directory.CreateDirectory(_root);

    [Fact]
    public void OsuArchivePrefersHighResolutionCursorAndTrail()
    {
        var path = Path.Combine(_root, "skin.osk");
        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "cursor.png", [1]);
            WriteEntry(archive, "folder/cursor@2x.png", [2]);
            WriteEntry(archive, "cursortrail.png", [3]);
            WriteEntry(archive, "cursortrail@2x.png", [4]);
        }

        var candidate = CursorPack.Read(path);

        Assert.Equal(new byte[] { 2 }, candidate.ImageBytes);
        Assert.Equal(new byte[] { 4 }, candidate.TrailBytes);
        Assert.Equal(0.5, candidate.Manifest.HotspotX);
    }

    [Fact]
    public void ArchiveRejectsTraversalEntry()
    {
        var path = Path.Combine(_root, "unsafe.zip");
        using (var archive = ZipFile.Open(path, ZipArchiveMode.Create))
        {
            WriteEntry(archive, "../cursor.png", [1, 2, 3]);
        }

        Assert.Throws<InvalidDataException>(() => CursorPack.Read(path));
    }

    [Fact]
    public void HoloCursorRoundTripsManifestAndAssets()
    {
        var path = Path.Combine(_root, "pack.holocursor");
        var manifest = new CursorPackManifest
        {
            Name = "Test cursor",
            Author = "Tester",
            BaseImage = "cursor.png",
            TrailImage = "cursortrail.png",
            HotspotX = 0.25,
            HotspotY = 0.75
        };
        using var image = new MemoryStream([10, 20]);
        using var trail = new MemoryStream([30, 40]);
        CursorPack.Write(path, manifest, image, trail);

        var result = CursorPack.Read(path);

        Assert.Equal("Test cursor", result.Manifest.Name);
        Assert.Equal("Tester", result.Manifest.Author);
        Assert.Equal(new byte[] { 10, 20 }, result.ImageBytes);
        Assert.Equal(new byte[] { 30, 40 }, result.TrailBytes);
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
