// Made by gde-mcp (tools/GdeMcp of Triforge) and put in every mod it makes: plays what the mod's Content/gde.json says (creatures,
// bosses, people, effects, spells). Only the public API, nothing newer than 14.19. Written over by the next build: change the JSON files, not this.
using System.Text.Json;
using Triforge.Api;

namespace GdeKit;

// ---------------------------------------------------------------- what the file says

public sealed class Book
{
    public Dictionary<string, SpriteData> Sprites { get; set; } = new();
    public Dictionary<string, CreatureData> Creatures { get; set; } = new();
    public Dictionary<string, EffectData> Effects { get; set; } = new();
    public Dictionary<string, SpellData> Spells { get; set; } = new();
    public List<PlaceData> Places { get; set; } = new();
}

public sealed class SpriteData
{
    public string File { get; set; }
    public int W { get; set; }
    public int H { get; set; }
    /// <summary>The point of the canvas that stands on the ground (an effect: its middle).</summary>
    public int FootX { get; set; }
    public int FootY { get; set; }
    public Dictionary<string, TagData> Tags { get; set; } = new();
    internal ModImage Image;
}

public sealed class TagData
{
    public int[] Frames { get; set; }
    /// <summary>Each frame's time, in the game's frames (60 a second).</summary>
    public int[] Times { get; set; }
    public bool Once { get; set; }
    public int Length => Math.Max(1, Times.Sum());
    public int At(long t)
    {
        if (t < 0) t = 0;
        t = Once ? Math.Min(t, Length - 1) : t % Length;
        for (int i = 0; i < Frames.Length; i++) { if (t < Times[i]) return Frames[i]; t -= Times[i]; }
        return Frames[^1];
    }
}

public sealed class LightData { public string Color { get; set; } = "#FFFFFF"; public float Radius { get; set; } = 32; public float Flicker { get; set; } public float Strength { get; set; } = 1; }

public sealed class CreatureData
{
    public string Name { get; set; }
    public string Kind { get; set; } = "enemy";
    public string Sprite { get; set; }
    public int Health { get; set; } = 6;
    public int Damage { get; set; } = 1;
    public string Faces { get; set; } = "right";
    public int[] Body { get; set; }
    public bool Shadow { get; set; } = true;
    public int Flies { get; set; }
    public bool Ghost { get; set; }
    public bool Armored { get; set; }
    public bool Knockback { get; set; } = true;
    public int Wake { get; set; } = 160;
    public LightData Light { get; set; }
    public List<PhaseData> Phases { get; set; } = new();
    public List<StepData> Intro { get; set; }
    public List<StepData> OnDeath { get; set; }
    public List<TalkData> Talk { get; set; } = new();
    public bool HeartContainer { get; set; }
    public bool Once { get; set; }
    public bool Bar { get; set; } = true;
    public string HurtSound { get; set; }
}

public sealed class PhaseData
{
    public double Below { get; set; } = 1;
    public string Roam { get; set; } = "wander";
    public double Speed { get; set; } = 0.5;
    public string Anim { get; set; }
    public int[] Gap { get; set; } = { 60, 120 };
    public string Tint { get; set; }
    public List<MoveData> Moves { get; set; } = new();
    public List<StepData> Enter { get; set; }
}

public sealed class MoveData
{
    public string Name { get; set; }
    public double Weight { get; set; } = 1;
    public int Min { get; set; }
    public int Max { get; set; } = 400;
    public List<StepData> Steps { get; set; } = new();
}

public sealed class StepData
{
    public string Anim { get; set; }
    public int Frames { get; set; }
    public int At { get; set; }
    public string Move { get; set; }
    public double Speed { get; set; } = 1;
    public int Hop { get; set; }
    public ShootData Shoot { get; set; }
    public string Effect { get; set; }
    public int[] EffectAt { get; set; }
    public string Sound { get; set; }
    public bool Shake { get; set; }
    public string Say { get; set; }
    public SummonData Summon { get; set; }
    public bool Guard { get; set; }
    public bool Open { get; set; }
    public bool UntilWall { get; set; }
}

public sealed class ShootData
{
    public string Effect { get; set; }
    public int Count { get; set; } = 1;
    public double Spread { get; set; }
    public double Angle { get; set; }
    public bool Aim { get; set; } = true;
    public double Speed { get; set; }
    public int Every { get; set; }
    public double Turn { get; set; }
    public int[] From { get; set; }
}

public sealed class SummonData { public string Creature { get; set; } public int Count { get; set; } = 1; public int Max { get; set; } = 4; public int Radius { get; set; } = 32; }

public sealed class TalkData
{
    public string When { get; set; } = "always";
    public string[] Text { get; set; } = Array.Empty<string>();
    public string Pick { get; set; } = "all";
    public string Ask { get; set; }
    public string[] Answers { get; set; }
    public string[] Replies { get; set; }
    public GiveData Gives { get; set; }
    /// <summary>The answer (0 = the first) that gets the gift; none: whatever is answered.</summary>
    public int? GiftFor { get; set; }
    public string Flag { get; set; }
}

public sealed class GiveData { public int Rupees { get; set; } public int Hearts { get; set; } public int Magic { get; set; } public string Spell { get; set; } public string Text { get; set; } }

public sealed class EffectData
{
    public string Sprite { get; set; }
    public string Tag { get; set; }
    public double Speed { get; set; }
    public int Life { get; set; }
    public int Damage { get; set; } = 1;
    public string Hits { get; set; } = "none";
    public string Weapon { get; set; } = "FireRod";
    public string Path { get; set; } = "straight";
    public double Turn { get; set; } = 2.5;
    public double Wave { get; set; } = 10;
    public double Grow { get; set; }
    public double Slow { get; set; }
    public string Walls { get; set; } = "stop";
    public string Trail { get; set; }
    public int TrailEvery { get; set; } = 6;
    public string End { get; set; }
    public LightData Light { get; set; }
    public bool Adds { get; set; }
    public double Opacity { get; set; } = 1;
    public double Spin { get; set; }
    public bool Rotates { get; set; }
    public bool Blockable { get; set; }
    public bool Pierces { get; set; }
    public bool OnGround { get; set; }
    public int[] Body { get; set; }
    public string Sound { get; set; }
}

