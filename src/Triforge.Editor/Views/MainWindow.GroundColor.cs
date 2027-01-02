using Avalonia;
using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // The game has its grass in three palettes: green, dry, and one where the grass is dirt. Earth, rock and water
        // have the same colours in all of them. A path, a lake or a cliff made for green grass fits the other grounds
        // (the desert's sand too) with its palette changed: the picture stays the game's, and so does what Link meets.
        internal readonly CheckBox MatchGround=new(){Content="Match the ground's colour"};
        private const int GreenGrass=2;
        private static readonly int[] s_grasses={GreenGrass,3,4};
        private const int GrassColor=6,GrassTile=52;
        private bool _native,_matchFull;
        private int[,] _plainMap;
        private Dictionary<int,DecorBook.Mark> _plainMarks;
        internal int Recolored { get; private set; }

        private static ushort InGrass(ushort word,int from,int to)=>(word>>10&7)==from?(ushort)(word&~0x1c00|to<<10):word;

        private Dictionary<(ushort,ushort,ushort,ushort),int> TilesByWords()
        {
            var model=_w._tiles;
            var ids=new Dictionary<(ushort,ushort,ushort,ushort),int>();
            for(int i=0;i<model.Count;i++)
                ids.TryAdd((model.Square(i,0),model.Square(i,1),model.Square(i,2),model.Square(i,3)),i);
            for(int i=0;i<NewTiles.Count;i++)
                ids.TryAdd((NewTiles[i][0],NewTiles[i][1],NewTiles[i][2],NewTiles[i][3]),model.Count+i);
            return ids;
        }

        private ushort[] WordsOf(int tile)=>tile>=_w._tiles.Count?NewTiles[tile-_w._tiles.Count]:
            Enumerable.Range(0,4).Select(q=>_w._tiles.Square(tile,q)).ToArray();

        private uint[] PixelsOf(ushort[] words)
        {
            var pixels=new uint[256];
            for(int q=0;q<4;q++)
            {
                int w=words[q];
                var square=_atlas.Squares[w&511];
                var colors=_atlas.Colors[(w>>10)&7];
                for(int j=0;j<64;j++)
                {
                    int src=j^((w&0x4000)!=0?7:0)^((w&0x8000)!=0?56:0);
                    pixels[(q/2*8+j/8)*16+q%2*8+j%8]=colors[square[src]];
                }
            }
            return pixels;
        }

        // The map as the brushes know it: a piece in the ground's colours is the green piece it was made from.
        private void ReadPlainTerrain()
        {
            _plainMap=SourceMap;_plainMarks=SourceMarks??new();
            Dictionary<(ushort,ushort,ushort,ushort),int> ids=null;
            foreach(var (key,m) in _plainMarks.ToArray())
            {
                int x=key&65535,y=key>>16,tile=m.Tile;
                if(m.Terrain is not ("auto:path" or "auto:lake" or "auto:cliff") || x>=_width || y>=_height ||
                    tile<0 || tile>=_w._tiles.Count || _plainMap[y,x]!=tile)continue;
                if(tile==m.Under)
                {
                    // (the land inside a bank: the ground itself stands where the green grass was)
                    if(m.Terrain!="auto:path" && m.Biome<=0 && tile!=GrassTile && Has(GrassTile) && GrassOf(tile) is not (0 or GreenGrass))Plain(GrassTile);
                    continue;
                }
                var words=WordsOf(tile);
                int grass=s_grasses.Skip(1).FirstOrDefault(g=>words.Any(w=>(w>>10&7)==g));
                if(grass==0)continue;
                var plain=words.Select(w=>InGrass(w,grass,GreenGrass)).ToArray();
                if(!(ids??=TilesByWords()).TryGetValue((plain[0],plain[1],plain[2],plain[3]),out int green))continue;
                Plain(green);
                void Plain(int to)
                {
                    if(_plainMap==SourceMap){_plainMap=(int[,])_plainMap.Clone();_plainMarks=new(_plainMarks);}
                    _plainMap[y,x]=to;_plainMarks[key]=m with {Tile=to};
                }
            }
        }

        // The palette whose grass has the colour a ground tile has most of (0: none of them).
        private readonly Dictionary<int,int> _grasses=new();
        private int GrassOf(int ground)
        {
            var known=_grasses;
            if(known.TryGetValue(ground,out int grass))return grass;
            if(!_w._openPicture.TilePictures.TryGetValue(ground,out var px) && !TerrainPictures.TryGetValue(ground,out px))return known[ground]=0;
            uint main=px.GroupBy(c=>c).MaxBy(g=>g.Count()).Key;
            var colors=_atlas.Colors;
            static bool Near(uint a,uint b)=>Enumerable.Range(0,3).All(i=>Math.Abs((int)(a>>i*8&255)-(int)(b>>i*8&255))<=16);
            return known[ground]=s_grasses.FirstOrDefault(g=>colors[g][GrassColor]==main &&
                new[]{1,2,3,4,7}.All(i=>Near(colors[g][i],colors[GreenGrass][i])));
        }

        // The land a blended bank is drawn on, where it is not the green grass.
        private uint[] LandUnder(DecorBook.Mark mark)=>mark is not {Under:>=0}?null:
            mark.Biome>0 || MatchGround.IsChecked==true && _ground.Contains(mark.Under) && GrassOf(mark.Under)!=GreenGrass?GroundPixels(mark.Under):null;

        private void MatchGroundColor()
        {
            Recolored=0;
            if(_room || _w.UpperPainting || _atlas.Squares==null)return;
            bool match=MatchGround.IsChecked==true;
            var map=SourceMap;var old=SourceMarks??new();
            var cells=Output.Where(o=>o.Value.Terrain is "auto:path" or "auto:lake" or "auto:cliff").Select(o=>o.Key).ToList();
            // (what was painted before is matched too, when it is asked to be refined)
            if(Refining && _plainMap!=null)
                cells.AddRange(old.Where(o=>Matches(o.Value.Terrain)).Select(o=>new PixelPoint(o.Key&65535,o.Key>>16))
                    .Where(p=>p.X<_width && p.Y<_height && !Output.ContainsKey(p) && old[(p.Y<<16)|p.X].Tile==map[p.Y,p.X]));
            if(cells.Count==0 || !match && !Refining)return;
            int Ground(PixelPoint p)
            {
                if((uint)p.X>=_width || (uint)p.Y>=_height)return -1;
                if(Output.TryGetValue(p,out var m))return m.Terrain==null?m.Tile:m.Under;
                int tile=map[p.Y,p.X];
                return old.GetValueOrDefault((p.Y<<16)|p.X) is {Terrain:not null} k && k.Tile==tile?k.Under:_ground.Contains(tile)?tile:-1;
            }
            // (the ground around decides: one odd tile in it does not change the colour of a whole piece)
            int Grass(PixelPoint p)
            {
                var votes=new int[8];
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)
                    if(Ground(new(p.X+x,p.Y+y)) is >=0 and var g)votes[GrassOf(g)]+=x==0&&y==0?2:1;
                int best=s_grasses.MaxBy(g=>votes[g]);
                return votes[best]==0?GreenGrass:best;
            }
            var ids=TilesByWords();
            bool full=false;
            foreach(var p in cells)
            {
                bool planned=Output.TryGetValue(p,out var m);
                if(!planned)m=_plainMarks[(p.Y<<16)|p.X];
                else if(_plainMap!=null && m.Tile==map[p.Y,p.X])m=m with {Tile=_plainMap[p.Y,p.X]};
                if(m.Tile<0 || m.Tile>=_w._tiles.Count+NewTiles.Count)continue;
                int grass=match?Grass(p):GreenGrass;
                var words=WordsOf(m.Tile);
                int tile=m.Tile;
                if(grass!=GreenGrass && words.Any(w=>(w>>10&7)==GreenGrass))
                {
                    if(m.Tile==GrassTile && m.Under>=0 && Has(m.Under))tile=m.Under;
                    else
                    {
                        words=words.Select(w=>InGrass(w,GreenGrass,grass)).ToArray();
                        var key=(words[0],words[1],words[2],words[3]);
                        if(!ids.TryGetValue(key,out tile))
                        {
                            tile=_w._tiles.Count+NewTiles.Count;
                            if(tile>=OverworldTiles.MaxTiles){full=true;continue;}
                            NewTiles.Add(words);ids.Add(key,tile);
                        }
                        if(!Has(tile))TerrainPictures.TryAdd(tile,PixelsOf(words));
                    }
                }
                if(tile==(planned?Output[p].Tile:map[p.Y,p.X]))continue;
                Output[p]=m with {Tile=tile};Recolored++;
            }
            if(full)_matchFull=true;
        }
    }
}
