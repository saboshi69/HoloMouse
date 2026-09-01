using System.IO.Compression;
using System.Text.Json;

namespace HoloMouse.Core;

public sealed record ImportCandidate(
    string DisplayName,
    byte[] ImageBytes,
    byte[]? TrailBytes,
    CursorPackManifest Manifest,
    string Extension);

public static class CursorPack
{
    public const long MaxArchiveBytes = 50L * 1024 * 1024;
    public const long MaxExpandedBytes = 100L * 1024 * 1024;
    public const int MaxEntries = 128;

    public static ImportCandidate Read(string path)
    {
        var fileInfo = new FileInfo(path);
        if (!fileInfo.Exists)
        {
            throw new FileNotFoundException("Cursor file was not found.", path);
        }

        if (fileInfo.Length > MaxArchiveBytes)
        {
            throw new InvalidDataException("Cursor file exceeds the 50 MB safety limit.");
        }

        var extension = fileInfo.Extension.ToLowerInvariant();
        return extension switch
        {
            ".osk" or ".zip" or ".holocursor" => ReadArchive(path, extension),
            ".png" or ".cur" or ".ani" => new ImportCandidate(
                Path.GetFileNameWithoutExtension(path),
                File.ReadAllBytes(path),
                null,
                new CursorPackManifest
                {
                    Name = Path.GetFileNameWithoutExtension(path),
                    BaseImage = Path.GetFileName(path),
                    HotspotX = extension == ".png" ? 0.5 : 0,
                    HotspotY = extension == ".png" ? 0.5 : 0
                },
                extension),
            _ => throw new InvalidDataException("Supported cursor formats are PNG, CUR, ANI, OSK, ZIP, and .holocursor.")
        };
    }

    public static void Write(string path, CursorPackManifest manifest, Stream baseImage, Stream? trailImage)
    {
        manifest.FormatVersion = 1;
        using var file = File.Create(path);
        using var archive = new ZipArchive(file, ZipArchiveMode.Create);
        var manifestEntry = archive.CreateEntry("manifest.json", CompressionLevel.Optimal);
        using (var stream = manifestEntry.Open())
        {
            JsonSerializer.Serialize(stream, manifest, ConfigurationStore.CreateJsonOptions());
        }

        WriteEntry(archive, manifest.BaseImage, baseImage);
        if (trailImage is not null && !string.IsNullOrWhiteSpace(manifest.TrailImage))
        {
            WriteEntry(archive, manifest.TrailImage, trailImage);
        }
    }

    private static ImportCandidate ReadArchive(string path, string extension)
    {
        using var file = File.OpenRead(path);
        using var archive = new ZipArchive(file, ZipArchiveMode.Read, leaveOpen: false);
        if (archive.Entries.Count > MaxEntries)
        {
            throw new InvalidDataException("Cursor archive contains too many entries.");
        }

        long expandedBytes = 0;
        foreach (var entry in archive.Entries)
        {
            ValidateEntryName(entry.FullName);
            expandedBytes = checked(expandedBytes + entry.Length);
            if (expandedBytes > MaxExpandedBytes)
            {
                throw new InvalidDataException("Cursor archive expands beyond the 100 MB safety limit.");
            }
        }

        CursorPackManifest? manifest = null;
        var manifestEntry = FindEntry(archive, "manifest.json");
        if (manifestEntry is not null)
        {
            using var stream = manifestEntry.Open();
            manifest = JsonSerializer.Deserialize<CursorPackManifest>(stream, ConfigurationStore.CreateJsonOptions())
                       ?? throw new InvalidDataException("Cursor pack manifest is empty.");
            if (manifest.FormatVersion != 1)
            {
                throw new InvalidDataException($"Unsupported cursor pack format version {manifest.FormatVersion}.");
            }
        }

        manifest ??= new CursorPackManifest
        {
            Name = Path.GetFileNameWithoutExtension(path),
            BaseImage = SelectOsuCursor(archive)?.FullName
                        ?? throw new InvalidDataException("Archive does not contain cursor@2x.png or cursor.png."),
            TrailImage = SelectOsuTrail(archive)?.FullName,
            HotspotX = 0.5,
            HotspotY = 0.5
        };

        ValidateEntryName(manifest.BaseImage);
        var imageEntry = FindEntry(archive, manifest.BaseImage)
                         ?? throw new InvalidDataException("The cursor image named by the manifest is missing.");
        var trailEntry = string.IsNullOrWhiteSpace(manifest.TrailImage)
            ? null
            : FindEntry(archive, manifest.TrailImage);

        return new ImportCandidate(
            string.IsNullOrWhiteSpace(manifest.Name) ? Path.GetFileNameWithoutExtension(path) : manifest.Name,
            ReadEntry(imageEntry),
            trailEntry is null ? null : ReadEntry(trailEntry),
            manifest,
            extension);
    }

    private static ZipArchiveEntry? SelectOsuCursor(ZipArchive archive) =>
        FindFileName(archive, "cursor@2x.png") ?? FindFileName(archive, "cursor.png");

    private static ZipArchiveEntry? SelectOsuTrail(ZipArchive archive) =>
        FindFileName(archive, "cursortrail@2x.png") ?? FindFileName(archive, "cursortrail.png");

    private static ZipArchiveEntry? FindEntry(ZipArchive archive, string name) =>
        archive.Entries.FirstOrDefault(x =>
            string.Equals(x.FullName.Replace('\\', '/'), name.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase));

    private static ZipArchiveEntry? FindFileName(ZipArchive archive, string name) =>
        archive.Entries.FirstOrDefault(x =>
            string.Equals(Path.GetFileName(x.FullName), name, StringComparison.OrdinalIgnoreCase));

    private static void ValidateEntryName(string name)
    {
        var normalized = name.Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(normalized) ||
            normalized.StartsWith('/') ||
            normalized.Contains(':') ||
            normalized.Split('/').Any(part => part == ".."))
        {
            throw new InvalidDataException("Cursor archive contains an unsafe path.");
        }
    }

    private static byte[] ReadEntry(ZipArchiveEntry entry)
    {
        if (entry.Length > MaxArchiveBytes)
        {
            throw new InvalidDataException("Cursor asset exceeds the 50 MB safety limit.");
        }

        using var stream = entry.Open();
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    }

    private static void WriteEntry(ZipArchive archive, string name, Stream source)
    {
        ValidateEntryName(name);
        var entry = archive.CreateEntry(name, CompressionLevel.Optimal);
        using var destination = entry.Open();
        source.CopyTo(destination);
    }
}