public sealed class SpellData
{
    public string Name { get; set; }
    public string Icon { get; set; }
    public int Magic { get; set; } = 8;
    public int Cooldown { get; set; } = 24;
    public string Given { get; set; } = "talk";
    public string Sound { get; set; }
    public string Effect { get; set; }
    public ShootData Shoot { get; set; }
}

public sealed class PlaceData { public string Creature { get; set; } public string Room { get; set; } public string Area { get; set; } public string Map { get; set; } public int X { get; set; } public int Y { get; set; } }

// ---------------------------------------------------------------- the mod's side

public static class Kit
{
    internal static Book Book;
    internal static ModContext Context;
    internal static readonly Dictionary<string, Creature> Creatures = new();
    internal static readonly Dictionary<string, Effect> Effects = new();
    internal static readonly Dictionary<string, Spell> Spells = new();
    internal static readonly Random Luck = new();
    internal static long Clock;
    private static readonly List<Sprite> s_people = new();
    private static readonly List<(Func<bool> Do, bool Text)> s_later = new();
    private static int s_box;

    public static void Load(ModContext context)
    {
        Context = context;
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        options.Converters.Add(new Whole());
        Book = JsonSerializer.Deserialize<Book>(File.ReadAllText(context.PathOf("Content/gde.json")), options);
        foreach (var s in Book.Sprites.Values) s.Image = context.LoadImage("Content/" + s.File, s.W, s.H);
        foreach (var (id, e) in Book.Effects) Effects[id] = context.RegisterSprite(new Effect(id, e));
        foreach (var (id, c) in Book.Creatures) Creatures[id] = context.RegisterSprite(new Creature(id, c));
        foreach (var (id, s) in Book.Spells) Spells[id] = context.RegisterItem(new Spell(id, s));
        foreach (var p in Book.Places)
        {
            var type = Creatures[p.Creature];
            if (p.Map != null)   // a map of a world made in the GD Editor, by number or name: only in that game
            {
                if ((int.TryParse(p.Map, out int n) ? Game.World.Project.Map(n) : Game.World.Project.Map(p.Map)) is not { } map) context.Log($"gde: {p.Creature} not placed: this game has no map \"{p.Map}\"");
                else if (p.X >= map.Width || p.Y >= map.Height) context.LogError($"gde: {p.Creature} not placed: {map.Name} is {map.Width} x {map.Height} tiles");
                else map.AddSprite(p.X, p.Y, type);
            }
            else if (p.Room != null && Convert.ToInt32(p.Room, 16) is >= 0x128 and var own)
            {
                if (Game.World.Project.Room((RoomId)own) is { } hall) hall.AddSprite(p.X, p.Y, type);
                else context.Log($"gde: {p.Creature} not placed: this game has no room {p.Room}");
            }
            else if (p.Room != null) Game.World.Rooms[(RoomId)Convert.ToInt32(p.Room, 16)].Change(r => r.ModSprites.Add(new RoomModSprite(type, p.X * 16, p.Y * 16)));
            else Game.World.Areas[(AreaId)Convert.ToInt32(p.Area, 16)].AddSprite(p.X, p.Y, type);
        }
        Game.Events.Frame.Ended.Subscribe(_ => Frame());
        Game.Events.Input.Read.Subscribe(Pressed);
#if GDE_TEST
        Probe.Start();
#endif
        context.Log($"gde: {Creatures.Count} creatures, {Effects.Count} effects, {Spells.Count} spells, {Book.Places.Count} places");
    }

    private static void Frame()
    {
        Clock++;
        if (!Game.World.IsPlaying) { if (s_box > 0) s_box = 3; return; }
        foreach (var (id, s) in Spells) if (s.Data.Given == "start" && !Game.Items.Mods.Has(s)) Game.Items.Mods.Give(s);
        // texts that follow each other go to the game's own queue together (no frame of the world between them);
        // a question waits until they are all read
        if (s_box > 0) s_box--;
        else
            while (s_later.Count > 0 && s_later[0].Do())
            {
                bool more = s_later[0].Text && s_later.Count > 1 && s_later[1].Text;
                s_later.RemoveAt(0);
                s_box = 90;
                if (!more) break;
            }
    }

    /// <summary>Done when it can be (Link walking around), one after the other.</summary>
    internal static void Later(Func<bool> what, bool text = false) => s_later.Add((what, text));

    internal static void Say(string text) { if (!string.IsNullOrEmpty(text)) Later(() => { Game.Texts.Show(text); return true; }, true); }

    /// <summary>gde.json's damage (0 none, 1 half a heart, 2 one, 3 two, 4 three, 5 four, 6 eight; less with better mail) as the game's damage class, which is no amount.</summary>
    internal static int Class(int damage) => Math.Clamp(damage, 0, 6) switch { 0 => 2, 1 => 1, 2 => 3, 3 => 5, 4 => 8, 5 => 6, _ => 9 };

    internal static void AddPerson(Sprite s) { s_people.RemoveAll(p => !p.Exists); s_people.Add(s); }

    private static void Pressed(InputArgs e)
    {
        if ((e.Pressed & Buttons.A) == 0 || !Game.World.IsPlaying) return;
        var link = Game.Link;
        foreach (var s in s_people)
        {
            if (!s.IsActive || s.ModType is not Creature c || s.Floor != link.Floor) continue;
            // the square in front of Link touches it
            int fx = link.X + 8 + (link.Facing == Facing.Left ? -14 : link.Facing == Facing.Right ? 14 : 0), fy = link.Y + 16 + (link.Facing == Facing.Up ? -14 : link.Facing == Facing.Down ? 14 : 0);
            if (!c.Feet(s, 6).Contains(fx, fy)) continue;
            e.Held &= ~Buttons.A;
            c.TalkTo(s);
            return;
        }
    }

