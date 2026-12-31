using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Triforge.Api;
using Triforge.ZeldaGame;

namespace Probe;

/// <summary>
/// Save states made and loaded by the trials (slot 9). PSTATECHECK=1: what the port keeps outside the console's memory
/// (PortState's classes) is noted as a state is saved and compared as it is loaded; 'states' lines name each static that
/// did not come back, and whether it is what the game had just before the load (then the state does not hold it).
/// </summary>
internal static class ProbeStates
{
    private const BindingFlags kPrivate = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public;
    private static Dictionary<string, byte[]> s_saved;
    private static ModContext s_ctx;
    private static ZeldaRtl.GameSnapshot s_memory;

    public static void Start(ModContext ctx) => s_ctx = Game.Launch.Get("PSTATECHECK") == "1" ? ctx : null;

    public static void Save()
    {
        if (Game.Launch.Get("PSTATEMEM") == "1")   // (in memory, whole: as going back in time and replays have it)
            s_memory = ZeldaRtl.CaptureState();
        else
            ZeldaRtl.SaveLoadSlot(ZeldaRtl.kSaveLoad_Save, 9);
        if (s_ctx != null)
            s_saved = Statics();
    }

    public static void Load()
    {
        var before = s_ctx != null && s_saved != null ? Statics() : null;
        if (s_memory != null)
            ZeldaRtl.RestoreState(s_memory);
        else
            ZeldaRtl.SaveLoadSlot(ZeldaRtl.kSaveLoad_Load, 9);
        if (before == null)
            return;
        var now = Statics();
        int n = 0;
        foreach (var (name, was) in s_saved)
            if (!was.AsSpan().SequenceEqual(now[name]))
            {
                n++;
                s_ctx.Log($"states {name}: {was.Length} bytes as saved, {now[name].Length} now{(now[name].AsSpan().SequenceEqual(before[name]) ? ", as just before the load" : "")}");
            }
        s_ctx.Log($"states: {s_saved.Count} statics, {n} not as they were saved");
    }

    private static Dictionary<string, byte[]> Statics()
    {
        var t = typeof(PortState);
        var fields = (List<FieldInfo>)t.GetMethod("Fields", kPrivate).Invoke(null, null);
        var roots = t.GetMethod("Roots", kPrivate).Invoke(null, null);
        var writer = t.GetNestedType("Writer", BindingFlags.NonPublic);
        var value = writer.GetMethod("Value", kPrivate);
        var all = new Dictionary<string, byte[]>();
        foreach (var f in fields)
        {
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            value.Invoke(Activator.CreateInstance(writer, w, roots), new[] { f.GetValue(null), f.FieldType });
            w.Flush();
            all[f.DeclaringType.Name + "." + f.Name] = ms.ToArray();
        }
        return all;
    }
}
