using System;
using System.IO;
using System.IO.Compression;

namespace Triforge.Launcher.Shell;

/// <summary>What the page draws the home page's moving scene from (ui/scene.js), as it asks for it: the player's own title screen, read by the game
/// when their ROM was added, and Triforge's far mountain.</summary>
internal static class HomeScene
{
    private const int kLake = 544 * 224 * 4, kNoise = 258 * 258 * 4, kRidge = 1024 * 176;

    public static object Read(string file)
    {
        try
        {
            using var packed = new GZipStream(File.OpenRead(file), CompressionMode.Decompress);
            string part(int size)
            {
                var bytes = new byte[size];
                packed.ReadExactly(bytes);
                return Convert.ToBase64String(bytes);
            }
            string lake = part(kLake), noise = part(kNoise);
            return new { lake, noise, ridge = Ridge() };
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException) { return null; }
    }

    // (packed as the scene is: one byte a dot)
    private static string Ridge()
    {
        using var s = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("ui/img/ridge.gz")
            ?? System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("ui/img\\ridge.gz");
        using var packed = new GZipStream(s, CompressionMode.Decompress);
        var bytes = new byte[kRidge];
        packed.ReadExactly(bytes);
        return Convert.ToBase64String(bytes);
    }
}