    internal static void Play(string sound, Sprite at = null)
    {
        if (sound == null || !Enum.TryParse<SoundEffect>(sound, true, out var fx)) return;
        if (at != null) at.PlaySound(fx); else Game.Sound.PlayEffect(fx);
    }

    internal static uint Colour(string hex)
    {
        uint v = Convert.ToUInt32(hex.TrimStart('#')[..6], 16);
        return 0xff000000 | (v & 255) << 16 | v & 0xff00 | v >> 16;
    }

    internal static void Shine(LightData l, double x, double y)
    {
        if (l == null) return;
        uint c = Colour(l.Color);
        Game.World.Lights.Glow((int)x, (int)y, l.Radius, new LightColor((c & 255) / 200f, (c >> 8 & 255) / 200f, (c >> 16 & 255) / 200f), l.Flicker, l.Strength);
    }

    /// <summary>The angle (degrees, 0 right, 90 down) from a point to Link's middle.</summary>
    internal static double ToLink(double x, double y) => Math.Atan2(Game.Link.Y + 14 - y, Game.Link.X + 8 - x) * 180 / Math.PI;

    /// <summary>Effects thrown from a point (its middle).</summary>
    internal static void Shoot(ShootData d, double x, double y, double angle, Sprite from)
    {
        if (d?.Effect == null || !Effects.TryGetValue(d.Effect, out var type)) return;
        for (int i = 0; i < d.Count; i++)
        {
            double a = angle + (d.Count == 1 ? 0 : d.Spread >= 360 ? i * 360.0 / d.Count : (i - (d.Count - 1) / 2.0) * d.Spread / (d.Count - 1));
            type.Throw(x, y, a, d.Speed > 0 ? d.Speed : type.Data.Speed, from);
        }
    }

    internal static void Give(GiveData g)
    {
        if (g == null) return;
        if (g.Rupees != 0) Game.Link.Rupees = Math.Clamp(Game.Link.Rupees + g.Rupees, 0, 999);
        if (g.Hearts > 0) Game.Link.Health = Math.Min(Game.Link.MaxHealth, Game.Link.Health + g.Hearts * 8);
        if (g.Magic > 0) Game.Link.Magic = Math.Min(128, Game.Link.Magic + g.Magic);
        if (g.Spell != null && Spells.TryGetValue(g.Spell, out var s)) Game.Items.Mods.Give(s);
        Say(g.Text);
    }

    internal static bool Flag(string name) => Context.FileData.Get("flag." + name, false);
    internal static void Raise(string name) => Context.FileData.Set("flag." + name, true);
}

// ---------------------------------------------------------------- creatures

/// <summary>What one creature is doing (saved with it by the game: fields only of simple kinds).</summary>
public sealed class Mind
{
    public int Hits = -1, Phase = -1, Move = -1, LastMove = -1, Step, T, Gap = 60, Roam, RoamT, Life, Hurt, Dying = -1, Shots;
    public bool Awake, Flip, Greeted, Intro, Entering;
    public double Angle, VX, VY, FX, FY, Z, HomeX, HomeY, ShotAngle;
    public string Anim;
    public int AnimT;
}

public sealed class Creature(string id, CreatureData data) : ModSpriteType
{
    private const int Full = 200;
    public CreatureData Data => data;
    private readonly SpriteData _look = Kit.Book.Sprites[data.Sprite];
    private readonly bool _npc = data.Kind is "npc" or "prop", _boss = data.Kind == "boss";

    public override string Id => id;
    public override int Health => Full;   // the creature's own hits are counted apart, so that it can die its own way
    public override int ContactDamage => Kit.Class(_npc ? 0 : data.Damage);
    public override bool StaysOffScreen => _npc || _boss;
    public override bool Untouchable => _npc;
    public override ActorKind Kind => data.Kind switch { "boss" => ActorKind.Boss, "npc" => ActorKind.Npc, "prop" => ActorKind.Prop, _ => ActorKind.Enemy };
    public override Box? Body => new Box(8 - BodyW / 2, 16 - BodyH, BodyW, BodyH);
    private int BodyW => data.Body is { Length: >= 2 } b ? b[0] : Math.Max(8, _look.W * 5 / 8);
    private int BodyH => data.Body is { Length: >= 2 } b ? b[1] : Math.Max(8, _look.H * 5 / 8);

    /// <summary>The ground it stands on, for bumping and talking.</summary>
    internal Box Feet(Sprite s, int more = 0) { int w = Math.Max(14, BodyW * 3 / 4) + more * 2, h = Math.Max(12, BodyH / 3) + more * 2; return new(s.X + 8 - w / 2, s.Y + 16 + more - h, w, h); }

    public override void OnSpawn(Sprite s)
    {
        if (data.Once && Kit.Flag("beaten." + id)) { s.Remove(); return; }
        s.ImmuneToPowder = true;
        s.FallsInPits = false;
        if (_npc) { s.Harmless = true; s.Invincible = true; Kit.AddPerson(s); }
    }

    // ---- its looks

    private string Named(Mind m, string want)
    {
        if (want == null) return null;
        // a tag for the way it goes, when the art has one: walk_up, walk_down, walk_side
        double a = (m.Angle % 360 + 360) % 360;
        string side = a is > 45 and < 135 ? "_down" : a is > 225 and < 315 ? "_up" : "_side";
        return _look.Tags.ContainsKey(want + side) ? want + side : _look.Tags.ContainsKey(want) ? want : null;
    }

