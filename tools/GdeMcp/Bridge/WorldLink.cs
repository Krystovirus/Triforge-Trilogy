using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;

namespace GdeMcp.Bridge;

/// <summary>
/// The GD Editor of the world open: this same program, started once more with --world FOLDER, holds the editor's window without showing
/// it (WorldHost). The world's tools are sent on to it and its answers given back. One world at a time; it ends with the server.
/// </summary>
internal static class WorldLink
{
    private static Process s_child;
    private static StreamWriter s_to;
    private static StreamReader s_from;
    private static readonly Queue<string> s_said = new();
    private static int s_id;
    /// <summary>In a call's _meta: the project open now (it may have been opened after the world).</summary>
    public const string ProjectKey = "gde/project";

    /// <summary>The world's folder; null: none is open.</summary>
    public static string Folder { get; private set; }
    public static bool Running => s_child is { HasExited: false };
    public static int Pid => Running ? s_child.Id : 0;

    public static void Open(string folder)
    {
        Close();
        string me = Environment.ProcessPath, dll = Path.Combine(AppContext.BaseDirectory, "gde-mcp.dll");
        var p = new ProcessStartInfo(me) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true, StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        if (Path.GetFileNameWithoutExtension(me).Equals("dotnet", StringComparison.OrdinalIgnoreCase)) p.ArgumentList.Add(dll);
        foreach (string a in Settings.Given.Concat(new[] { "--world", folder }).Concat(Project.IsOpen ? new[] { "--project", Project.Folder } : Array.Empty<string>())) p.ArgumentList.Add(a);
        s_said.Clear();
        s_child = Process.Start(p);
        s_child.ErrorDataReceived += (_, e) => { if (e.Data == null) return; lock (s_said) { s_said.Enqueue(e.Data); while (s_said.Count > 40) s_said.Dequeue(); } Console.Error.WriteLine("editor: " + e.Data); };
        s_child.BeginErrorReadLine();
        (s_to, s_from, Folder) = (s_child.StandardInput, s_child.StandardOutput, folder);
        s_to.AutoFlush = true;
    }

    public static void Close()
    {
        if (s_child == null) return;
        try { s_to.Close(); if (!s_child.WaitForExit(8000)) s_child.Kill(true); } catch (Exception e) when (e is InvalidOperationException or IOException) { }
        s_child.Dispose();
        (s_child, Folder) = (null, null);
    }

    /// <summary>A tool's call sent on; what it answered (tools/call's result).</summary>
    public static JsonObject Call(string tool, JsonObject args)
    {
        if (s_child == null) throw new ToolException("No world is open. world_create makes one, world_open opens one (with no folder it lists them).");
        int id = ++s_id;
        try
        {
            s_to.WriteLine(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = tool, ["arguments"] = args.DeepClone(), ["_meta"] = new JsonObject { [ProjectKey] = Project.IsOpen ? Project.Folder : null } } }.ToJsonString(Rpc.Json));
            while (s_from.ReadLine() is { } line)
                if (JsonNode.Parse(line) is JsonObject o && (int?)o["id"] == id)
                    return o["result"] is JsonObject r ? (JsonObject)r.DeepClone() : throw new ToolException((string)o["error"]?["message"] ?? "The editor gave no answer.");
        }
        catch (IOException) { }
        string said; lock (s_said) said = string.Join("\n", s_said.TakeLast(12));
        Close();
        throw new ToolException("The editor stopped. Open the world again with world_open: what was not saved is offered back.\n" + said);
    }
}
