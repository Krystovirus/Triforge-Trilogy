using System;
using Triforge.Api;

namespace FirstQuest;

// The host's world registry and save-file callbacks still use the extension API.
// Only this fixed adapter knows about it. A profile starts the session directly.
internal sealed class WorldLifecycle(WorldSession session) : Mod
{
    internal WorldSession Session => session;
    public override string Id => "FirstQuest";
    public override string Name => "The Legend of Zelda (1986)";
    public override Version Version => new(1, 0, 0);
    public override string Author => "Triforge Trilogy / cloudhaacker";
    public override string Description => "Native first quest from the profile cartridge.";
    public override void LoadServer(ModServer server) { }
    public override void Load(ModContext context) => session.Load(context);
    public override void OnSaving(ModFileData data) => session.OnSaving(data);
}