    private void Show(Mind m, string anim, bool again = false)
    {
        anim = Named(m, anim) ?? Named(m, "idle") ?? _look.Tags.Keys.First();
        if (m.Anim == anim && !again) return;
        m.Anim = anim;
        m.AnimT = 0;
    }

    public override void Draw(Sprite s)
    {
        var m = s.Data<Mind>();
        if (m.Anim == null) Show(m, "idle");
        int z = (int)m.Z;
        if (data.Shadow && m.Dying < 0) s.DrawShadow();
        var p = m.Phase >= 0 && m.Phase < data.Phases.Count ? data.Phases[m.Phase] : null;
        bool talking = _npc && !Game.World.IsPlaying && m.Greeted && Named(m, "talk") != null;   // (the text box is open: the world stands still, it speaks)
        int f = talking ? _look.Tags[Named(m, "talk")].At(Kit.Clock) : _look.Tags[m.Anim].At(m.AnimT);
        int x = m.Flip ? s.X + 8 - (_look.W - _look.FootX) : s.X + 8 - _look.FootX, y = s.Y + 16 - _look.FootY - z;
        if (m.Dying < 0 && m.Hurt > 0 && _boss) x += (m.Hurt & 2) - 1;
        Game.Graphics.DrawWorld(_look.Image, f, x, y, new PictureStyle
        {
            Priority = 2, FlipX = m.Flip, Flash = m.Hurt > 0 && (Kit.Clock & 2) != 0, Opacity = data.Ghost ? 0.7 : 1,
            Tint = p?.Tint != null && m.Dying < 0 ? Kit.Colour(p.Tint) : 0xffffffff,
        });
        Kit.Shine(data.Light, s.X + 8, s.Y + 16 - BodyH / 2 - z);
        if (_boss && data.Bar && m.Awake && m.Dying < 0) Bar(m);
    }

    private ModImage _bar;
    private int _barFor = -1;
    private void Bar(Mind m)
    {
        const int w = 104;
        int full = Math.Max(0, (int)Math.Ceiling((w - 4) * Math.Max(0, m.Hits) / (double)data.Health));
        if (_bar == null || _barFor != full)
        {
            _barFor = full;
            var px = new uint[w * 7];
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = y is 0 or 6 || x is 0 or w - 1 ? 0xff181018 : y is 1 or 5 || x is 1 or w - 2 ? 0xffd8e8f0 : x - 2 < full ? y == 2 ? 0xff8098f8 : 0xff3038d0 : 0xff302830;
            _bar = new ModImage(w, 7, px);
        }
        _title ??= ModImage.Text(data.Name ?? id, 0xfff8f8f8);
        Game.Graphics.DrawScreen(_title, 0, 128 - _title.Width / 2, 200, 3);
        Game.Graphics.DrawScreen(_bar, 0, 128 - w / 2, 211, 3);
    }
    private ModImage _title;

    // ---- its life

    public override void Update(Sprite s)
    {
        var m = s.Data<Mind>();
        if (m.Hits < 0) { m.Hits = data.Health; m.FX = m.HomeX = s.X; m.FY = m.HomeY = s.Y; m.Z = data.Flies; m.Flip = data.Faces == "left"; m.RoamT = 30; Show(m, _boss && _look.Tags.ContainsKey("sleep") ? "sleep" : "idle"); m.Awake = !_boss; m.Intro = _boss; }
        m.Life++;
        m.AnimT++;
        if (m.Dying >= 0) { Die(s, m); return; }
        if (_npc) { Person(s, m); return; }
        if (m.Hurt > 0) m.Hurt--;

        double far = Math.Sqrt(Math.Pow(Game.Link.X - s.X, 2) + Math.Pow(Game.Link.Y - s.Y, 2));
        if (!m.Awake)
        {
            if (far > data.Wake) return;
            m.Awake = true;
            m.T = 0; m.Step = 0;
            Kit.Context.Log($"gde: {id} wakes");
        }

        // hits: the game decides what a weapon does, the creature counts them
        var step = Now(m);
        bool closed = step?.Guard == true || data.Armored && step?.Open != true || m.Intro || m.Entering;
        s.Invincible = closed;
        s.CheckContactWithLink();
        if (!s.Exists) return;
        if (s.Health < Full) Hit(s, m, Full - s.Health);
        s.Health = Full;
        if (m.Dying >= 0) return;
        if (!data.Knockback) { s.RecoilTimer = 0; s.RecoilX = s.RecoilY = 0; }
        else if (s.RecoilTimer > 0) { m.FX = s.X; m.FY = s.Y; if (step == null) return; }

        // the phase its health puts it in
        double part = m.Hits / (double)data.Health;
        int phase = 0;
        for (int i = 0; i < data.Phases.Count; i++) if (part <= data.Phases[i].Below) phase = i;
        if (data.Phases.Count == 0) return;
        if (phase != m.Phase && !m.Intro)
        {
            bool first = m.Phase < 0;
            (m.Phase, m.Move, m.Step, m.T, m.Shots) = (phase, -1, 0, 0, 0);
            m.Entering = !first && data.Phases[phase].Enter is { Count: > 0 };
            m.Gap = first ? 30 : 20;
            Kit.Context.Log($"gde: {id} phase {phase + 1}");
        }
        step = Now(m);
        if (step != null) { Do(s, m, step); return; }
        if (m.Intro) { m.Intro = false; m.T = 0; return; }
        if (m.Entering) { m.Entering = false; m.T = 0; return; }
        if (m.Move >= 0) { m.LastMove = m.Move; m.Move = -1; var g = data.Phases[m.Phase].Gap; m.Gap = Kit.Luck.Next(g[0], Math.Max(g[0], g[^1]) + 1); m.Z = data.Flies; }
        Roam(s, m, data.Phases[m.Phase], far);
        if (--m.Gap <= 0) Choose(s, m, far);
    }

