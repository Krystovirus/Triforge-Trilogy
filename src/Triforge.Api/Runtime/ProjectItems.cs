using System;
using System.Collections.Generic;
using System.IO;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>
/// A project's own items (GD Editor 2, phase 6; the database's Items page, "items"): each with its icon, its name and
/// what it does - one of the game's gestures (an arrow, a bomb, the fire rod's or the ice rod's shot, a Somaria
/// block, a blast in front of Link) or a common event of the project's - used on Y as a mod's item (the item menu's
/// pages after the game's). Events give and take them ("ownitem").
/// </summary>
internal static class ProjectItems
{
    /// <summary>The project, as the owner of its items (no mod: it is never loaded as one).</summary>
    private sealed class ProjectOwner : Mod
    {
        public override string Id => "Project";
        public override string Name => "The project";
        public override Version Version => new(1, 0);
        public override void Load(ModContext context) { }
        public override void LoadServer(ModServer server) { }
    }

    internal sealed class Item : ModItemType
    {
        public int Number;
        public string Label = "", Does = "", IconFile;
        public int Magic, Common;
        public ItemEffect Effect;
        public ItemParts Parts;
        public ItemPalette Palette;
        internal ModImage CastArt;
        internal Companion Ally;
        private ModImage _icon;
        private ModWeapon _weapon;
        private Tool _groundTool;
        private static readonly Tool Gather = new("item-gather", "Gather") { Works = ToolWork.Collect };

        public override string Id => $"Own{Number}";
        public override string Name => Label;
        public override int MagicCost => Ally?.IsWithLink == true && string.IsNullOrEmpty(Does) &&
            Parts is { Summon.WhileEquipped: false, Stroke: ItemStroke.None, Terrain: ToolWork.None, GatherRadius: 0, Hearts: 0, Magic: 0 } ? 0 : Magic;
        public override int Cooldown => Does == "effect" && Effect != null ? Effect.Cooldown : base.Cooldown;
        public override ModImage Icon => _icon ??= Painted(LoadIcon());
        internal ModImage Painted(ModImage image) => Palette?.Apply(image) ?? image;
        private Recolor _nativeColors;
        internal Recolor NativeColors => Palette?.Colors?.Count > 0 ? _nativeColors ??= new Recolor(Palette.Map) : null;

        private ModImage LoadIcon()
        {
            try { if (IconFile != null && File.Exists(IconFile)) return ModImage.Load(IconFile, 16, 16); }
            catch (Exception e) { Game.Log.Write("database", $"{IconFile}: icon not read ({e.Message})"); }
            return Art.Menu(Does, Effect, Parts) ?? new ModImage(16, 16, Does == "effect" && Effect != null ? ItemEffectArt.InventoryFrame(Effect) : DefaultIconPixels());
        }

        public override void Use(ItemUse use)
        {
            bool afterHook = Parts is { Stroke: not ItemStroke.None } && Does == "effect" && Effect?.Shape == ItemCast.Hook;
            Ancilla shot = null;
            switch (Does)
            {
                case "effect":
                    if (Effect != null) ItemEffectRunner.Cast(this, use, afterHook ? Strike : null);
                    break;
                case "arrow": shot = Game.Effects.ShootArrowWithoutBow(); break;
                case "bomb": shot = Game.Effects.PlaceBomb(); break;
                case "firerod": shot = Game.Effects.ShootFireRod(); break;
                case "icerod": shot = Game.Effects.ShootIceRod(); break;
                case "somaria": shot = Game.Effects.MakeSomariaBlock(); break;
                case "blast": shot = Game.Effects.BigBlast(use.X + 8 + use.StepX * 24, use.Y + 8 + use.StepY * 24); break;
                case "common": MapEventRunner.Instance.RunCommon(Common); break;
            }
            if (shot != null && NativeColors is { } colors) shot.Look = colors;
            if (Parts == null) return;
            if (Ally != null && Parts.Summon is { } summon)
            {
                if (!Ally.IsWithLink) Ally.Join();
                else if (Parts.Summon is not { WhileEquipped: true }) Ally.Leave();
            }
            if (Parts.Flair is { } flair)
            {
                ItemFlairRunner.Emit(this, flair.Release, use.X + 8 + use.StepX * 8, use.Y + 8 + use.StepY * 8);
                ItemFlairRunner.Follow(this, shot);
            }
            if (Parts.Terrain != ToolWork.None)
            {
                _groundTool ??= new Tool($"item-ground-{Number}", Name) { Works = Parts.Terrain };
                _groundTool.UseAhead(Game.Link, ahead: 16, reach: Parts.WorkRadius);
            }
            if (Parts.GatherRadius > 0) Gather.Use(use.X + 8, use.Y + 8, Parts.GatherRadius, Game.Link.Floor, Game.Link);
            if (Parts.Hearts > 0 && Game.Link.Health < Game.Link.MaxHealth) Game.Link.Heal(Parts.Hearts * 8);
            if (Parts.Magic > 0) Game.Link.Magic += Parts.Magic;
            if (!afterHook && Parts.Stroke != ItemStroke.None) Strike();
        }

