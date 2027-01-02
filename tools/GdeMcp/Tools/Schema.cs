using System.Text.RegularExpressions;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GdeMcp;

/// <summary>What a creature's, an effect's and a spell's file may say: checked before it is written, and told by the guide tool. (Runtime/GdeKit.cs plays it.)</summary>
internal static class Schema
{
    public const string Damage = "0 none, 1 half a heart, 2 one heart, 3 two, 4 three, 5 four, 6 eight (less with better mail)";

    // kind: n number, s text, b yes/no, p [x, y], "a|b" one of, @sprite/@effect/@creature/@spell/@sound/@weapon a name that exists, Type one of these below, []Type a list; then what it is for
    public static readonly Dictionary<string, (string Name, string Kind, string Help)[]> Types = new()
    {
        ["creature"] = new[]
        {
            ("name", "s", "shown to the player (a boss's bar)"), ("kind", "enemy|boss|npc|prop", ""), ("sprite", "@sprite", "its drawing (Art/NAME.aseprite)"),
            ("health", "n", "the first sword takes 2, the best 8 or so; enemies 4-16, a boss 40-120"), ("damage", "n", "on touch: " + Damage),
            ("faces", "right|left|none", "the way it is drawn: mirrored for the other; none: never mirrored"), ("body", "p", "[width, height] of what can be hit, from the ground up; default 5/8 of the canvas"),
            ("shadow", "b", ""), ("flies", "n", "pixels above the ground (no walls then)"), ("ghost", "b", "through walls, see-through"), ("armored", "b", "weapons only hurt it in steps with \"open\": true"),
            ("knockback", "b", "hits push it (default true; a boss: false)"), ("wake", "n", "a boss: sleeps (tag \"sleep\") until Link is that near, 160"), ("light", "light", "it glows"),
            ("phases", "[]phase", "the first, then one for each \"below\""), ("intro", "[]step", "a boss, once awake"), ("onDeath", "[]step", "done one after the other's \"at\" while the tag \"death\" plays"),
            ("talk", "[]talk", "an npc: the first entry whose \"when\" is true speaks"), ("heartContainer", "b", ""), ("once", "b", "beaten, it never comes back"), ("bar", "b", "a boss: name and health shown"), ("hurtSound", "@sound", ""),
        },
        ["phase"] = new[]
        {
            ("below", "n", "from this part of its health on: 1, 0.5"), ("roam", "wander|chase|keep|stand", "between moves; keep: circles about 80 pixels away"), ("speed", "n", "pixels a frame, 0.3-1.5"),
            ("anim", "s", "tag while it moves (\"walk\")"), ("gap", "p", "[least, most] frames between moves"), ("tint", "c", "#RRGGBB over its colours"), ("moves", "[]move", "one is picked by weight and distance, never twice in a row"), ("enter", "[]step", "when the phase starts"),
        },
        ["move"] = new[] { ("name", "s", ""), ("weight", "n", ""), ("min", "n", "distance to Link, pixels"), ("max", "n", ""), ("steps", "[]step", "wind-up, the blow, then a rest the player can use") },
        ["step"] = new[]
        {
            ("anim", "s", "tag played"), ("frames", "n", "how long (60 a second); default: the tag's length"), ("at", "n", "the frame its action happens at"),
            ("move", "stand|toward|charge|keep|away|strafe|home", "toward follows Link, charge goes where he was, keep goes on the same way as the step before"), ("speed", "n", "pixels a frame"), ("hop", "n", "jumps that high"),
            ("shoot", "shoot", ""), ("effect", "@effect", "put at its feet"), ("effectAt", "p", "[x, y] from its feet"), ("sound", "@sound", ""), ("shake", "b", "the ground"), ("say", "s", "stops the fight to talk: rarely"),
            ("summon", "summon", ""), ("guard", "b", "nothing hurts it"), ("open", "b", "an armored one can be hurt"), ("untilWall", "b", "ends at a wall"),
        },
        ["shoot"] = new[] { ("effect", "@effect", ""), ("count", "n", ""), ("spread", "n", "degrees between the first and the last; 360: all round"), ("angle", "n", "added"), ("aim", "b", "at Link (default)"), ("speed", "n", "default: the effect's"), ("every", "n", "again every N frames until the step ends"), ("turn", "n", "degrees added each time: a spiral"), ("from", "p", "[x, y] from its feet, facing right") },
        ["summon"] = new[] { ("creature", "@creature", ""), ("count", "n", ""), ("max", "n", "alive at once"), ("radius", "n", "") },
        ["light"] = new[] { ("color", "c", "#RRGGBB"), ("radius", "n", "pixels"), ("flicker", "n", "0-1"), ("strength", "n", "") },
        ["talk"] = new[]
        {
            ("when", "s", "first, again, always, flag:NAME, notflag:NAME, beaten:CREATURE"), ("text", "[]s", "each one a text box (it wraps at 28 letters, 3 lines at once)"), ("pick", "all|random", "random: one of the texts"),
            ("ask", "s", "a question after the text"), ("answers", "[]s", "2 or 3 short ones"), ("replies", "[]s", "to each answer"), ("gives", "gift", ""), ("giftFor", "n", "only for this answer (0 the first)"), ("flag", "s", "raised after"),
        },
        ["gift"] = new[] { ("rupees", "n", ""), ("hearts", "n", "whole hearts healed"), ("magic", "n", "of 128"), ("spell", "@spell", ""), ("text", "s", "") },
        ["effect"] = new[]
        {
            ("sprite", "@sprite", ""), ("tag", "s", "which animation (default: the first)"), ("speed", "n", "pixels a frame"), ("life", "n", "frames; default: the tag's length"), ("damage", "n", "to Link as a creature's, to enemies in health"),
            ("hits", "none|link|enemies|both", ""), ("weapon", "@weapon", "what the game's own enemies feel"), ("path", "straight|homing|boomerang|wave", ""), ("turn", "n", "homing: degrees a frame"), ("wave", "n", "pixels to each side"), ("grow", "n", "size added a frame"), ("slow", "n", "speed lost a frame"),
            ("walls", "stop|pass|bounce", ""), ("trail", "@effect", "left behind"), ("trailEvery", "n", "frames"), ("end", "@effect", "where it stops"), ("light", "light", ""), ("adds", "b", "drawn as light"), ("opacity", "n", "0-1"),
            ("spin", "n", "degrees a frame (keep pixel art still: rarely)"), ("rotates", "b", "drawn pointing right, turned the way it flies"), ("blockable", "b", "by the shield"), ("pierces", "b", "goes on after a hit"), ("onGround", "b", "under everybody"), ("body", "p", "[width, height] that hits"), ("sound", "@sound", ""),
        },
        ["spell"] = new[]
        {
            ("name", "s", "capitals and digits, 16 letters at most"), ("icon", "@sprite", "a 16 x 16 drawing"), ("magic", "n", "of 128"), ("cooldown", "n", "frames"), ("given", "start|talk", "start: Link has it at once; talk: somebody gives it (gift)"),
            ("sound", "@sound", ""), ("effect", "@effect", "in front of Link"), ("shoot", "shoot", "aimed the way Link looks"),
        },
    };