    private List<StepData> Steps(Mind m) =>
        m.Intro ? data.Intro : m.Phase < 0 ? null : m.Entering ? data.Phases[m.Phase].Enter : m.Move >= 0 ? data.Phases[m.Phase].Moves[m.Move].Steps : null;
    private StepData Now(Mind m) => Steps(m) is { } l && m.Step < l.Count ? l[m.Step] : null;

    private void Choose(Sprite s, Mind m, double far)
    {
        var moves = data.Phases[m.Phase].Moves;
        var can = Enumerable.Range(0, moves.Count).Where(i => far >= moves[i].Min && far <= moves[i].Max && moves[i].Weight > 0).ToList();
        if (can.Count > 1) can.Remove(m.LastMove);
#if GDE_TEST
        if (Probe.Forced(id) is { } name && moves.FindIndex(v => v.Name == name) is >= 0 and var f) can = new() { f };
#endif
        if (can.Count == 0 || Math.Abs(s.X - Game.Link.X) > 200 || Math.Abs(s.Y - Game.Link.Y) > 150) { m.Gap = 20; return; }
        double roll = Kit.Luck.NextDouble() * can.Sum(i => moves[i].Weight);
        int pick = can[^1];
        foreach (int i in can) { roll -= moves[i].Weight; if (roll <= 0) { pick = i; break; } }
        (m.Move, m.Step, m.T, m.Shots) = (pick, 0, 0, 0);
        Kit.Context.Log($"gde: {id} does {moves[pick].Name} at {Kit.Clock}");
    }

    private void Look(Sprite s, Mind m, double angle)
    {
        m.Angle = angle;
        double c = Math.Cos(angle * Math.PI / 180);
        if (data.Faces is "left" or "right" && Math.Abs(c) > 0.2) m.Flip = c < 0 == (data.Faces == "right");
    }

    // One step of a move: how it looks, how it goes, what it does at its moment
    private void Do(Sprite s, Mind m, StepData d)
    {
        if (m.T == 0)
        {
            if (d.Move != "keep") Look(s, m, d.Move == "home" ? Math.Atan2(m.HomeY - s.Y, m.HomeX - s.X) * 180 / Math.PI : Kit.ToLink(s.X + 8, s.Y + 8));
            Show(m, d.Anim ?? "idle", again: true);
            m.Shots = 0;
        }
        int length = d.Frames > 0 ? d.Frames : _look.Tags[m.Anim].Length;
        double a = m.Angle * Math.PI / 180, v = d.Speed;
        bool wall = false;
        switch (d.Move)
        {
            case "toward": Look(s, m, Kit.ToLink(s.X + 8, s.Y + 8)); a = m.Angle * Math.PI / 180; wall = Go(s, m, Math.Cos(a) * v, Math.Sin(a) * v); break;
            case "charge": case "keep": wall = Go(s, m, Math.Cos(a) * v, Math.Sin(a) * v); break;
            case "away": wall = Go(s, m, -Math.Cos(a) * v, -Math.Sin(a) * v); break;
            case "strafe": wall = Go(s, m, -Math.Sin(a) * v, Math.Cos(a) * v); break;
            case "home":
                double hx = m.HomeX - s.X, hy = m.HomeY - s.Y, hd = Math.Sqrt(hx * hx + hy * hy);
                if (hd > v) wall = Go(s, m, hx / hd * v, hy / hd * v);
                break;
        }
        if (d.Hop > 0) { double p = Math.Min(1, (m.T + 1) / (double)length); m.Z = data.Flies + d.Hop * 4 * p * (1 - p); }
        if (m.T == d.At) Act(s, m, d);
        else if (d.Shoot is { Every: > 0 } r && m.T > d.At && (m.T - d.At) % r.Every == 0) Fire(s, m, r);
        m.T++;
        if (m.T >= length || d.UntilWall && wall) { m.T = 0; m.Step++; if (d.Hop > 0) m.Z = data.Flies; }
    }

    private void Act(Sprite s, Mind m, StepData d)
    {
        Kit.Play(d.Sound, s);
        if (d.Shake) Game.Effects.Tremor();
        if (d.Effect != null && Kit.Effects.TryGetValue(d.Effect, out var e))
            e.Throw(s.X + 8 + (d.EffectAt?[0] ?? 0) * (m.Flip ? -1 : 1), s.Y + 16 + (d.EffectAt?[1] ?? 0), m.Angle, e.Data.Speed, s);
        if (d.Shoot != null) { m.ShotAngle = 0; Fire(s, m, d.Shoot); }
        if (d.Say != null) Kit.Say(d.Say);
        if (d.Summon is { } u && Kit.Creatures.TryGetValue(u.Creature, out var type))
        {
            int there = Game.Actors.ModSprites.Count(o => o.ModType == type && o.IsAlive);
            for (int i = 0; i < u.Count && there + i < u.Max; i++)
            {
                double a = i * Math.PI * 2 / u.Count + 0.5;
                type.Spawn(s.X + (int)(Math.Cos(a) * u.Radius), s.Y + (int)(Math.Sin(a) * u.Radius * 0.7), n => n.Floor = s.Floor);
            }
        }
    }

    private void Fire(Sprite s, Mind m, ShootData d)
    {
        int fx = d.From is { Length: 2 } f ? f[0] : 0, fy = d.From is { Length: 2 } g ? g[1] : -BodyH / 2;
        double x = s.X + 8 + (m.Flip ? -fx : fx), y = s.Y + 16 + fy - m.Z;
        Kit.Shoot(d, x, y, (d.Aim ? Kit.ToLink(x, y) : m.Flip ? 180 : 0) + d.Angle + m.ShotAngle, s);
        m.ShotAngle += d.Turn;
    }

