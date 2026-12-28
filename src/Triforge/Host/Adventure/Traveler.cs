using System;

namespace Triforge.Host.Adventure;

// Four directions, mirrored by the host. Boots and cap move on alternate steps.
internal static class Traveler
{
    internal const int Width=18, Height=23;
    static readonly string[] Front={
        "       ####       ",
        "     ##llll##     ",
        "    #llgggggg#    ",
        "   #lggggggddg#   ",
        "   #gggggggddd#   ",
        "  #ggllllllgggd#  ",
        "  #llyyyyyyyygg#  ",
        "# #yyahyyhhhyy# # ",
        "#p#yahhyaaaaay#p# ",
        "#fhyfppfpppphyhf# ",
        " #fyp#wpppp#wyf#  ",
        "  #yp#wpppp#wy#   ",
        "   #fpppppppf#    ",
        "  #g#ffppfff#g#   ",
        " #lggh######ggg#  ",
        " #gggghhlg#####   ",
        " #ppgdghh#sssss#  ",
        " #ff#bboy#scccs#  ",
        "  ##ggggg#sscss#  ",
        "   #ddddd#ssccs#  ",
        "    #######sss#   ",
        "    #bb#  ####    ",
        "    ####  ####    "
    };
    static readonly string[] Side={
        "        ####      ",
        "     ###lllg##    ",
        "    #llggggggg#   ",
        "   #gggggggggd#   ",
        "  #gggddddgglll#  ",
        " #ggddgggllyyyyy# ",
        " #gdggllyyyhhhhyy#",
        "#gd#lyyyyyhappph# ",
        "#d##h##hyahpppp#  ",
        "## #yhpfyhfp#wf#  ",
        "   #aahpfyfp#wpp# ",
        "   #aaahhpppppp#  ",
        "    #hahhhffff#   ",
        "   #gg#####gg#    ",
        "   #lgghhlgggg#   ",
        "  #gdggghhhggd##  ",
        "  #dg#gggghhh#ss# ",
        "  #gb#ppp#bbo#cs# ",
        "  #lg#fff#ggg#cs# ",
        "   #gd###gddd#ss# ",
        "    ######bb####  ",
        "    #bb#  #bbb#   ",
        "    ####  #####   "
    };
    static readonly string[] Back={
        "       ####       ",
        "     ##llll##     ",
        "    #llgggggg#    ",
        "   #lggggggggg#   ",
        "   #gggggggggd#   ",
        "  #gggggggggddd#  ",
        "  #ggggggggdddd#  ",
        "  #gggggggddddd#  ",
        "###dggggggdddd####",
        "#pf#dgggggddd#ff# ",
        " #fy#dggggdd#yf#  ",
        "  #ya#dgggd#ay#   ",
        "   #aa#dggd#aa#   ",
        "  #ghhh#dd#hhg#   ",
        " #lggghh##hgggg#  ",
        " #ggggghhhggggd#  ",
        " #ppgdghhggdgp#   ",
        " #ff#bbhbbbbff#   ",
        "  ##gggggggg##    ",
        "   #ddddddddd#    ",
        "    #########     ",
        "    #bb#  #bb#    ",
        "    ####  ####    "
    };
    internal static uint[] Frames()
    {
        var pixels=new uint[Width*Height*6];
        for(int frame=0;frame<6;frame++)
        {
            var rows=(frame/2) switch { 0=>Side, 1=>Back, _=>Front };
            for(int y=0;y<Height;y++)
            for(int x=0;x<Width;x++)
            {
                var rgb=rows[y][x] switch {
                    '#'=>0x201b2b, 'g'=>0x48a537, 'l'=>0xa3e540, 'd'=>0x226343,
                    'a'=>0xbc5b27, 'y'=>0xffd642, 'h'=>0x874325, 'p'=>0xffd29a, 'f'=>0xe98858,
                    'w'=>0xfffce4, 's'=>0x839bb1, 'c'=>0xa22e42, 'b'=>0x7d3e2a, 'o'=>0xffba39, _=>-1 };
                if(rgb<0) continue;
                int dy=(frame%2==1 && (y<20 || x<9))?1:0;
                if(y+dy>=Height) continue;
                pixels[(frame*Height+y+dy)*Width+x]=0xff000000u|(uint)(rgb&255)<<16|(uint)(rgb&0xff00)|(uint)(rgb>>16);
            }
        }
        return pixels;
    }
}
