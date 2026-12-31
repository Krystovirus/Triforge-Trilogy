using Triforge.Api;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Read-only references. A route describes where the player can go, never a call.
    private void RelatedStoryEvents(List<ScriptEvent> nodes, Action<int,int,string> link)
    {
        var byMap = nodes.Where(e => e.Id > 0).ToLookup(e => e.Map);
        var scenes = nodes.SelectMany(e => e.Pages.Where(p => p.Trigger == EventTrigger.Scene && p.Scene != null)
            .Select(p => (p.Scene, e.Id))).ToLookup(x => x.Scene, x => x.Id);
        var readers = new Dictionary<string,HashSet<int>>();
        void Read(string key, int id)
        {
            if (!readers.TryGetValue(key, out var ids)) readers[key] = ids = new();
            ids.Add(id);
        }
        void Write(string key, int id, string label)
        {
            if (readers.TryGetValue(key, out var ids))
                foreach (int target in ids) link(id, target, label);
        }
        static string Map(ScriptEvent e, EventCommand c) => !string.IsNullOrEmpty(c.T) ? c.T : e.Id > 0 ? e.Map : null;
        static string Count(int n) => n switch { 0 => "Bombs", 1 => "Arrows", 2 => "Keys", 3 => "Magic", 4 => "Health", _ => "Max hearts" };
        void Route(string from, string to, string label)
        {
            foreach (var a in scenes[from])
            foreach (var b in scenes[to]) link(a,b,"Route / " + label);
        }

        // Original-game milestones. Only annotate hooks that exist in this project.
        // Several are stages of the same native sequence, not event-book commands.
        Route("UncleLeftHouse","UncleGaveSword","Castle passage");
        Route("UncleGaveSword","ZeldaFreed","Castle rescue");
        Route("ZeldaFreed","MantlePushed","Escort through the castle");
        Route("MantlePushed","ZeldaAtSanctuary","Escape passage");
        Route("ZeldaFreed","ZeldaAtSanctuary","Escort Zelda");
        Route("ZeldaAtSanctuary","PriestSentLink","Sanctuary scene");
        Route("PriestSentLink","TroughBoySpoke","Seek the elder");
        Route("TroughBoySpoke","SahasrahlaSpoke","Elder's location");
        Route("SahasrahlaSpoke","PendantGot","Pendant quest");
        Route("OldManFollows","OldManHome","Mountain escort");
        Route("SmithyPartnerHome","SmithyTookSword","Reunite the smiths");
        Route("SmithyTookSword","SmithyGaveSword","Collect the sword");
        Route("AgahnimBeaten","CrystalGot","Dark World dungeons");
        Route("CrystalGot","MaidenSpoke","Rescue a maiden");
        var gates = _book.Gates ?? new();
        bool DefaultGate(string rule) => !gates.Any(g => g.Rule == rule && g.Kind != GateKind.Game);
        if (DefaultGate("MasterSword")) Route("PendantGot","MasterSwordDrawn","Three pendants");
        if (DefaultGate("CastleBarrier")) Route("MasterSwordDrawn","AgahnimBeaten","Castle barrier");
        if (DefaultGate("GanonsTower")) Route("CrystalGot","PyramidOpened","Seven crystals to enter tower");
        foreach (var gate in gates)
        {
            string dest = gate.Rule switch { "MasterSword" => "MasterSwordDrawn", "CastleBarrier" => "AgahnimBeaten", "GanonsTower" => "PyramidOpened", _ => null };
            if (dest == null) continue;
            foreach (int id in scenes[dest])
            {
                if (gate.Kind == GateKind.Item) Read($"item{gate.A}", id);
                if (gate.Kind == GateKind.Variable) Read($"var{gate.A}", id);
                if (gate.Kind == GateKind.Switch) Read($"sw{gate.A}", id);
            }
        }
        foreach (var e in nodes)
        foreach (var p in e.Pages)
        {
            if (p.Item >= 0) Read($"item{p.Item}", e.Id);
            if (p.Variable > 0) Read($"var{p.Variable}",e.Id);
            foreach (var c in p.Commands)
            {
                int a = c.Arg(0), b = c.Arg(1), d = c.Arg(2);
                if (c.Op == "recall") foreach (int n in new[]{a,b,d}) Read($"var{n}",e.Id);
                if (c.Op == "inputnumber") Read($"var{a}",e.Id);
                if (c.Op == "variable" && c.Arg(3) == 1) Read($"var{c.Arg(4)}",e.Id);
                if (c.Op != "if") continue;
                switch (a)
                {
                    case 1: Read($"var{b}",e.Id); if (c.Arg(4)!=0) Read($"var{c.Arg(3)}",e.Id); break;
                    case 3: Read($"item{b}",e.Id); break;
                    case 4: Read("Rupees",e.Id); break;
                    case 5: Read("Health",e.Id); break;
                    case 9 when Map(e,c)!=null: Read($"chest{Map(e,c)}/{b}",e.Id); break;
                    case 10 when Map(e,c)!=null: Read($"boss{Map(e,c)}",e.Id); break;
                    case 11: Read("var9001",e.Id); break;
                    case 12: Read($"dungeon{b}/{d}",e.Id); break;
                    case 13: Read($"prize{b}/{d}",e.Id); break;
                    case 14: Read(b==0 ? "var9002" : "var9003",e.Id); break;
                    case 17: Read("Timer",e.Id); break;
                    case 18: Read($"gear{b}",e.Id); break;
                    case 19: Read(Count(b),e.Id); break;
                    case 20 when b>0 && nodes.Any(t => t.Id==b): link(b,e.Id,"Facing check"); break;
                }
            }
        }
        var vars = readers.Keys.Where(k => k.StartsWith("var")).Select(k => int.Parse(k[3..])).ToArray();
        void Variable(int n, int id) => Write($"var{n}",id,$"Variable {n} · {_book.VariableName(n)}".TrimEnd(' ','·'));
        void Item(int id, int n) => Write($"item{n}", id, $"Item / {(ItemId)n}");
        foreach (var e in nodes)
        foreach (var p in e.Pages)
        foreach (var c in p.Commands)
        {
            int a = c.Arg(0), b = c.Arg(1), id = e.Id;
            switch (c.Op)
            {
                case "transfer":
                    string dest = a switch { 0 => EventBook.MapKey(false,b), 2 => EventBook.MapKey(true,b), 3 => EventBook.FieldKey(b), _ => null };
                    if (dest == null || dest == e.Map) break;
                    foreach (var arrival in byMap[dest])
                    {
                        if (arrival.Pages.Any(q => q.Trigger == EventTrigger.Enter)) link(id,arrival.Id,"Arrival / on entry");
                        if (a == 2 && NpcRole(arrival) is string role) link(id,arrival.Id,"Place / " + role + " inside");
                    }
                    break;
                case "story": Variable(9001,id); break;
                case "follower": Variable(9004,id); break;
                case "variable":
                    foreach (var n in vars) if (n>=a && n<=Math.Max(a,b) && GameState.Variable(n)?.ReadOnly!=true) Variable(n,id);
                    break;
                case "switch":
                    foreach (var gate in gates.Where(g=>g.Kind==GateKind.Switch && g.A>=a && g.A<=Math.Max(a,b)))
                        Write($"sw{gate.A}",id,$"Gate / switch {gate.A}");
                    for (int n=Math.Max(a,9012); n<=Math.Min(9021,Math.Max(a,b));n++)
                    {
                        int kind=n<=9014 ? 0 : 1;
                        Variable(9002+kind,id);
                        Write($"prize{kind}/{n-(kind==0?9011:9014)}",id,kind==0?"Pendant":"Crystal");
                    }
                    break;
                case "prize":
                    Variable(9002+a,id);
                    Write($"prize{a}/{b}",id,a==0?"Pendant":"Crystal");
                    break;
                case "inputnumber": case "waitkey": Variable(a,id); break;
                case "memorize": Variable(a,id); Variable(b,id); Variable(c.Arg(2),id); break;
                case "chest" when Map(e,c)!=null: Write($"chest{Map(e,c)}/{a}",id,$"Chest {a} / {Map(e,c)}"); break;
                case "boss" when Map(e,c)!=null: Write($"boss{Map(e,c)}",id,$"Boss / {Map(e,c)}"); break;
                case "dungeonitem": Write($"dungeon{a}/{b}",id,$"Dungeon {a} / item {b}"); break;
                case "equip": Write($"gear{a}",id,$"Equipment / {(Equipment)a}"); break;
                case "itemlevel": Item(id,a); break;
                case "shop": case "gamegift": case "item":
                    foreach (int receipt in c.Op=="shop" && c.Arg(3)>=0 ? new[]{a,c.Arg(2)} : new[]{c.Op=="gamegift"?b:a})
                    {
                        var r = (ReceiptId)receipt;
                        ItemId item = r switch
                        {
                            ReceiptId.MagicMirror => ItemId.Mirror, ReceiptId.BookOfMudora => ItemId.Book,
                            ReceiptId.MagicBoomerang => ItemId.Boomerang, ReceiptId.FluteActive => ItemId.Flute,
                            ReceiptId.BowAndArrows or ReceiptId.BowAndSilverArrows => ItemId.Bow,
                            ReceiptId.Bomb or ReceiptId.ThreeBombs or ReceiptId.TenBombs => ItemId.Bombs,
                            _ when r.ToString().StartsWith("BottleWith") => ItemId.Bottle,
                            _ => Enum.IsDefined(r) && Enum.TryParse<ItemId>(r.ToString(),out var found) ? found : ItemId.None
                        };
                        if (item!=ItemId.None) Item(id,(int)item);
                    }
                    break;
                case "fullheal": Write("Health",id,"Health"); Write("Magic",id,"Magic"); break;
                case "hearts": Write("Health",id,"Health"); break;
                case "maxhearts": Write("Max hearts",id,"Max hearts"); break;
                case "rupees": case "timer": case "bombs": case "arrows": case "keys": case "magic":
                    var key = char.ToUpperInvariant(c.Op[0])+c.Op[1..];
                    Write(key,id,key); break;
            }
        }
    }
}