    private bool Go(Sprite s, Mind m, double vx, double vy)
    {
        // the game's own step (walls), with what is left of a pixel kept here
        m.FX += vx; m.FY += vy;
        int dx = (int)Math.Round(m.FX - s.X), dy = (int)Math.Round(m.FY - s.Y);
        if (dx == 0 && dy == 0) return false;
        int x = s.X, y = s.Y;
        if (data.Ghost || data.Flies > 0) { s.X += dx; s.Y += dy; return false; }
        bool wall = false;
        for (int part = Math.Max(1, (Math.Max(Math.Abs(dx), Math.Abs(dy)) + 3) / 4), i = 0; i < part && !wall; i++)
        {
            s.VelocityX = dx * 16 / part; s.VelocityY = dy * 16 / part;
            wall = s.Step();
        }
        s.VelocityX = s.VelocityY = 0;
        if (wall || Math.Abs(s.X - m.FX) > 2) m.FX = s.X;
        if (wall || Math.Abs(s.Y - m.FY) > 2) m.FY = s.Y;
        return wall || s.X == x && s.Y == y;
    }

    private void Roam(Sprite s, Mind m, PhaseData p, double far)
    {
        double v = p.Speed;
        bool walks = false;
        switch (p.Roam)
        {
            case "chase":
                if (far > 14) { Look(s, m, Kit.ToLink(s.X + 8, s.Y + 8)); double a = m.Angle * Math.PI / 180; walks = true; if (Go(s, m, Math.Cos(a) * v, Math.Sin(a) * v)) { Go(s, m, Math.Sign(Math.Cos(a)) * v, 0); Go(s, m, 0, Math.Sign(Math.Sin(a)) * v); } }
                break;
            case "keep":   // about 80 pixels away, going round him
                double to = Kit.ToLink(s.X + 8, s.Y + 8) * Math.PI / 180, pull = Math.Clamp((far - 80) / 30, -1, 1);
                Look(s, m, to * 180 / Math.PI);
                walks = true;
                if (m.Roam == 0) m.Roam = 1;
                if (Go(s, m, (Math.Cos(to) * pull - Math.Sin(to) * m.Roam) * v, (Math.Sin(to) * pull + Math.Cos(to) * m.Roam) * v)) m.Roam = -m.Roam;
                break;
            case "wander":
                if (--m.RoamT <= 0)
                {
                    m.Roam = Kit.Luck.Next(3) == 0 ? 0 : 1;
                    m.RoamT = Kit.Luck.Next(30, 90);
                    if (m.Roam == 1) Look(s, m, Kit.Luck.Next(3) == 0 ? Kit.ToLink(s.X, s.Y) : Kit.Luck.Next(8) * 45);
                }
                if (m.Roam == 1) { double b = m.Angle * Math.PI / 180; walks = true; if (Go(s, m, Math.Cos(b) * v, Math.Sin(b) * v)) m.RoamT = 0; }
                break;
            default: Look(s, m, Kit.ToLink(s.X + 8, s.Y + 8)); break;
        }
        string anim = walks ? p.Anim ?? "walk" : "idle";
        if (m.Hurt > 0 && Named(m, "hurt") != null) anim = "hurt";
        Show(m, anim);
    }

    // ---- hurt, dying

    internal void Hit(Sprite s, Mind m, int amount)
    {
        if (m.Dying >= 0) return;
        m.Hits = Math.Max(0, m.Hits - amount);   // (below 0 means: not started yet)
        m.Hurt = 24;
        m.Awake = true;
        Kit.Play(data.HurtSound, s);
        Kit.Context.Log($"gde: {id} hit for {amount}, {m.Hits} left");
        if (m.Hits > 0) { if (Now(m) == null) Show(m, "hurt", again: true); return; }
        m.Dying = 0;
        m.Z = data.Flies;
        s.Harmless = true;
        s.Invincible = true;
        s.VelocityX = s.VelocityY = 0;
        s.RecoilTimer = 0;
        Show(m, "death", again: true);
        if (data.Once) Kit.Raise("beaten." + id);
        Kit.Context.Log($"gde: {id} beaten at {Kit.Clock}");
        if (_boss)
        {
            foreach (var o in Game.Actors.ModSprites.ToList()) if (o != s && (o.ModType is Effect || o.ModType is Creature { Data.Kind: "enemy" })) o.Remove();
        }
    }

    private void Die(Sprite s, Mind m)
    {
        int t = m.Dying++;
        if (m.Hurt > 0) m.Hurt--;
        if (data.OnDeath != null) { int at = 0; foreach (var d in data.OnDeath) { at += d.At; if (t == at) Act(s, m, d); } }
        int whole = _look.Tags.ContainsKey("death") ? _look.Tags["death"].Length + 10 : 0;
        if (t < whole) return;
        if (_boss)
        {
            // its own end is played: the game's explosions take what is left (from here on the game holds it, Update is not called)
            if (t == whole) Game.Effects.DefeatBoss(s, data.HeartContainer, () => Kit.Context.Log($"gde: {id} gone"), 6);
            return;
        }
        s.Harmless = false; s.Invincible = false;
        s.Kill();   // the game's own puff, and maybe what it drops
    }

    // ---- people

