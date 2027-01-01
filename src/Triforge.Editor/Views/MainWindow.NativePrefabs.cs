namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Native templates describe only original map16 references, not
        // bundled bitmap assets. All pixels come from the player's game.
        private static readonly int[][] RedHouse=[
            [1015,1016,1017,1017,1018,1019],
            [1020,1021,1022,1022,1023,1024],
            [1026,1027,1028,1028,1029,1030],
            [1034,1035,1036,1037,1035,1038],
            [249,250,251,252,253,254]];
        private static readonly int[][] BlueHouse=[
            [1452,1453,1454,1454,1455,1456],
            [1457,1462,1459,1459,1463,1461],
            [1464,1465,1466,1466,1467,1468],
            [1469,1470,1471,1472,1470,1473],
            [249,250,251,252,253,254]];
        private static readonly int[][] BlueShop=[
            [1452,1483,1484,1485,1486,1456],
            [1457,1487,1488,1489,1490,1461],
            [1464,1465,1466,1466,1467,1468],
            [1469,1470,1471,1472,1470,1473],
            [1076,1077,251,252,1077,1475]];
        private static readonly int[][] RedShop=[
            [1015,1016,1017,1017,1018,1019],
            [1026,1027,1649,1650,1029,1030],
            [1034,1035,1651,1652,1035,1038],
            [1076,1077,251,252,1077,1475]];
        private static readonly int[][] TimberHut=[
            [233,1517,1518,234,234,235],
            [237,1519,1520,238,238,239],
            [237,238,238,238,238,239],
            [243,244,245,246,244,247],
            [1521,1522,251,252,1523,1524]];
        private static readonly int[][] SanctuaryPrefab=[
            [826,827,828,828,829,829,830,831],
            [826,827,833,834,835,836,830,831],
            [826,838,839,840,841,842,843,831],
            [845,846,847,848,849,850,851,852],
            [854,855,856,857,858,859,860,861],
            [862,863,864,865,866,864,867,868]];
        private static readonly int[][] CastleGate=[
            [1111,1184,1112,1112,1253,1254],
            [1116,1117,1118,1119,1120,1116],
            [1125,1126,1127,1128,1129,1130],
            [1189,1190,1136,1136,1258,1259]];
        private static readonly int[][] CastleTower=[
            [1141,1142,1143],[1146,1147,1148],[1150,1151,1152],[1186,1154,1187]];
        private static int NativePrefabDepth(int kind,int roof=1)=>kind==2?7:kind==3?6:kind==1 && roof==1?4:5;
        private uint[] DrawPrefab(House h)
        {
            int w=h.Width,rows=h.Front-h.Top,door=h.Entry,wide=w*16;
            var art=new uint[wide*(rows+1)*16];
            void Tile(int bank,int id,int x,int y)
            {
                var src=_masonry[(bank,id)];var key=_masonry[(bank,52)][0];
                for(int j=0;j<16;j++)for(int i=0;i<16;i++)
                {
                    uint c=src[j*16+i];if(c!=key && c>>24>=128)art[(y*16+j)*wide+x*16+i]=c;
                }
            }
            // Extend a native edge course horizontally without repeating a
            // clipped diagonal or part of a stained-glass window.
            void NativeColumn(int bank,int id,int sourceX,int x,int y)
            {
                var src=_masonry[(bank,id)];uint key=_masonry[(bank,52)][0];
                for(int j=0;j<16;j++)
                {
                    uint c=src[j*16+sourceX];
                    if(c!=key && c>>24>=128)Array.Fill(art,c,(y*16+j)*wide+x*16,16);
                }
            }
            void TileStep(int bank,int left,int right){Tile(bank,left,door,rows);Tile(bank,right,door+1,rows);}
            int BaseCol(int x,int sourceW)
            {
                if(x==0)return 0;if(x==w-1)return sourceW-1;
                if(x==1)return 1;if(x==w-2)return sourceW-2;
                return x<door?sourceW/2-1:sourceW/2;
            }
            if(h.Kind<2)
            {
                bool hut=h.Roof==3,blue=h.Roof==2,shop=h.Kind==1;
                int bank=hut?34:shop&&!blue?41:24;
                int[][] src=hut?TimberHut:shop?(blue?BlueShop:RedShop):blue?BlueHouse:RedHouse;
                int roofRows=h.Depth-1,originalRoof=src.Length-1;
                for(int y=0;y<roofRows;y++)
                {
                    // A shorter roof drops an interior course, never its
                    // eaves. A longer roof repeats the plain central course.
                    int sy=y==0?0:y==roofRows-1?originalRoof-1:y==roofRows-2?originalRoof-2:Math.Min(1,originalRoof-2);
                    for(int x=0;x<w;x++)
                    {
                        int col=BaseCol(x,6);
                        // A deep roof has an unornamented native middle
                        // course; its bolts, chimney and signs appear once.
                        if(y>1 && y<roofRows-2 && !hut)
                        {
                            int[] flat=blue?[1457,1458,1459,1459,1460,1461]:[1020,1021,1022,1022,1023,1024];
                            Tile(24,flat[BaseCol(x,6)],x,y);continue;
                        }
                        if((x==door||x==door+1) && y==roofRows-1 && h.Floors==1)col=2+x-door;
                        else if(y==roofRows-1 && x>0 && x<w-1)col=1;
                        // Preserve the native sign, chimney, and trim at
                        // their full two-/four-panel size. No sliced motifs.
                        if(shop&&blue && sy<2 && x>0 && x<w-1)
                        {
                            int l=(w-4)/2;
                            if(x>=l && x<l+4)col=1+x-l;
                            else {int[] native=BlueHouse[sy];Tile(24,native[BaseCol(x,6)],x,y);continue;}
                        }
                        if(shop&&!blue&&!hut && sy is 1 or 2 && x>0 && x<w-1)
                        {
                            if(x==door||x==door+1)col=2+x-door;
                            else {Tile(24,RedHouse[sy+1][x==1?1:x==w-2?4:2],x,y);continue;}
                        }
                        if(hut && sy<2 && x>0 && x<w-1)
                        {
                            col=x==1?1:x==2?2:3;
                        }
                        // The two native house roof courses have distinct
                        // rim and flat centre panels.
                        if(!shop&&!hut && sy==0 && w==6 && h.Entry==2)col=x;
                        Tile(bank,src[sy][col],x,y);
                    }
                }
                for(int y=roofRows;y<rows;y++)
                {
                    bool ground=y==rows-1;
                    for(int x=0;x<w;x++)
                    {
                        int id;
                        if(ground && (x==door||x==door+1))id=251+x-door;
                        else if(hut)id=x==0?1521:x==w-1?1524:x<door?1522:1523;
                        else if(shop)id=x==0?1076:x==w-1?1475:1077;
                        else id=x==0?249:x==w-1?254:x<door?250:253;
                        if(!ground && !hut && x>0 && x<w-1 && (x+1)%3!=0)id=1077;
                        Tile(hut?34:24,id,x,y);
                    }
                }
                TileStep(24,1044,1045);
            }
            else if(h.Kind==3)
            {
                for(int y=0;y<rows;y++)
                {
                    int sy=y<rows-5?0:y-(rows-6);
                    for(int x=0;x<w;x++)
                    {
                        int left=(w-8)/2,right=w-8-left;
                        bool leftWing=x>=2 && x<2+left,rightWing=x>=6+left && x<6+left+right;
                        if(leftWing || rightWing)
                        {
                            int index=leftWing?x-2:x-6-left,extra=leftWing?left:right;
                            if(sy<=2)Tile(19,leftWing?827:830,x,y);
                            else if(sy==3)NativeColumn(19,leftWing?846:851,8,x,y);
                            else if(index>=extra/2*2)
                                NativeColumn(19,SanctuaryPrefab[sy][leftWing?0:7],2,x,y);
                            else Tile(19,SanctuaryPrefab[sy][(leftWing?0:6)+index%2],x,y);
                            continue;
                        }
                        int col=x<2?x:x<6+left?x-left:x-left-right;
                        Tile(19,SanctuaryPrefab[sy][col],x,y);
                    }
                }
                // Native sanctuary stair feet are already in the bottom
                // façade course; the extra approach row remains clear.
                TileStep(24,1044,1045);
            }
            else
            {
                // Use the original pale masonry, blue roof, and royal
                // gate's complete six-panel frontage. Both turret ends and
                // the centre portal stay intact at every width.
                int face=rows-4;
                for(int y=0;y<face;y++)for(int x=0;x<w;x++)
                {
                    int id=y==0?1531:y==1?1534:x==0?1102:x==1?1134:x==w-1?1181:x==w-2?1167:1136;
                    if(y==face-1)id=x==0?1156:x==w-1?1183:1163;
                    Tile(27,id,x,y);
                }
                for(int j=0;j<4;j++)for(int x=0;x<w;x++)
                {
                    int gate=x-door+2;
                    int id=gate is >=0 and <6?CastleGate[j][gate]:x<3?CastleTower[j][x]:x>=w-3?CastleTower[j][x-w+3]:
                        j==0?1111:j==1?1116:j==2?1108:52;
                    Tile(27,id,x,face+j);
                }
                TileStep(27,1194,1194);
            }
            return art;
        }
    }
}