        private void Strike()
        {
            if (_weapon == null)
            {
                _weapon = Game.Weapons.Add(s_owner, $"item-stroke-{Number}", Name);
                _weapon.Breaks = false;
                _weapon.DrawAtGrip = !Parts.WieldIcon;
                SetWeaponArt(_weapon, Parts.WieldIcon ? Icon : Painted(Art.Stroke(Parts, null)));
                if (!Parts.WieldIcon && (Parts.Stroke == ItemStroke.Lash||Parts.FollowUp==ItemStroke.Lash||Parts.Finisher==ItemStroke.Lash)) _weapon.Link = Painted(Art.Chain);
                if (Does == "effect" && Effect != null) _weapon.Element = Game.Elements.Find(Effect.Element);
                _weapon.Strokes.Add(Parts.MakeStroke());

                if(Parts.FollowUp!=ItemStroke.None)_weapon.Strokes.Add(Parts.MakeStroke(Parts.FollowUp));
                if(Parts.Finisher!=ItemStroke.None)_weapon.Strokes.Add(Parts.MakeStroke(Parts.Finisher));
                if(_weapon.Strokes.Count>1)
                    _weapon.Started=s=>{if(s.Index>=0&&s.Index<_weapon.Strokes.Count-1)s.GoOn();};
                if (Parts.Flair is { } flair)
                    _weapon.Hit = (_, foe) => ItemFlairRunner.Emit(this, flair.Impact, foe.X + 8, foe.Y + 8 - foe.Z);
            }
            _weapon.Strike();
        }

        private static void SetWeaponArt(ModWeapon weapon, ModImage icon)
        {
            weapon.Image = icon;
            var pixels = icon.GetPixels();
            if (ItemEffectArt.Palette(pixels) is not { } palette) return;
            if (!weapon.DrawAtGrip) weapon.Handle = new ModImage(1, 3, new[] { palette.Ink, palette.Body, palette.Ink });
            // Put the grip on an opaque pixel on the near edge, including pictures with transparent margins.
            for (int x = 0; x < icon.FrameWidth; x++)
            {
                int best = -1;
                for (int y = 0; y < icon.FrameHeight; y++)
                    if (pixels[y * icon.Width + x] >> 24 >= 128 && (best < 0 || Math.Abs(2 * y - icon.FrameHeight) < Math.Abs(2 * best - icon.FrameHeight)))
                        best = y;
                if (best < 0) continue;
                weapon.GripX = x + 0.5; weapon.GripY = best + 0.5;
                return;
            }
        }
    }

    private static readonly ProjectOwner s_owner = new();
    private static readonly Dictionary<int, Item> s_items = new();
    private static ItemGameArt s_art;
    private static ItemGameArt Art => s_art ??= new ItemGameArt();

    internal static uint[] DefaultIconPixels()
    {
        var icon = new uint[16 * 16];
        for (int y = 2; y < 14; y++)
            for (int x = 2; x < 14; x++)
            {
                int edge = Math.Abs(x * 2 - 15) + Math.Abs(y * 2 - 15);
                if (edge <= 12)
                    icon[y * 16 + x] = edge == 12 ? 0xff35445eu : y < 7 ? 0xfface7ffu : 0xff54b2eau;
            }
        return icon;
    }

    /// <summary>The project's items registered (once: a second game data's items are added to them).</summary>
    public static int Use(IEnumerable<Item> items)
    {
        int n = 0;
        foreach (var it in items)
        {
            if (s_items.ContainsKey(it.Number)) continue;
            it.Label = MenuName(it.Label);
            Game.Items.Mods.Register(s_owner, it);
            if (it.Parts?.Summon is { } summon) it.Ally = ItemAlly.Register(s_owner, it.Number, summon);
            s_items[it.Number] = it;
            n++;
        }
        return n;
    }

    /// <summary>Gives (true) or takes Link the project's item of that number; false when there is none.</summary>
    public static bool Give(int number, bool give)
    {
        if (!s_items.TryGetValue(number, out var it)) return false;
        if (give) Game.Items.Mods.Give(it); else Game.Items.Mods.Take(it);
        return true;
    }

    public static bool Has(int number) => s_items.TryGetValue(number, out var it) && Game.Items.Mods.Has(it);

    internal static bool EquipForTest(int number)
    {
        if (!s_items.TryGetValue(number, out var selected)) return false;
        Game.Items.Mods.EquipPracticeItems(s_items.Values, selected);
        Game.Link.Magic = 128;
        return true;
    }

    // the item menu's letters: A-Z and spaces, two lines of 8
    private static string MenuName(string name)
    {
        var chars = (name ?? "").ToUpperInvariant().ToCharArray();
        for (int i = 0; i < chars.Length; i++) if (chars[i] is not (>= 'A' and <= 'Z')) chars[i] = ' ';
        string s = new string(chars).Trim();
        return s.Length > 16 ? s[..16] : s.Length == 0 ? "ITEM" : s;
    }
}