    private void Person(Sprite s, Mind m)
    {
        var link = Game.Link;
        double far = Math.Sqrt(Math.Pow(link.X - s.X, 2) + Math.Pow(link.Y - s.Y, 2));
        if (data.Kind == "npc" && far < 72) Look(s, m, Kit.ToLink(s.X + 8, s.Y + 8));
        m.Greeted = far < 40;
        // solid: Link is put back at the nearest edge
        var box = Feet(s); var lb = new Box(link.X + 1, link.Y + 10, 14, 13);
        if (link.Floor == s.Floor && box.Overlaps(lb))
        {
            int l = lb.Right - box.X, r = box.Right - lb.X, u = lb.Bottom - box.Y, d = box.Bottom - lb.Y, least = Math.Min(Math.Min(l, r), Math.Min(u, d));
            if (least < 10) { if (least == l) link.X -= Math.Min(l, 2); else if (least == r) link.X += Math.Min(r, 2); else if (least == u) link.Y -= Math.Min(u, 2); else link.Y += Math.Min(d, 2); }
        }
        // left alone it walks about near its place, or plays its idle, with something else now and then
        var p = data.Phases.FirstOrDefault();
        if (p != null && p.Roam == "wander" && far > 40)
        {
            m.Phase = 0;
            if (Math.Abs(s.X - m.HomeX) + Math.Abs(s.Y - m.HomeY) > 48 && m.RoamT > 5) { Look(s, m, Math.Atan2(m.HomeY - s.Y, m.HomeX - s.X) * 180 / Math.PI); m.Roam = 1; }
            Roam(s, m, p, far);
        }
        else if (m.Anim == "fidget" && m.AnimT < _look.Tags["fidget"].Length) { }
        else if (_look.Tags.ContainsKey("fidget") && m.AnimT > 150 && Kit.Luck.Next(90) == 0) Show(m, "fidget");
        else Show(m, "idle");
    }

    internal void TalkTo(Sprite s)
    {
        string met = "met." + id;
        bool first = !Kit.Flag(met);
        var t = data.Talk.FirstOrDefault(t => t.When switch
        {
            "first" => first, "again" => !first, "always" => true,
            _ when t.When.StartsWith("flag:") => Kit.Flag(t.When[5..]),
            _ when t.When.StartsWith("notflag:") => !Kit.Flag(t.When[8..]),
            _ when t.When.StartsWith("beaten:") => Kit.Flag("beaten." + t.When[7..]),
            _ => false,
        });
        if (t == null) return;
        Kit.Raise(met);
        var mind = s.Data<Mind>();
        mind.Greeted = true;
        if (data.Faces is "left" or "right") mind.Flip = Game.Link.X < s.X == (data.Faces == "right");
        Kit.Context.Log($"gde: {id} talks ({t.When}) at {Kit.Clock}");
        var said = t.Pick == "random" && t.Text.Length > 0 ? new[] { t.Text[Kit.Luck.Next(t.Text.Length)] } : t.Text;
        foreach (string line in said) Kit.Say(line);
        void After() { if (t.Flag != null) Kit.Raise(t.Flag); Kit.Give(t.Gives); }
        if (t.Ask != null && t.Answers is { Length: >= 2 })
            Kit.Later(() => Game.Texts.Ask(t.Ask, t.Answers, n =>
            {
                if (t.Replies != null && n < t.Replies.Length) Kit.Say(t.Replies[n]);
                if (t.GiftFor is not { } g || g == n) After();
            }));
        else After();
    }
}

// ---------------------------------------------------------------- effects and shots

public sealed class Flight
{
    public double X, Y, VX, VY, Angle, Speed, StartX, StartY;
    public int T;
    public bool Set, Back, Ending;
    public int From = -1;
}

public sealed class Effect(string id, EffectData data) : ModSpriteType
{
    public EffectData Data => data;
    private readonly SpriteData _look = Kit.Book.Sprites[data.Sprite];
    private TagData Tag => data.Tag != null && _look.Tags.TryGetValue(data.Tag, out var t) ? t : _look.Tags.Values.First();
    private int Life => data.Life > 0 ? data.Life : Tag.Length;
    private bool Bites => data.Hits is "link" or "both";

    public override string Id => "fx_" + id;
    public override int Health => 200;
    public override int ContactDamage => Kit.Class(Bites ? data.Damage : 0);
    public override bool Untouchable => true;
    public override bool StaysOffScreen => true;
    public override ActorKind Kind => data.Hits == "none" ? ActorKind.Effect : ActorKind.Projectile;
    public override Box? Body { get { int w = data.Body?[0] ?? Math.Max(6, _look.W / 2), h = data.Body?[1] ?? Math.Max(6, _look.H / 2); return new Box(8 - w / 2, 8 - h / 2, w, h); } }

    public void Throw(double x, double y, double angle, double speed, Sprite from) => Spawn((int)x - 8, (int)y - 8, s =>
    {
        var f = s.Data<Flight>();
        (f.X, f.Y, f.StartX, f.StartY, f.Angle, f.Speed, f.Set) = (x, y, x, y, angle, speed, true);
        f.From = from?.Slot ?? -1;
        if (from != null) s.Floor = from.Floor;
        s.Invincible = true;
        s.IgnoresProjectiles = true;
        s.Harmless = !Bites;
        s.FallsInPits = false;
        s.BlockedByShield = data.Blockable;
        Kit.Play(data.Sound, s);
    });

