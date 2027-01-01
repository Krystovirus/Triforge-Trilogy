using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The interface, inside the program (its resources ui/...: never files beside it). The page is given to the web view
/// whole, its style, script and logo in it (<see cref="Page"/>: the start screen shows the logo at once); the font it
/// asks through the bridge (<see cref="Read"/>, only the interface's own resources).
/// </summary>
internal static class Assets
{
    // (a resource in a folder of ui/ may be named with a backslash, as the build saw its folder)
    private static Stream Open(string name) =>
        Assembly.GetExecutingAssembly().GetManifestResourceStream("ui/" + name)
        ?? Assembly.GetExecutingAssembly().GetManifestResourceStream("ui/" + name.Replace('/', '\\'));

    private static string Text(string name)
    {
        using var s = Open(name) ?? throw new FileNotFoundException(name);
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    private static byte[] Bytes(string name)
    {
        using var s = Open(name);
        if (s == null)
            return null;
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    /// <summary>The most a page may weigh, in bytes: Windows' web view shows nothing of one too big, with no error (31/12/2026: 1.40 MB opened, 1.60 MB stayed
    /// white; it makes an address of 2 MB at most of it, in base64).</summary>
    internal const int MostOfPage = 1_400_000;

    /// <summary>
    /// index.html with app.css, app.js and the logo inside it (the tests' mock.js left out). phone: a touch screen's
    /// pages (phone.css, phone.js) with them; a computer's has the controller (pad.js: Android gives one as keys).
    /// </summary>
    public static string Page(bool phone = false)
    {
        // the page has its look from its first moment (app.js: applyLook, when it is changed)
        string look = Model.LauncherSettings.Current.Look;
        string classes = string.Join(' ', new[] { phone ? "android" : "", look }).Trim();
        string logo = Bytes("img/logo.png") is { } b ? "data:image/png;base64," + Convert.ToBase64String(b) : "";
        return Text("index.html")
            .Replace("<link rel=\"stylesheet\" href=\"app.css\">", "<style>\n" + Text("app.css") + "\n</style>")
            .Replace("<link rel=\"stylesheet\" href=\"phone.css\">", phone ? "<style>\n" + Text("phone.css") + "\n</style>" : "")
            .Replace("<script src=\"phone.js\"></script>", phone ? "<script>\n" + Text("phone.js").Replace("</script", "<\\/script") + "\n</script>" : "")
            .Replace("<link rel=\"stylesheet\" href=\"new.css\">", "<style>\n" + WithPictures(Text("new.css")) + "\n</style>")
            .Replace("<link rel=\"stylesheet\" href=\"light.css\">", "<style>\n" + Text("light.css") + "\n</style>")
            .Replace("<html lang=\"en\">", classes.Length != 0 ? $"<html lang=\"en\" class=\"{classes}\">" : "<html lang=\"en\">")
            .Replace("<script src=\"mock.js\" onerror=\"this.remove()\"></script>", "")
            .Replace("<script src=\"app.js\"></script>", "<script>\n" + Text("app.js").Replace("</script", "<\\/script") + "\n</script>")
            .Replace("<script src=\"saves.js\"></script>", "<script>\n" + Text("saves.js").Replace("</script", "<\\/script") + "\n</script>")
            .Replace("<script src=\"scene.js\"></script>", phone ? "" : "<script>\n" + Text("scene.js").Replace("</script", "<\\/script") + "\n</script>")
            .Replace("<script src=\"effects.js\"></script>", "<script>\n" + Text("effects.js").Replace("</script", "<\\/script") + "\n</script>")
            .Replace("<script src=\"pad.js\"></script>", phone ? "" : "<script>\n" + Text("pad.js").Replace("</script", "<\\/script") + "\n</script>")
            .Replace("__LOGO__", logo);
    }

    /// <summary>The page a file is sent from, to a TV (<see cref="SentFiles"/>), its texts still to be put in.</summary>
    public static string SendPage() =>
        Text("send.html").Replace("{{logo}}", "data:image/png;base64," + Convert.ToBase64String(Bytes("img/logo.png") ?? Array.Empty<byte>()));

    // A style with its small pictures and its font in it.
    private static string WithPictures(string css) => Regex.Replace(css, @"url\(((?:img|fonts)/[^)]+)\)", m =>
        Bytes(m.Groups[1].Value) is { } b ? $"url(data:{TypeOf(m.Groups[1].Value)};base64,{Convert.ToBase64String(b)})" : "none");

    private static string TypeOf(string name) => Path.GetExtension(name).ToLowerInvariant() switch
    {
        ".png" => "image/png", ".ttf" => "font/ttf", ".jpg" => "image/jpeg", ".webp" => "image/webp", _ => "application/octet-stream",
    };

    /// <summary>One of the interface's resources (img/..., fonts/...) as base64 with its type, or null.</summary>
    public static object Read(string name)
    {
        if (string.IsNullOrEmpty(name) || name.Contains("..") || !(name.StartsWith("img/") || name.StartsWith("fonts/")))
            return null;
        if (Bytes(name) is not { } bytes)
            return null;
        string type = TypeOf(name);
        return new { type, base64 = Convert.ToBase64String(bytes) };
    }
}
