using System.IO.Compression;
using Serilog;

namespace GamePad.Business.Game;

public sealed record RecentSession(string Rom, string Patch, DateTime Saved, string? Preview)
{
    public static RecentSession? Read(string archive, string? previewPath = null, string? expectedRom = null)
    {
        if (!File.Exists(archive)) return null;
        try
        {
            var saved = File.GetLastWriteTimeUtc(archive);
            using var zip = ZipFile.OpenRead(archive);
            var info = zip.GetEntry("RomInfo.txt");
            if (info == null || info.Length > 64 * 1024 || zip.GetEntry("Savestate.mss") == null)
                return null;
            using var reader = new StreamReader(info.Open());
            reader.ReadLine();
            var rom = reader.ReadLine();
            var patch = reader.ReadLine() ?? "";
            if (string.IsNullOrEmpty(rom) || !Path.IsPathFullyQualified(rom) ||
                (expectedRom != null && !string.Equals(rom, expectedRom, StringComparison.OrdinalIgnoreCase)))
                return null;

            string? image = null;
            if (previewPath != null && zip.GetEntry("Screenshot.png") is { Length: > 8 and <= 8388608 } png)
            {
                if (!File.Exists(previewPath) || File.GetLastWriteTimeUtc(previewPath) != saved)
                {
                    using var data = png.Open();
                    var bytes = new byte[png.Length];
                    data.ReadExactly(bytes);
                    if (!bytes.AsSpan().StartsWith(new byte[] {137,80,78,71,13,10,26,10}))
                        return new(rom, patch, saved, null);
                    AtomicFile.Write(previewPath, bytes);
                    File.SetLastWriteTimeUtc(previewPath, saved);
                }
                image = previewPath;
            }
            return new(rom, patch, saved, image);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException)
        {
            Log.Warning(ex, "Cannot read Mesen session {File}", archive);
            return null;
        }
    }
}
