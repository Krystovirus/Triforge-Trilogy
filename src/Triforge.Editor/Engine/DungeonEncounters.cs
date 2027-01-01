using Triforge.Api;

namespace Triforge.Editor.Engine;

// Encounter recipes are authored spaces, not independent random prop scatter.
// All geometry uses the native room object list, with a safe central cross,
// chest approach, and matching entrances. No runtime script or external art.
internal sealed partial class DungeonDraft
{
    internal static readonly string[] EncounterNames=["Themed mix","Fenced chasm","Roller gauntlet","Pillar slalom","Spike court","Split causeway","Guard barricade"];
    private static byte[] ThemeEnemies(string theme)
    {
        string t=(theme??"").ToLowerInvariant();
        SpriteId[] types=t switch
        {
            _ when t.Contains("turtle")||t.Contains("lava")||t.Contains("fire")||t.Contains("furnace")=>[SpriteId.Kodongo,SpriteId.Terrorpin,SpriteId.ChainChomp,SpriteId.Pokey,SpriteId.MiniHelmasaur,SpriteId.Wizzrobe],
            _ when t.Contains("ice")||t.Contains("frost")||t.Contains("moon")=>[SpriteId.Pengator,SpriteId.BlueBari,SpriteId.RedBari,SpriteId.Stalfos,SpriteId.Freezor],
            _ when t.Contains("swamp")||t.Contains("water")||t.Contains("tide")||t.Contains("bog")=>[SpriteId.BlueBari,SpriteId.RedBari,SpriteId.Sluggula,SpriteId.Popo,SpriteId.Wizzrobe],
            _ when t.Contains("skull")||t.Contains("eye")||t.Contains("dark")||t.Contains("grave")=>[SpriteId.Gibdo,SpriteId.Stalfos,SpriteId.GreenStalfos,SpriteId.Poe,SpriteId.Wizzrobe],
            _ when t.Contains("castle")||t.Contains("chain")||t.Contains("banner")||t.Contains("fortress")=>[SpriteId.BlueSwordSoldier,SpriteId.GreenSwordSoldier,SpriteId.GreenSpearSoldier,SpriteId.BlueArcher,SpriteId.BallAndChainTrooper,SpriteId.Rat],
            _ when t.Contains("desert")||t.Contains("sun")=>[SpriteId.Geldman,SpriteId.Leever,SpriteId.Popo,SpriteId.GreenEyegore,SpriteId.Rope,SpriteId.Keese],
            _=>[SpriteId.Stalfos,SpriteId.GreenStalfos,SpriteId.Keese,SpriteId.Rope,SpriteId.HardhatBeetle,SpriteId.GreenEyegore,SpriteId.RedEyegore]
        };
        return types.Select(x=>(byte)x).ToArray();
    }
    private static bool Roller(byte type)=>type is >=0x5d and <=0x60;
    private Chamber PatternRoom(int p,Settings settings,int key,RoomShape shape,byte[] header,List<Patrol> patrols,
        bool treasure,bool patrol,bool far,Random lootRandom)
    {
        var r=new Random(key^0x1f32a);var mobs=new Random(key^0x5cb16);
        var parts=shape.Objects[0];
        var blocked=new List<DungeonArchitecture.Mass>();
        var theme=ThemeEnemies(settings.Theme);
        var themeName=(settings.Theme??"").ToLowerInvariant();
        bool fire=themeName.Contains("turtle")||themeName.Contains("lava")||themeName.Contains("fire");
        bool wet=themeName.Contains("swamp")||themeName.Contains("tide")||themeName.Contains("water")||themeName.Contains("bog");
        bool icy=themeName.Contains("ice")||themeName.Contains("frost");
        int[] mix=fire?[0,1,1,3,3,4,5]:wet?[0,0,2,4,4,5]:icy?[1,2,2,3,4,5]:[0,1,2,3,4,5];
        int kind=settings.Patterns>=3?Math.Clamp(settings.Patterns-3,0,5):mix[r.Next(mix.Length)];
        bool pits=settings.Pits>0 && r.Next(100)<settings.Pits;
        bool spikes=settings.Spikes>0 && r.Next(100)<settings.Spikes;
        bool trap=settings.Traps>0 && r.Next(100)<settings.Traps;
        int pitCount=0,spikeCount=0,trapCount=0;
        void Object(int id,int x,int y,int sx=0,int sy=0)=>parts.Add(RoomObjectBytes.Make(1,id,x,y,sx,sy));
        var plan=new DungeonSilhouette(key,kind,Sides(p));
        parts.AddRange(plan.Walls());
        bool Free(int x,int y,int w,int h,bool reserve=true)=>plan.Fits(x,y,w,h,reserve) &&
            !blocked.Any(m=>m.Covers(x,y,w,h));
        var pockets=(from y in Enumerable.Range(0,11) from x in Enumerable.Range(0,11)
                     select (x:10+x*4,y:10+y*4)).OrderBy(_=>r.Next()).ToArray();
        bool RailSite(bool vertical,int x,int y,int length)
        {
            int w=vertical?4:length+2,h=vertical?length+2:4;
            if(!Free(x-1,y-1,w,h))return false;
            int n=length-4;Object(vertical?0x69:0x22,x,y,n/4,n%4);
            blocked.Add(new(x-1,y-1,w,h));return true;
        }
        bool PitSite(int size)
        {
            var sites=pockets.Where(c=>Free(c.x-1,c.y-1,size+2,size+2)).OrderByDescending(c=>kind is 0 or 4?c.y:0).ToArray();
            if(sites.Length==0)return false;
            var c=sites[0];int n=size-4;Object(0xa4,c.x,c.y,n/4,n%4);
            blocked.Add(new(c.x-1,c.y-1,size+2,size+2));pitCount++;
            // Fit a real railing immediately beside the open pit if the
            // pocket can accommodate it without cutting the reserved path.
            if(!RailSite(false,c.x,c.y-3,size))RailSite(true,c.x+size+2,c.y,size);
            return true;
        }
        bool SpikeSite(int w,int h)
        {
            var sites=pockets.Where(c=>Free(c.x-1,c.y-1,w+2,h+2)).ToArray();
            if(sites.Length==0)return false;
            var c=sites[0];Object(0xdf,c.x,c.y,w/4-1,h/4-1);
            blocked.Add(new(c.x-1,c.y-1,w+2,h+2));spikeCount++;return true;
        }
        // Fill off-spine bays according to one coherent encounter theme.
        // The spatial plan is authoritative; no object can overlap its walls.
        if(pits)
        {
            for(int i=0;i<(kind is 0 or 4?2:1);i++)
                if(!PitSite(kind==4?12:8))PitSite(4);
        }
        if(spikes)
        {
            for(int i=0;i<(kind==3?3:1);i++)
                if(!SpikeSite(kind==3?8:4,kind==3?8:4))SpikeSite(4,4);
        }
        int rails=kind==1?3:kind is 0 or 4?2:1;
        foreach(var c in pockets)
        {
            if(RailSite(kind is 2 or 4,c.x,c.y,6) && --rails<=0)break;
        }
        if(settings.Decor>40)
        {
            int count=0;
            foreach(var c in pockets)
            {
                if(!Free(c.x-1,c.y-1,4,5))continue;
                Object(kind==5?0x38:0x39,c.x,c.y);blocked.Add(new(c.x-1,c.y-1,4,5));
                if(++count>=1+settings.Decor/40)break;
            }
        }
        ReceiptId? prize=null;
        if(treasure)
        {
            parts.Add(RoomObjectBytes.Make(3,0x19,22,20));
            ReceiptId[] supplies=[ReceiptId.TwentyRupees,ReceiptId.FiftyRupees,ReceiptId.ThreeBombs,ReceiptId.TenArrows];
            prize=settings.Loot switch{1=>ReceiptId.TwentyRupees,2=>ReceiptId.ThreeBombs,3=>ReceiptId.TenArrows,
                _=>far?ReceiptId.FiftyRupees:supplies[lootRandom.Next(supplies.Length)]};
        }
        var guards=new List<RmSprite>();
        var eligible=patrols.Where(g=>!patrol || g.Types.Length>0).ToArray();
        // When the original dungeon supplies a matching crew, select from
        // compatible themed banks rather than abandoning the theme for a trap.
        if(patrol && eligible.Any(g=>g.Types.Any(theme.Contains)))
            eligible=eligible.Where(g=>g.Types.Any(theme.Contains)).ToArray();
        if(trap && eligible.Any(g=>g.Traps is {Length:>0}))eligible=eligible.Where(g=>g.Traps is {Length:>0}).ToArray();
        if((patrol || trap) && eligible.Length>0)
        {
            // Select compatible native sprite banks, with motif/role weighting.
            // Alternate between the best two or three pools, not one stale mob.
            int Score(Patrol g)=>g.Types.Count(theme.Contains)*7+Math.Min(5,g.Types.Length)*2+
                (g.Sheet==header[3]?5:0)+(trap&&kind==1&&(g.Traps?.Any(Roller)==true)?25:0);
            int best=eligible.Max(Score);
            var pool=eligible.Where(g=>Score(g)>=best-10).OrderByDescending(Score).ThenBy(_=>mobs.Next()).Take(3).ToArray();
            var group=pool[mobs.Next(pool.Length)];header[3]=group.Sheet;
            bool Safe(int x,int y)=>x is >=9 and <=23 && y is >=7 and <=24 &&
                !(x>=10 && x<=17 && y>=9 && y<=12) &&
                Free(x*2-1,y*2-1,4,4,false) &&
                !guards.Any(g=>Math.Abs(g.X-x)+Math.Abs(g.Y-y)<3);
            var laneSites=(from y in Enumerable.Range(7,18) from x in Enumerable.Range(9,15) select (x,y)).Where(s=>Safe(s.x,s.y)).OrderByDescending(s=>kind==1&&plan.Fits(s.x*2-7,s.y*2-1,15,4)?1:0).ThenBy(_=>mobs.Next()).ToArray();
            if(trap && group.Traps is {Length:>0})
            {
                var traps=group.Traps.OrderBy(t=>kind==1&&!Roller(t)?1:0).ThenBy(_=>mobs.Next()).ToArray();
                foreach(var site in laneSites)
                {
                    if(!Safe(site.x,site.y))continue;
                    byte type=traps[trapCount%traps.Length];
                    // Horizontal rollers must actually have a horizontal lane.
                    if(kind==1 && traps.Any(t=>t is 0x5f or 0x60))
                    {
                        var right=traps.Where(t=>t is 0x5f or 0x60).ToArray();
                        type=right.FirstOrDefault(t=>t==(site.x<16?0x5f:0x60),right[0]);
                    }
                    guards.Add(new((byte)site.y,(byte)site.x,type));trapCount++;
                    if(trapCount>=1+(settings.Traps>=55?1:0)+(settings.Traps>=90?1:0))break;
                }
            }
            if(patrol)
            {
                var sites=(from y in Enumerable.Range(7,18) from x in Enumerable.Range(9,15) select (x,y)).ToArray();
                var themed=group.Types.Where(theme.Contains).OrderBy(_=>mobs.Next()).ToArray();
                var supporting=group.Types.Where(t=>!theme.Contains(t)).OrderBy(_=>mobs.Next()).ToArray();
                var types=themed.Length>0?themed.Concat(supporting.Take(Math.Max(1,themed.Length/2))).ToArray():supporting;
                int count=0,limit=Math.Max(1,1+settings.Enemies/20);
                foreach(var site in sites.OrderBy(_=>mobs.Next()))
                {
                    if(!Safe(site.x,site.y))continue;
                    // Cycle distinct compatible types before repeating.
                    guards.Add(new((byte)site.y,(byte)site.x,types[count%types.Length]));
                    if(++count>=limit)break;
                }
            }
        }
        string title=EncounterNames[kind+1];
        return new(title+(treasure?" treasury":""),shape,header,guards,prize)
        {Architecture=title,PitCount=pitCount,SpikeCount=spikeCount,TrapCount=trapCount,PitsHurt=pitCount>0};
    }
}

