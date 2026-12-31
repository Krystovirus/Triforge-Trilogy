using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Modding;

namespace Triforge.Api;

public sealed partial class ModContext
{
    private Func<byte[]> _save;
    private Action<byte[]> _load;

    /// <summary>
    /// A block of bytes of the mod's in every state of the game: the save states, going back in time, replays, a game played by several on the
    /// same network. For a mod that has a whole state of its own (another game, a simulation). What belongs to the game file is
    /// <see cref="FileData"/>'s.
    /// <para>
    /// Going back in time asks for it about ten times a second: keep <paramref name="save"/> quick, and the same length each time when
    /// possible (what did not change is then kept once).
    /// </para>
    /// </summary>
    /// <param name="save">Gives the bytes as they are now: a new array, not one changed later. Null: nothing to keep.</param>
    /// <param name="load">Puts them back, before the game's next frame. Null: that state has none (made without the mod).</param>
    /// <example><code>
    /// var world = new byte[4096];
    /// context.KeepState(() => (byte[])world.Clone(), bytes => { if (bytes != null) bytes.CopyTo(world, 0); });
    /// </code></example>
    public void KeepState(Func<byte[]> save, Action<byte[]> load) =>
        (_save, _load) = (save ?? throw new ArgumentNullException(nameof(save)), load ?? throw new ArgumentNullException(nameof(load)));

    /// <summary>The mods' blocks as they are now, by the mods' ids; null: none.</summary>
    internal static Dictionary<string, byte[]> KeptStates()
    {
        Dictionary<string, byte[]> all = null;
        foreach (var c in ModLoader.Contexts.Where(c => c._save != null))
            try
            {
                if (c._save() is { } bytes)
                    (all ??= new())[c.Mod.Id] = bytes;
            }
            catch (Exception ex) { ModLog.Error(c.Mod, "KeepState, saving", ex); }
        return all;
    }

    /// <summary>A state is put back: each mod is given its block.</summary>
    internal static void PutBackStates(Dictionary<string, byte[]> all)
    {
        foreach (var c in ModLoader.Contexts.Where(c => c._load != null))
            try { c._load(all != null && all.TryGetValue(c.Mod.Id, out byte[] bytes) ? bytes : null); }
            catch (Exception ex) { ModLog.Error(c.Mod, "KeepState, loading", ex); }
    }
}
