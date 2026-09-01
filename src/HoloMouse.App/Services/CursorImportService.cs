using System.IO;
using System.Text;
using System.Windows.Media.Imaging;
using HoloMouse.Core;

namespace HoloMouse.App.Services;

public sealed class CursorImportService(ConfigurationStore store)
{
    public CursorTheme Import(string path)
    {
        var candidate = CursorPack.Read(path);
        Directory.CreateDirectory(store.AssetsDirectory);
        var assetId = Guid.NewGuid();
        var basePath = Path.Combine(store.AssetsDirectory, assetId + ".png");
        var trailPath = candidate.TrailBytes is null
            ? null
            : Path.Combine(store.AssetsDirectory, assetId + "-trail.png");

        var imageBytes = candidate.Extension == ".ani"
            ? ExtractFirstAniFrame(candidate.ImageBytes)
            : candidate.ImageBytes;
        var hotspot = candidate.Extension == ".cur" ? ReadCurHotspot(imageBytes) : null;
        SaveAsPng(imageBytes, basePath);
        if (candidate.TrailBytes is not null && trailPath is not null)
        {
            SaveAsPng(candidate.TrailBytes, trailPath);
        }

        return new CursorTheme
        {
            Name = candidate.DisplayName,
            Shape = CursorShape.Imported,
            AssetPath = basePath,
            TrailAssetPath = trailPath,
            Size = 56,
            HotspotX = hotspot?.X ?? candidate.Manifest.HotspotX,
            HotspotY = hotspot?.Y ?? candidate.Manifest.HotspotY,
            FillColor = "#FFFFFFFF",
            OutlineColor = "#FF030712",
            OutlineWidth = 3,
            GlowColor = "#FF00E5FF",
            GlowRadius = 10,
            GlowIntensity = 0.85,
            TrailLength = trailPath is null ? 0 : 12,
            TrailDurationMs = trailPath is null ? 0 : 180,
            Author = candidate.Manifest.Author,
            SourceUrl = candidate.Manifest.SourceUrl,
            License = candidate.Manifest.License
        };
    }

    public void Export(CursorTheme theme, string path)
    {
        if (string.IsNullOrWhiteSpace(theme.AssetPath) || !File.Exists(theme.AssetPath))
        {
            throw new InvalidOperationException("Only imported themes with a local image can be exported as a cursor pack.");
        }

        var manifest = new CursorPackManifest
        {
            Name = theme.Name,
            Author = theme.Author,
            SourceUrl = theme.SourceUrl,
            License = theme.License,
            BaseImage = "cursor.png",
            TrailImage = File.Exists(theme.TrailAssetPath) ? "cursortrail.png" : null,
            HotspotX = theme.HotspotX,
            HotspotY = theme.HotspotY
        };
        using var image = File.OpenRead(theme.AssetPath);
        using var trail = File.Exists(theme.TrailAssetPath) ? File.OpenRead(theme.TrailAssetPath) : null;
        CursorPack.Write(path, manifest, image, trail);
    }

    private static void SaveAsPng(byte[] bytes, string outputPath)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        BitmapDecoder decoder;
        try
        {
            decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        }
        catch (Exception ex) when (ex is NotSupportedException or FileFormatException)
        {
            var embeddedPng = TryExtractCurPng(bytes);
            if (embeddedPng is null)
            {
                throw new InvalidDataException("Windows could not decode this cursor image.", ex);
            }
            stream.Position = 0;
            using var pngStream = new MemoryStream(embeddedPng, writable: false);
            decoder = BitmapDecoder.Create(pngStream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        }

        if (decoder.Frames.Count == 0)
        {
            throw new InvalidDataException("Cursor image has no frames.");
        }
        var frame = decoder.Frames[0];
        if (frame.PixelWidth is <= 0 or > 4096 || frame.PixelHeight is <= 0 or > 4096)
        {
            throw new InvalidDataException("Cursor dimensions must be between 1 and 4096 pixels.");
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(frame));
        var tempPath = outputPath + ".tmp";
        using (var output = File.Create(tempPath))
        {
            encoder.Save(output);
        }
        File.Move(tempPath, outputPath, overwrite: true);
    }

    private static (double X, double Y)? ReadCurHotspot(byte[] bytes)
    {
        if (bytes.Length < 22 || BitConverter.ToUInt16(bytes, 0) != 0 || BitConverter.ToUInt16(bytes, 2) != 2)
        {
            return null;
        }
        var width = bytes[6] == 0 ? 256 : bytes[6];
        var height = bytes[7] == 0 ? 256 : bytes[7];
        var x = BitConverter.ToUInt16(bytes, 10);
        var y = BitConverter.ToUInt16(bytes, 12);
        return (Math.Clamp(x / (double)width, 0, 1), Math.Clamp(y / (double)height, 0, 1));
    }

    private static byte[] ExtractFirstAniFrame(byte[] bytes)
    {
        if (bytes.Length < 12 || Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF" ||
            Encoding.ASCII.GetString(bytes, 8, 4) != "ACON")
        {
            throw new InvalidDataException("ANI file has an invalid RIFF header.");
        }

        for (var index = 12; index + 8 <= bytes.Length; index++)
        {
            var chunk = Encoding.ASCII.GetString(bytes, index, 4);
            if (chunk == "icon")
            {
                var length = BitConverter.ToInt32(bytes, index + 4);
                if (length > 0 && index + 8L + length <= bytes.Length)
                {
                    var frame = bytes.AsSpan(index + 8, length);
                    if (frame.Length >= 6 && frame[0] == 0 && frame[1] == 0)
                    {
                        return frame.ToArray();
                    }
                }
            }
        }

        throw new InvalidDataException("ANI file does not contain a cursor frame.");
    }

    private static byte[]? TryExtractCurPng(byte[] bytes)
    {
        if (bytes.Length < 22 || BitConverter.ToUInt16(bytes, 0) != 0)
        {
            return null;
        }
        var count = Math.Min(BitConverter.ToUInt16(bytes, 4), (ushort)64);
        for (var i = 0; i < count; i++)
        {
            var entry = 6 + i * 16;
            if (entry + 16 > bytes.Length)
            {
                break;
            }
            var length = BitConverter.ToInt32(bytes, entry + 8);
            var offset = BitConverter.ToInt32(bytes, entry + 12);
            if (length > 8 && offset >= 0 && offset + (long)length <= bytes.Length &&
                bytes[offset] == 0x89 && bytes[offset + 1] == 0x50 && bytes[offset + 2] == 0x4E && bytes[offset + 3] == 0x47)
            {
                return bytes.AsSpan(offset, length).ToArray();
            }
        }
        return null;
    }
}
