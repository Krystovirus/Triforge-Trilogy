using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Project events have real IDs and commands. A reference into the game's
    // tables never enters the event book, including during save/export/undo.
    internal enum GameGroup { People, Bosses, Rules, Changes, Treasure, Routes, Actors, Text, State }
    private static readonly string[] GameGroups =
    {
        "People & gifts", "Boss encounters", "Room puzzles", "Gates & world changes",
        "Chests & secrets", "Doors & travel", "Creatures & objects", "Dialogue & signs", "Story state"
    };

    internal sealed record GameEntry(GameGroup Group, string Title, string Detail, MapNode Node = null, MapEvent Mark = null)
    {
        internal string Key => StoryAddress(Node);
        internal int Sprite = -1, Phases, Slot = -1, Chest = -1;
        internal int[] Words = Array.Empty<int>();
        internal string TitleLine => Group==GameGroup.Text && Node==null ? $"0x{Words[0]:X3} · {Title}" : Title;
        internal string Destination, Search;
        internal StoryRule? Rule;
        internal bool After, Quest;
        internal string Source;
        internal string[] Scenes=Array.Empty<string>();
        internal int StateId;
        internal bool Variable;
        internal int? Condition => Node?.Kind != MapKind.Room ? null :
            Chest is >= 0 and < 6 ? 9 : Group == GameGroup.Bosses && Scenes.Length>0 ? 10 : null;
        internal string Place => (Node == null ? "Whole world" : $"{Node.Path} · {Key}") +
            (Mark == null ? "" : $" · ({Mark.X}, {Mark.Y})");
        internal string Steps => Phases == 0 ? "" : " · " + string.Join(", ",
            Enumerable.Range(0,3).Where(i => (Phases & (1<<i)) != 0).Select(i => kStoryWords[i]));
        internal string Symbol => Group switch
        {
            GameGroup.People or GameGroup.Text => "Text",
            GameGroup.Rules => "Torch", GameGroup.Bosses => "EnemiesBeaten",
            GameGroup.Treasure => "Item", GameGroup.Routes => "Door",
            GameGroup.Actors => "Action", _ => "Switch"
        };
    }

    internal sealed class GameIndex
    {
        internal readonly List<GameEntry> Entries = new();
        internal readonly List<string> Errors = new();
        internal int Maps;
    }

    internal Task<GameIndex> StoryIndexTask { get; private set; }
    private GameEntry _returnToGame;
    private async Task<GameIndex> ReadStoryIndex(List<MapNode> maps)
    {
        var result = new GameIndex();
        if (_project.Kind == ProjectKind.Game && maps.Any(m=>m.Kind==MapKind.Area))
        {
            var sprites = _sprites ?? await GameSprites.Load(_data.DataPath);
            _sprites ??= sprites;
            _gameOverlays ??= await GameEngine.GameEventOverlays();
        }
        var entries = result.Entries;
        var placed = new HashSet<StoryRule>();
        // Use the same event layer as the map editor, including changes in memory.
        // No map navigation or rendering all the world's sheets during a search.
        await GameEngine.Run(() =>
        {
            foreach (var n in maps)
            {
                try
                {
                    if (n.Kind==MapKind.Folder || StoryAddress(n)==null) continue;
                    AddMapEntries(n,entries,placed);
                    result.Maps++;
                }
                catch (Exception e) { result.Errors.Add($"{StoryAddress(n)} · {e.Message}"); }
            }
            return true;
        });
        if (_project.Kind==ProjectKind.Game)
        {
            entries.AddRange(OtherStoryRules());
            entries.Add(new(GameGroup.Changes,"The crystal maidens","After taking a crystal, the maiden's message depends on the dungeon and the crystals collected.")
                { Words=[0x132,0x133,0x134,0x135,0x136,0x137,0x138,0x139,0x13a,0x13c], Quest=true,
                  Source="SpriteMain · kCrystalMaiden_Msgs",Scenes=["CrystalGot","MaidenSpoke"] });
            if (maps.FirstOrDefault(n=>n.Kind==MapKind.Room && n.Id==0) is {} final)
                entries.Add(new(GameGroup.Changes,"Triforce room & ending","After Ganon, the hole in the final room leads to the Triforce and credits.",final)
                    { Words=[0x173], Quest=true, Destination="area:82", Source="Ending · Module19_TriforceRoom" });
            foreach (var (rule,name,_) in GameState.Gates)
                if (!placed.Contains(rule)) entries.Add(new(GameGroup.Changes,name,GateWords(rule)) { Rule=rule });
            for (int i=0;i<GameState.Switches.Length;i++)
            {
                var state=GameState.Switches[i];
                entries.Add(new(GameGroup.State,state.Name,state.Words) { StateId=GameState.First+i });
            }
            for (int i=0;i<GameState.Variables.Length;i++)
            {
                var state=GameState.Variables[i];
                entries.Add(new(GameGroup.State,state.Name,state.Words) { StateId=GameState.First+i,Variable=true });
            }
            // Include every line, including messages chosen dynamically and lines for
            // which the source table cannot identify a speaker or a physical location.
            for (int m=0;m<(_texts?.Count??0);m++)
                entries.Add(new(GameGroup.Text,$"Message {m+1} · {_texts.Short(m)}",
                    $"Shared text 0x{m:X3}. The game selects the line at run time.") { Words=new[]{m} });
        }
        for (int i=0;i<entries.Count;i++) entries[i]=DescribeMoment(entries[i]);
        foreach (var e in entries)
        {
            e.Search = $"{e.Place} {e.Title} {e.Detail} {e.Steps} {GameGroups[(int)e.Group]} {e.Destination} {e.Rule} {e.Source} {string.Join(" ",e.Scenes)}" +
                (e.Sprite<0 ? "" : $" {(SpriteId)e.Sprite} 0x{e.Sprite:X2}") +
                (e.StateId==0 ? "" : $" {(e.Variable ? "Variable" : "Switch")} {e.StateId}") +
                string.Concat(e.Words.Select(m=>$" 0x{m:X3} {_texts?.Get(m)}")) +
                string.Concat(GameGifts(e).Select(g=>" "+People.ItemName(g)));
        }
        entries.Sort((a,b) =>
        {
            int c=a.Group.CompareTo(b.Group);
            if (c==0) c=string.CompareOrdinal(a.Key??"~",b.Key??"~");
            if (c==0) c=string.CompareOrdinal(a.Title,b.Title);
            if (c==0) c=(a.Mark?.Y??-1).CompareTo(b.Mark?.Y??-1);
            if (c==0) c=(a.Mark?.X??-1).CompareTo(b.Mark?.X??-1);
            return c;
        });
        return result;
    }

    private IEnumerable<int> GameGifts(GameEntry e)
    {
        if (!People.Gives.TryGetValue(e.Sprite,out var gifts)) yield break;
        if (e.Sprite==0x73 && e.Key!="room:055" || e.Source=="Sprite_Aginah" ||
            e.Sprite==0xAD && e.Key=="room:0F0" || e.Sprite==0x3B && e.Key!="room:107" ||
            e.Sprite==0x2E && e.Key=="area:2A" || e.Sprite==0x1A && e.Key=="area:69") yield break;
        foreach (var (by,item) in gifts)
            if (e.Sprite!=0xc0 || item==0x11) yield return _sprites?.More.Gifts.GetValueOrDefault(People.GiftKey(by,item),item) ?? item;
    }

    private void AddMapEntries(MapNode n,List<GameEntry> entries,HashSet<StoryRule> placed)
    {
        int id=n.Id;
        var shape=n.Kind==MapKind.Room && _ro.Has(id) ? _ro.Get(id) : null;
        var marks=n.Kind switch
        {
            MapKind.Room => Events.OfRoom(id,MapCatalog.Title,_rm,shape,_tables),
            MapKind.Area => Events.OfArea(id,MapCatalog.Title,_ow,0,_tables),
            _ => FieldMarks(id)
        };
        void Assignment(int m,string title)
        {
            if (m>0 && m<(_texts?.Count??0)) entries.Add(new(GameGroup.Text,title,
                "Shared message assignment. The table alone does not confirm a readable tile.",n) { Words=new[]{m} });
        }
        if (n.Kind==MapKind.Room)
        {
            marks.AddRange(RoomStartMark(id));
            var h=_props.Header(id);
            for (int i=0;i<2;i++)
                if (h[5+i]!=0) entries.Add(new(GameGroup.Rules,PuzzleName(h[5+i]),
                    $"Room rule {i+1} · tag {h[5+i]}",n) { Slot=i });
            foreach (var g in GroupsFor(id))
                entries.Add(new(GameGroup.Rules,g.Name,"Custom puzzle group",n));
            if (shape!=null)
                foreach (var p in PuzzlePins(id,shape).Where(p=>!p.Output))
                    entries.Add(new(GameGroup.Rules,p.Detail,p.Where,n,
                        new MapEvent(EventKind.Sprite,p.X,p.Y,p.Kind,p.Detail)));
            foreach (var (way,to) in WaysOut(id).Where(_=>id!=0))
                entries.Add(new(GameGroup.Routes,way+" · "+MapCatalog.Title(to),"Possible route inferred from the room header. Verify the exit on the map.",n)
                    { Destination=EventBook.MapKey(true,to) });
            if (id<_tables.Telepathy.Count) Assignment(_tables.Telepathy.Get("kDungeonRoomTeleMsg",id),"Telepathic tile");
        }
        if (n.Kind==MapKind.Area)
        {
            marks.AddRange(WorldMarks(n));
            if (id<0x80)
            {
                var changes=OverlayOf(id);
                if (kAreaEvents.TryGetValue(id,out var cause) || changes.Length>0)
                    entries.Add(new(GameGroup.Changes,cause??"Area change",$"{changes.Length} tiles in the after-event layer.",n)
                        { After=true });
                foreach (int screen in OverworldMaps.ScreensOf(id,MapCatalog.IsLarge(id)))
                    if (screen<_tables.Signs.Count)
                        Assignment(_tables.Signs.Get("kOverworld_SignText",screen),$"Signs · screen {screen:X2}");
            }
        }
        var phases=new Dictionary<MapEvent,int>(ReferenceEqualityComparer.Instance);
        if (n.Kind==MapKind.Area)
        {
            // A sprite may be repeated in each chapter or placed twice in one
            // chapter. Merge only identical occurrences across chapters.
            marks.RemoveAll(m=>m.Source is OverworldSprite);
            var found=new Dictionary<(OverworldSprite,int),MapEvent>();
            for (int step=0;step<3;step++)
            {
                var counts=new Dictionary<OverworldSprite,int>();
                foreach (var s in _ow.Sprites(id,step))
                {
                    var key=(s,counts[s]=counts.GetValueOrDefault(s)+1);
                    if (!found.TryGetValue(key,out var mark))
                    {
                        mark=new MapEvent(EventKind.Sprite,s.X*16+8,s.Y*16+8,Events.SpriteName(s.Type),
                            "Overworld sprite") { Source=s };
                        found[key]=mark;
                        marks.Add(mark);
                    }
                    phases[mark]=phases.GetValueOrDefault(mark) | 1<<step;
                }
            }
            marks.AddRange(GateMarks(n,marks));
        }

        int chest=0;
        var primaryBoss=marks.Where(m=>m.Source is RmSprite {IsOverlord:false} s && s_spriteKinds.GetValueOrDefault(s.Type)==ActorKind.Boss)
            .OrderBy(m=>((RmSprite)m.Source).Type is 0x8d or 0xa3 or 0xcc or 0xcd).FirstOrDefault();
        foreach (var mark in marks)
        {
            int sprite=mark.Source switch { RmSprite { IsOverlord:false } s=>s.Type, OverworldSprite s=>s.Type, _=>-1 };
            var actor=s_spriteKinds.GetValueOrDefault(sprite,ActorKind.Prop);
            var group=mark.Kind switch
            {
                EventKind.Gate => GameGroup.Changes,
                EventKind.Chest or EventKind.Secret => GameGroup.Treasure,
                EventKind.Sprite when ReferenceEquals(mark,primaryBoss) || n.Kind!=MapKind.Room && actor==ActorKind.Boss => GameGroup.Bosses,
                EventKind.Sprite when sprite is 0x79 or 0xe3 => GameGroup.Actors,
                EventKind.Sprite when People.Says.ContainsKey(sprite) || People.Gives.ContainsKey(sprite) || sprite is 0x65 or 0x35 or 0x2c or 0xc1 or 0x1d or 0xf2 => GameGroup.People,
                EventKind.Sprite => GameGroup.Actors,
                _ => GameGroup.Routes
            };
            var title=mark.Title;
            int[] words=People.Says.GetValueOrDefault(sprite) ?? Array.Empty<int>();
            if (sprite==0x73)
            {
                title=id==0x12 ? "Priest" : "Uncle";
                words=GameScenes.All.Where(s=>s.Sprite==sprite && s.Map==StoryAddress(n)).SelectMany(s=>s.Said).Distinct().ToArray();
            }
            var entry=new GameEntry(group,title,mark.Detail,n,mark)
            {
                Sprite=sprite, Words=words, Phases=phases.GetValueOrDefault(mark),
                Chest=mark.Kind==EventKind.Chest ? chest++ : -1,
                Destination=mark.Leads ? EventBook.MapKey(mark.ToKind==MapKind.Room,mark.To) : null
            };
            if (mark.Source is GateRef g) { entry.Rule=g.Rule; placed.Add(g.Rule); }
            entries.Add(entry);
        }
    }
}