    public override void Update(Sprite s)
    {
        var f = s.Data<Flight>();
        if (!f.Set) { s.Remove(); return; }
        f.T++;
        double a = f.Angle * Math.PI / 180;
        if (data.Slow > 0) f.Speed = Math.Max(0, f.Speed - data.Slow);
        double nx = f.X, ny = f.Y;
        switch (data.Path)
        {
            case "homing":
                double want = data.Hits == "enemies" ? Nearest(s) is { } e ? Math.Atan2(e.Y + 8 - f.Y, e.X + 8 - f.X) * 180 / Math.PI : f.Angle : Kit.ToLink(f.X, f.Y);
                double turn = ((want - f.Angle) % 360 + 540) % 360 - 180;
                f.Angle += Math.Clamp(turn, -data.Turn, data.Turn);
                a = f.Angle * Math.PI / 180;
                break;
            case "boomerang":
                // out, slower and slower, then back to who threw it
                double part = f.T / (double)Life;
                if (part > 0.45)
                {
                    f.Back = true;
                    var by = f.From >= 0 ? Game.Actors.At(f.From) : null;
                    double bx = by is { Exists: true } ? by.X + 8 : f.StartX, byy = by is { Exists: true } ? by.Y - 8 : f.StartY;
                    a = Math.Atan2(byy - f.Y, bx - f.X);
                    if (Math.Abs(bx - f.X) + Math.Abs(byy - f.Y) < 12) { s.Remove(); return; }
                }
                double pace = Math.Abs(1 - part / 0.45);
                nx += Math.Cos(a) * f.Speed * Math.Clamp(pace * 1.6, 0.15, 1.4); ny += Math.Sin(a) * f.Speed * Math.Clamp(pace * 1.6, 0.15, 1.4);
                break;
        }
        if (data.Path != "boomerang") { nx += Math.Cos(a) * f.Speed; ny += Math.Sin(a) * f.Speed; }
        double side = data.Path == "wave" ? Math.Sin(f.T * 0.16) * data.Wave : 0;
        f.X = nx; f.Y = ny;
        int tx = (int)Math.Round(nx - Math.Sin(a) * side) - 8, ty = (int)Math.Round(ny + Math.Cos(a) * side) - 8;
        s.Facing = Math.Abs(Math.Cos(a)) > Math.Abs(Math.Sin(a)) ? Math.Cos(a) < 0 ? Facing.Left : Facing.Right : Math.Sin(a) < 0 ? Facing.Up : Facing.Down;
        bool wall = false;
        if (data.Walls == "pass" || f.Speed == 0) { s.X = tx; s.Y = ty; }
        else
        {
            // (first moved, then looked at where it is: a shot is thrown from inside a big body)
            s.VelocityX = Math.Clamp((tx - s.X) * 16, -127, 127); s.VelocityY = Math.Clamp((ty - s.Y) * 16, -127, 127);
            wall = f.T > 4 && s.TouchesWall();
            s.X = tx; s.Y = ty;
            s.VelocityX = s.VelocityY = 0;
        }
        if (wall) { if (data.Walls == "bounce") { f.Angle += 180 + Kit.Luck.Next(-40, 41); } else { End(s); return; } }
        if (data.Trail != null && f.T % Math.Max(1, data.TrailEvery) == 0 && Kit.Effects.TryGetValue(data.Trail, out var trail)) trail.Throw(f.X, f.Y, 0, 0, null);
        if (Bites)
        {
            bool hurt = s.CheckContactWithLink();
            if (!s.Exists || s.State == 0) return;
            if (hurt && !data.Pierces) { End(s); return; }
        }
        if (data.Hits is "enemies" or "both")
        {
            foreach (var o in Game.Actors.Sprites.Alive.Touching(s.HitBox).ToList())
            {
                if (o == s || o.Kind is not (ActorKind.Enemy or ActorKind.Boss) || o.Invincible) continue;
                if (o.ModType is Creature c) { var m = o.Data<Mind>(); if (m.Hurt > 0) continue; c.Hit(o, m, data.Damage); }
                else o.Hurt(Enum.TryParse<Weapon>(data.Weapon, true, out var w) ? w : Weapon.FireRod);
                if (!data.Pierces) { End(s); return; }
            }
        }
        if (f.T >= Life) End(s);
    }

    private static Sprite Nearest(Sprite s) => Game.Actors.Sprites.Alive.Where(o => o.Kind is ActorKind.Enemy or ActorKind.Boss).Near(s, 120).OrderBy(o => o.DistanceTo(s)).FirstOrDefault();

    private void End(Sprite s)
    {
        var f = s.Data<Flight>();
        if (data.End != null && Kit.Effects.TryGetValue(data.End, out var e)) e.Throw(f.X, f.Y, 0, 0, null);
        s.Remove();
    }

    public override void Draw(Sprite s)
    {
        var f = s.Data<Flight>();
        if (!f.Set) return;
        double scale = 1 + data.Grow * f.T, fade = data.OnGround || data.Life > 0 && !Tag.Once ? Math.Clamp((Life - f.T) / 8.0, 0, 1) : 1;
        double angle = data.Spin * f.T + (data.Rotates ? f.Angle : 0);
        Game.Graphics.DrawWorld(_look.Image, Tag.At(f.T), s.X + 8 - _look.FootX, s.Y + 8 - _look.FootY, new PictureStyle
        {
            Adds = data.Adds, Opacity = data.Opacity * fade, Angle = angle, Scale = scale, Priority = data.OnGround ? 1 : 2, InFront = !data.OnGround,
            FlipX = !data.Rotates && data.Spin == 0 && f.Speed > 0 && Math.Cos(f.Angle * Math.PI / 180) < -0.2,
        });
        Kit.Shine(data.Light, s.X + 8, s.Y + 8);
    }
}

// ---------------------------------------------------------------- spells

public sealed class Spell(string id, SpellData data) : ModItemType
{
    public SpellData Data => data;
    private ModImage _icon;
    public override string Id => id;
    public override string Name => data.Name;
    public override ModImage Icon => _icon ??= Kit.Book.Sprites[data.Icon].Image.Crop(0, 0, 16, 16);
    public override int MagicCost => data.Magic;
    public override int Cooldown => data.Cooldown;

    public override void Use(ItemUse use)
    {
        double x = use.X + 8 + use.StepX * 12, y = use.Y + 14 + use.StepY * 12;
        Kit.Play(data.Sound);
        if (data.Effect != null && Kit.Effects.TryGetValue(data.Effect, out var e)) e.Throw(x, y, 0, 0, null);
        Kit.Shoot(data.Shoot, x, y, Math.Atan2(use.StepY, use.StepX) * 180 / Math.PI + (data.Shoot?.Angle ?? 0), null);
        Kit.Context.Log($"gde: {id} cast at {Kit.Clock}");
    }
}

internal sealed class Whole : System.Text.Json.Serialization.JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o) => (int)Math.Round(r.GetDouble(), MidpointRounding.AwayFromZero);
    public override void Write(Utf8JsonWriter w, int v, JsonSerializerOptions o) => w.WriteNumberValue(v);
}