    public static string Tell(params string[] types)
    {
        var o = new StringBuilder();
        foreach (string t in types)
        {
            o.Append($"\n{t.ToUpperInvariant()}\n");
            foreach (var (n, k, h) in Types[t]) o.Append($"  {n}: {Kind(k)}{(h == "" ? "" : " — " + h)}\n");
        }
        return o.ToString();
    }

    private static string Kind(string k) => k switch { "n" => "number", "s" => "text", "c" => "#RRGGBB", "b" => "true/false", "p" => "[a, b]", "[]s" => "[texts]", _ when k.StartsWith("[]") => $"[{k[2..]}, ...]", _ when k.StartsWith('@') => $"name of a {k[1..]}", _ => k };

    /// <summary>What is wrong with it: "where: what". <paramref name="names"/> gives the names there are of a kind (null: not looked at).</summary>
    public static List<string> Check(string type, JsonNode v, string at, Func<string, ICollection<string>> names)
    {
        var bad = new List<string>();
        Go(type, v, at);
        return bad;

        void Go(string kind, JsonNode n, string where)
        {
            if (n == null) { bad.Add($"{where}: null"); return; }
            if (kind.StartsWith("[]"))
            {
                if (n is not JsonArray l) { bad.Add($"{where}: a list is wanted"); return; }
                for (int i = 0; i < l.Count; i++) Go(kind[2..], l[i], $"{where}[{i}]");
                return;
            }
            var is_ = n.GetValueKind();
            switch (kind)
            {
                case "n": if (is_ != JsonValueKind.Number) bad.Add($"{where}: a number is wanted"); return;
                case "s": if (is_ != JsonValueKind.String) bad.Add($"{where}: a text is wanted"); return;
                case "c": if (is_ != JsonValueKind.String || !Regex.IsMatch((string)n, @"^#[0-9A-Fa-f]{6}\z")) bad.Add($"{where}: #RRGGBB is wanted"); return;
                case "b": if (is_ is not (JsonValueKind.True or JsonValueKind.False)) bad.Add($"{where}: true or false is wanted"); return;
                case "p": if (n is not JsonArray { Count: 2 } p || p.Any(x => x?.GetValueKind() != JsonValueKind.Number)) bad.Add($"{where}: [number, number] is wanted"); return;
            }
            if (kind.StartsWith('@') || kind.Contains('|'))
            {
                if (is_ != JsonValueKind.String) { bad.Add($"{where}: a text is wanted"); return; }
                string s = (string)n;
                if (kind[0] == '@') { if (names(kind[1..]) is { } there && !there.Contains(s)) bad.Add($"{where}: there is no {kind[1..]} \"{s}\"" + (there.Count is > 0 and < 60 ? $" (there are: {string.Join(", ", there)})" : "")); }
                else if (!kind.Split('|').Contains(s)) bad.Add($"{where}: \"{s}\" is not one of {kind.Replace("|", ", ")}");
                return;
            }
            if (n is not JsonObject o) { bad.Add($"{where}: an object ({kind}) is wanted"); return; }
            foreach (var (k, x) in o)
            {
                var f = Types[kind].FirstOrDefault(t => string.Equals(t.Name, k, StringComparison.OrdinalIgnoreCase));
                if (f.Name == null) bad.Add($"{where}: a {kind} has no \"{k}\" (it has: {string.Join(", ", Types[kind].Select(t => t.Name))})");
                else Go(f.Kind, x, $"{where}.{f.Name}");
            }
        }
    }
}
