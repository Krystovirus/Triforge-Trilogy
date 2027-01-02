using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Stable identifiers: existing modular pieces are 13-25; regional pieces
        // append from 26. Art is read from the player's own game at runtime.
        private sealed record RegionalPart(string Group,string Name,int Bank,int W,int H,int[] IDs,bool Solid,bool Key,string Mode, SmartSpec Smart=null);
        private static readonly RegionalPart[] RegionalParts =
        [
            new("Castle","Castle avenue",27,1,1,[1202,1197,1267],false,false,"path"),
            new("Castle","East–west castle wall",27,1,4,[1163,1111,1116,1108],true,true,"strip"),
            new("Castle","West face (north–south)",27,2,1,[1102,1134],true,true,"strip"),
            new("Castle","Castle turret",27,4,5,[1541,1134,1135,1167,1122,1134,1135,1167,1131,1156,1182,1183,1139,1140,1111,1547,1144,1145,1116,1121],true,true,"stamp"),
            new("Castle","Upper-floor frontage",27,1,2,[1116,1108],true,true,"strip"),
            new("Castle","Castle balcony facade",27,6,3,[1111,1112,1112,1112,1232,1233,1116,1117,1118,1119,1120,1116,1125,1126,1127,1128,1129,1130],true,true,"stamp"),
            new("Castle","Castle gatehouse",27,8,4,[1535,1536,1537,1537,1537,1537,1559,1560,1538,1539,1540,1540,1540,1540,1561,1562,1542,1543,1544,1544,1544,1544,1563,1564,1179,1545,1546,1546,1546,1546,1565,1131],true,true,"stamp"),
            new("Village","Village street",24,1,1,[978,969,974],false,false,"path"),
            new("Village","Garden hedge (horizontal)",24,1,2,[972,976],true,true,"strip"),
            new("Village","Garden hedge (vertical)",24,1,1,[1014],true,true,"strip"),
            new("Village","Market bench",24,2,1,[1058,1059],true,true,"stamp"),
            new("Village","Flowering tree",24,2,2,[963,964,967,968],true,true,"stamp"),
            new("Eastern Ruins","Temple courtyard",30,1,1,[1389],false,false,"fill"),
            new("Eastern Ruins","Stone terrace wall",30,1,3,[1324,201,903],true,true,"strip"),
            new("Eastern Ruins","Stone steps",30,3,4,[1327,1328,1327,1331,1328,1331,1331,1328,1331,1336,1328,1336],false,true,"stamp"),
            new("Eastern Ruins","Carved statue",30,2,2,[1446,1447,1448,1449],true,true,"stamp"),
            new("Eastern Ruins","Ruined arch",30,7,4,[1573,1574,1575,1576,1577,1574,1578,1579,1580,1581,1582,1583,1580,1584,1585,1586,1587,1588,1589,1586,1590,1592,1593,1594,1595,1596,1593,1597],true,true,"arch"),
            new("Eastern Ruins","Temple relief",30,2,3,[1414,1415,1421,1422,1426,1427],true,true,"stamp"),
            new("Eastern Ruins","Ruins mosaic",30,1,1,[1338],false,false,"fill"),
            new("Death Mountain","Mountain boulder",3,2,2,[314,315,322,323],true,true,"stamp"),
            new("Death Mountain","Mountain cliff face",3,1,2,[201,220],true,true,"strip"),
            new("Death Mountain","Mountain stair",3,2,4,[388,389,388,389,388,389,388,389],true,true,"stamp"),
            new("Death Mountain","Tower of Hera column",3,3,4,[416,444,445,454,455,456,471,472,397,478,479,480],true,true,"stamp"),
            new("Death Mountain","Mountain soil",3,1,1,[163],false,false,"fill"),
            new("Lost Woods","Forest stump",0,2,2,[142,143,152,153],true,true,"stamp"),
            new("Lost Woods","Forest tree",0,4,5,[174,175,69,70,176,20,21,84,137,28,29,118,144,145,146,139,154,155,156,149],true,true,"stamp"),
            new("Lost Woods","Hollow log",0,3,10,[60,61,62,72,73,74,85,86,87,94,86,95,85,86,95,94,86,106,85,86,95,94,86,95,97,98,99,102,103,104],true,true,"stamp"),
            new("Desert","Desert cactus",49,1,2,[1820,1821],true,true,"stamp"),
            new("Desert","Desert bones",49,2,2,[1835,1836,1837,1838],true,true,"stamp"),
            new("Desert","Sandstone ledge",49,1,2,[201,204],true,true,"strip"),
            new("Lake & Wetlands","Water landing (decorative)",53,2,4,[384,385,388,389,916,917,918,919],true,true,"stamp"),
            new("Lake & Wetlands","Lakeside cottage",53,6,5,[1846,1847,1848,1849,1850,1851,1852,1853,1854,1855,1856,1857,1858,1859,1860,1861,1862,1863,1521,1864,1865,1866,1864,1867,54,1868,1044,1045,1868,54],true,true,"smart",new(true,true,1,1,2,1,2,0)),
            new("Lake & Wetlands","Watergate pillar",59,2,3,[1659,1660,1664,1665,1670,1671],true,true,"stamp"),
            new("Lake & Wetlands","Watergate facade",59,4,9,[3055,3056,3057,3058,3059,3060,3061,3062,3059,3063,3064,3062,3065,3066,3067,3068,3069,3070,3071,3072,3073,3074,3075,3073,3073,3076,3077,3073,3078,3076,3077,3078,3079,3080,3081,3079],true,true,"stamp"),
            new("Dark World","Outcast street",88,1,1,[978,969,974],false,false,"path"),
            new("Dark World","Broken village house",88,6,6,[2736,2737,2738,52,2739,2740,2741,2742,2743,2743,2743,2744,2741,2742,2747,2743,2748,2749,1026,2750,2750,2751,2752,1030,2753,2754,2755,2756,2757,1038,1076,1077,2760,2761,1077,1475],true,true,"smart",new(true,true,1,1,2,1,2,0)),
            new("Dark World","Outcast statue",88,4,4,[2510,2511,2532,2533,2513,2514,2534,2535,2517,2518,2536,2537,2519,2520,2538,2539],true,true,"stamp"),
            new("Dark World","Swamp idol",112,4,5,[2838,2839,2840,2841,2842,2843,2844,2845,2850,2851,2851,2852,2853,2854,2855,2856,2862,2863,2864,2865],true,true,"stamp"),
            new("Dark World","Swamp monolith",116,4,4,[2949,2950,2950,2951,2952,2953,2953,2954,2957,2958,2953,2964,899,2957,2965,2966],true,true,"stamp"),
            new("Castle","East face (north–south)",27,2,1,[1167,1181],true,true,"strip"),
            new("Castle","Castle corner",27,3,4,[1203,1204,1134,1102,1207,1208,1102,1134,1135,1102,1156,1182],true,true,"stamp"),
            new("Eastern Ruins","Eastern shrine",30,5,6,[1370,1371,1371,1371,1372,1375,1376,1376,1376,1377,1379,1380,1376,1381,1382,1383,1379,1384,1382,1383,1389,1383,1390,1383,1378,1365,1389,1389,1363,1393],true,true,"smart",new(true,true,1,1,1,1,2,0)),
            new("Death Mountain","Hera column base",3,2,2,[471,472,478,479],true,true,"stamp"),
            new("Castle","Fortified keep",27,12,8,[],true,false,"keep"),
            new("Castle","South face (east–west)",27,1,3,[1111,1116,1108],true,true,"strip"),
            new("Castle","North face (east–west)",27,1,2,[1531,1534],true,true,"strip"),
            new("Castle","Full wall north–south",27,5,1,[1102,1134,1135,1167,1181],true,true,"strip"),
            new("Castle","Full wall east–west",27,1,7,[1531,1534,1136,1163,1111,1116,1108],true,true,"strip"),
            new("Castle","Southwest outer corner",27,6,7,[1203,1204,1134,1135,1167,1529,1102,1207,1208,1135,1209,1534,1102,1134,1135,1136,1136,1136,1102,1156,1182,1163,1163,1163,1139,1140,1111,1111,1111,1111,1144,1145,1116,1116,1116,1116,1178,1108,1108,1108,1108,1108],true,true,"stamp"),
            new("Castle","Southeast outer corner",27,6,7,[1558,1134,1135,1167,1205,1206,1534,1208,1135,1209,1210,1181,1136,1136,1136,1136,1167,1181,1163,1163,1163,1163,1183,1181,1111,1111,1111,1111,1547,1217,1116,1116,1116,1116,1121,1219,1108,1108,1108,1108,1108,1220],true,true,"stamp"),
            new("Castle","Northwest corner",27,3,3,[1167,1168,1111,1167,1173,1174,1167,1179,1180],true,true,"stamp"),
            new("Castle","Northeast corner",27,3,3,[1111,1113,1134,1242,1122,1134,1180,1131,1134],true,true,"stamp"),
            new("Castle","Northwest inner turn",27,5,5,[1158,1159,1160,1160,1161,1135,1167,1168,1111,1169,1135,1167,1173,1174,1175,1135,1167,1179,1180,1180,1135,1167,1181,240,894],true,true,"stamp"),
            new("Castle","Northeast inner turn",27,5,5,[1163,1164,1158,1215,1183,1113,1134,1135,1167,1216,1122,1134,1135,1167,1218,1131,1134,1135,1167,1179,1102,1134,1135,1167,1181],true,true,"stamp"),
            new("Castle","Southwest inner turn",27,5,5,[1163,1163,1164,1158,1167,1111,1541,1134,1135,1167,1121,1122,1134,1135,1167,1108,1131,1156,1182,1183,894,1139,1140,1111,1547],true,true,"stamp"),
            new("Castle","Southeast inner turn",27,5,5,[1134,1135,1159,1163,1163,1134,1135,1167,1168,1111,1134,1135,1167,1173,1229,1156,1182,1183,1179,1108,1140,1111,1547,1217,240],true,true,"stamp"),
            new("Castle","Smart castle wall",27,1,1,[1111,1116,1108,1134,1135,1136,1163,1167,1181,1531,1534,1208,1209,1182,1183,1113,1122,1131,1134,1159,1160,1163,1164,1167,1168,1173,1179,1208,1209,1529,1534,1558],true,false,"wallnet"),
            new("Eastern Ruins","Smart Eastern Palace frontage",30,15,8,[1406,1407,1407,1408,1407,1407,1409,1403,1410,1407,1407,1408,1407,1407,1411,1413,1414,1415,1413,1414,1415,1416,1407,1417,1414,1415,1413,1414,1415,1413,1420,1421,1422,1420,1421,1422,1420,1423,1420,1421,1422,1420,1421,1422,1420,1425,1426,1427,1428,1426,1427,1425,1429,1425,1426,1427,1428,1426,1427,1425,1425,1389,1389,1389,1389,1389,1425,1429,1425,1389,1389,1389,1389,1389,1425,1433,1389,1389,1434,1434,1434,1425,1429,1425,1434,1434,1434,1389,1389,1433,1424,1389,1389,1434,1389,1389,1441,1328,1441,1389,1389,1434,1389,1389,1412,1424,1389,1389,1434,1389,1389,1433,1328,1433,1389,1389,1434,1389,1389,1412],false,false,"smartground",new(true,false,1,1,3,0,0,8)),
            new("Eastern Ruins","Smart temple terrace",30,2,2,[1324,1324,1318,201],true,false,"smart",new(true,false,0,0,0,0,0,0)),
            new("Eastern Ruins","Smart temple steps",30,3,4,[1327,1328,1327,1331,1328,1331,1331,1328,1331,1336,1328,1336],false,false,"smartground",new(false,true,0,0,0,1,1,3)),
            new("Eastern Ruins","Smart terrace corner",30,3,3,[1323,1324,1324,1322,1318,201,1330,1319,903],true,false,"smart",new(false,false,0,0,0,0,0,0)),
            new("Death Mountain","Smart Tower of Hera frontage",3,15,8,[391,422,423,424,425,426,427,427,427,428,429,424,430,431,402,391,393,394,395,396,397,397,397,397,397,398,395,399,400,402,391,403,404,405,406,407,407,432,407,407,408,405,409,410,402,391,411,437,438,439,412,440,441,442,412,437,438,439,443,402,391,416,444,445,446,417,447,448,449,417,444,445,446,420,402,453,454,455,456,457,458,459,460,461,462,463,464,465,466,467,470,471,472,397,471,472,473,460,474,471,472,475,471,472,476,477,478,479,480,478,479,481,460,482,478,479,483,478,479,484],true,false,"smartground",new(true,false,3,3,3,0,0,4)),
            new("Death Mountain","Smart Hera upper storey",3,13,3,[393,394,395,396,397,397,397,397,397,398,395,399,400,403,404,405,406,407,407,432,407,407,408,405,409,410,411,437,438,439,412,440,441,442,412,437,438,439,443],true,false,"smart",new(true,false,3,3,0,0,0,0)),
            new("Death Mountain","Smart cliff face (east-west)",3,4,4,[201,201,201,201,220,220,220,220,201,201,201,201,227,227,227,227],true,false,"smart",new(true,true,0,0,0,0,0,0)),
            new("Death Mountain","Smart cliff face (north-south)",3,3,4,[376,339,376,339,376,339,376,339,376,339,376,339],true,false,"smart",new(false,true,0,0,0,0,0,0)),
            new("Death Mountain","Smart mountain ladder",3,2,3,[388,389,388,389,388,389],false,false,"smartground",new(false,true,0,0,0,0,0,1)),
            new("Death Mountain","Smart mountain bridge",5,7,3,[309,312,312,312,312,312,309,304,318,318,318,318,318,304,309,328,328,328,328,328,309],false,false,"smartground",new(true,false,1,1,0,0,0,2)),
            new("Death Mountain","Smart Turtle Rock plateau steps",7,2,3,[384,385,388,389,388,389],false,false,"smartground",new(false,true,0,0,0,0,0,1)),
            new("Death Mountain","Smart Turtle Rock stone portal",71,6,4,[202,2356,2357,2358,2359,376,200,2365,2366,2367,2368,339,219,2371,2372,2373,2374,390,52,2375,2376,2377,2378,52],true,false,"smart",new(false,false,0,0,0,0,0,0)),
            new("Death Mountain","Turtle Rock medallion dais",71,2,3,[2343,2344,2345,2346,2347,2348],true,false,"smartground",new(false,false,0,0,0,0,0,5)),
            new("Death Mountain","Turtle Rock warp emblem",7,2,2,[571,572,573,574],false,false,"smartground",new(false,false,0,0,0,0,0,0)),
            new("Village","Witch’s hut",22,4,6,[937,938,939,940,942,943,944,945,946,947,948,949,950,951,952,953,954,251,252,955,956,957,958,959],true,false,"smart",new(false,false,0,0,0,0,0,0)),
            new("Lake & Wetlands","Smart waterfall curtain",15,3,4,[696,696,696,696,696,696,695,708,695,714,715,716],false,false,"smartground",new(true,true,1,1,0,0,2,6)),
            new("Zora Domain","Smart Zora waterfall",129,7,3,[786,787,787,787,787,787,788,694,695,695,695,695,695,697,701,714,797,797,797,716,704],false,false,"smartground",new(true,true,1,1,0,1,1,6)),
            new("Zora Domain","Zora river shallows",129,1,1,[711],false,false,"smartground",new(true,true,0,0,0,0,0,7)),
            new("Zora Domain","Zora deep water",129,1,1,[717],false,false,"smartground",new(true,true,0,0,0,0,0,6)),
            new("Zora Domain","Zora waterfall rock",129,1,1,[3348],true,false,"smart",new(false,false,0,0,0,0,0,0)),
            new("Death Mountain","Cloud bank",5,1,1,[274,273,275,277,282,283,287,288,289,298],false,false,"cloud"),
            new("Death Mountain","Sky void",5,1,1,[272],false,false,"pit"),
            new("Death Mountain","Mountain abyss",5,1,1,[632],false,false,"pit"),
            new("Village","Smart witch's hut roof",22,4,3,[937,938,939,940,942,943,944,945,946,947,948,949],true,false,"smart",new(true,false,1,1,0,0,0,0)),
            new("Village","Witch's hut doorway",22,4,2,[954,251,252,955,956,957,958,959],true,false,"smartground",new(false,false,0,0,0,0,0,9)),
            new("Death Mountain","Smart Dark Mountain cliff",67,4,4,[201,201,201,201,220,220,220,220,201,201,201,201,227,227,227,227],true,false,"smart",new(true,true,0,0,0,0,0,0)),
            new("Death Mountain","Smart Dark Mountain ladder",67,2,3,[388,389,388,389,388,389],false,false,"smartground",new(false,true,0,0,0,0,0,1)),
            new("Death Mountain","Smart Turtle Rock ledge",71,3,2,[656,656,656,285,285,285],true,false,"smart",new(true,false,0,0,0,0,0,0)),
            new("Zora Domain","Smart rocky gorge wall",15,3,4,[301,196,196,301,196,196,206,196,196,206,196,196],true,false,"smart",new(false,true,0,0,0,0,0,0)),
            // Dark World construction: exact native map16 footprints extracted from the
            // Outcast village (0x58), Palace of Darkness (0x5e), Dark Mountain (0x43),
            // Swamp of Evil (0x70) and Mire entrance fields (0x74). IDs are appended
            // so all previously saved piece identities keep their original meaning.
            new("Dark World","Outcast manor",88,6,5,[1015,1016,1017,1017,1018,1019,1020,1646,1022,1022,1654,1024,1026,1027,2498,2499,1029,1030,1034,1035,1036,1037,1035,1038,1076,1077,251,252,1077,1475],true,true,"smart",new(true,false,1,1,2,0,0,0)),
            new("Dark World","Outcast timber shed",88,4,4,[233,234,234,235,237,238,238,239,243,244,244,247,1076,2763,2764,1475],true,true,"smart",new(false,true,0,0,0,1,2,0)),
            new("Dark World","Outcast timber roof",88,4,3,[233,234,234,235,237,238,238,239,243,244,244,247],true,true,"smart",new(true,true,1,1,0,1,1,0)),
            new("Dark World","Outcast hedge east-west",88,3,2,[971,972,973,975,976,977],true,true,"smart",new(true,false,1,1,0,0,0,0)),
            new("Dark World","Outcast hedge north-south",88,1,3,[1012,1014,1002],true,true,"smart",new(false,true,0,0,0,1,1,0)),
            new("Dark World","Outcast paved courtyard",88,1,1,[970],false,false,"fill"),
            new("Dark World","Outcast market bench",88,2,1,[1058,1059],true,true,"stamp"),
            new("Dark World","Outcast decorative grate",88,3,3,[2500,2501,2502,2503,2504,2505,2507,2508,2509],true,false,"smart",new(true,true,1,1,0,1,1,0)),
            new("Dark World","Palace of Darkness entrance",94,13,9,[2680,2681,2681,2681,2681,2681,2681,2681,2681,2681,2681,2681,2682,2683,2684,2684,2684,2684,2684,2684,2684,2684,2684,2684,2684,2685,2683,2684,2684,2684,2684,2684,2684,2684,2684,2684,2684,2684,2685,2683,2684,2684,2684,2684,2684,2684,2684,2684,2684,2684,2684,2685,2688,2689,2689,2690,2684,2691,2689,2690,2684,2691,2689,2689,2692,2693,2694,2695,2799,2689,2800,2801,2799,2689,2800,2694,2695,2693,2701,2702,2703,2704,2802,2704,2803,2704,2802,2704,2702,2703,2701,2706,2707,2708,2804,2805,2804,2806,2804,2805,2804,2707,2708,2706,2626,2627,742,2807,2808,2807,742,2807,2808,2807,742,2626,2627],true,false,"smartground",new(false,false,0,0,0,0,0,10)),
            new("Dark World","Palace of Darkness roof course",94,3,2,[2680,2681,2682,2683,2684,2685],true,false,"smart",new(true,true,1,1,0,1,0,0)),
            new("Dark World","Palace of Darkness stone column",94,1,3,[2693,2701,2706],true,true,"stamp"),
            new("Dark World","Palace of Darkness carved face",94,2,3,[2694,2695,2702,2703,2707,2708],true,true,"stamp"),
            new("Dark World","Palace of Darkness stair",94,1,2,[2803,2806],false,false,"smartground",new(false,true,0,0,0,0,0,1)),
            new("Dark World","Dark Mountain bridge",67,7,3,[2163,2163,2164,312,2249,2250,2163,2160,2160,2165,2168,2167,2262,2160,2163,2163,2169,2173,2275,2276,2163],false,false,"smartground",new(true,false,3,3,0,0,0,2)),
            new("Dark World","Mire shrine platform",112,8,8,[2888,2889,2890,2891,2892,2893,2894,2895,2897,2891,2898,2899,2900,2898,2892,2901,2897,2902,2903,2904,2904,2905,2906,2901,2897,2902,2907,2908,2909,2910,2906,2901,2897,2902,2907,2911,2912,2910,2906,2901,2897,2902,2913,2914,2914,2915,2906,2901,2897,2916,2917,2917,2917,2917,2918,2901,2921,2922,2923,2924,2925,2926,2927,2928],false,false,"smartground",new(false,false,0,0,0,0,0,11)),
            new("Dark World","Mire shrine stairs",112,2,3,[2924,2925,2930,2931,2930,2931],false,false,"smartground",new(false,true,0,0,0,1,1,1)),
            new("Dark World","Mire emblem landing",112,4,3,[2874,2875,2876,2877,2882,2883,2884,2885,2890,2891,2892,2893],false,false,"smartground",new(false,false,0,0,0,0,0,0)),
            new("Dark World","Mire guardian idol",116,2,3,[1659,1660,1664,1665,1670,1671],true,true,"stamp"),
        ];
        private static RegionalPart RegionPart(int kind)=>kind>=26 && kind<26+RegionalParts.Length?RegionalParts[kind-26]:null;
        internal static string[] RegionNames => RegionalParts.Select(p=>p.Group).Distinct().ToArray();
        private static string PieceGroup(int kind)=>RegionPart(kind)?.Group ?? "Village";
        private static bool IsWallNetwork(int kind)=>RegionPart(kind)?.Mode=="wallnet";
        private static bool IsRegionalArea(int kind)=>RegionPart(kind)?.Mode is "fill" or "path";
        private static bool PieceSolid(PartCell part)
        {
            if(RegionPart(part.Kind) is { } region)
            {
                if(region.Mode=="keep")return (part.Panel-1)/region.W<region.H-1;
                if(region.Mode=="arch")return (part.Panel-1)%region.W is 0 or 1 || (part.Panel-1)%region.W>=region.W-2;
                if(region.Name=="Stone steps")return (part.Panel-1)%region.W is 0 or 2;
                return region.Solid;
            }
            return part.Kind is not (21 or 25) && (part.Kind!=22 || (part.Panel-1)%6 is 0 or 5);
        }
        private uint[] _regionalKeepArt;
        private uint[] RegionalArt(RegionalPart r,PartCell part,Func<int,int,PartCell> at)
        {
            if(r.Mode=="wallnet")return SmartCastleWall(part.Kind,at);
            if(r.Mode=="cloud")return CloudBank(r,part.Kind,at);
            if(r.Mode=="keep")
            {
                // Reuse the existing complete, native-art fortress renderer.
                // Each original 16×16 panel retains one modular footprint.
                _regionalKeepArt??=DrawBuilding(new House(0,7,12,7,2,1,1,0,"regional-keep",0));
                int panel=Math.Clamp(part.Panel-1,0,r.W*r.H-1);
                var result=new uint[256];
                for(int y=0;y<16;y++)
                    Array.Copy(_regionalKeepArt,(panel/r.W*16+y)*r.W*16+(panel%r.W)*16,result,y*16,16);
                return result;
            }
            if(r.Mode=="path")
            {
                // Choose the native centre and corresponding borders. Rotate the
                // side edge into a cap and use it only along exposed boundaries.
                var center=(uint[])_masonry[(r.Bank,r.IDs[0])].Clone();
                var left=_masonry[(r.Bank,r.IDs[1])];
                var right=_masonry[(r.Bank,r.IDs[2])];
                bool l=at(-1,0).Kind!=part.Kind,rr=at(1,0).Kind!=part.Kind;
                bool top=at(0,-1).Kind!=part.Kind,bottom=at(0,1).Kind!=part.Kind;
                for(int y=0;y<16;y++)for(int x=0;x<16;x++)
                {
                    int i=y*16+x;
                    if(l && x<5)center[i]=left[i];
                    if(rr && x>=11)center[i]=right[i];
                    if(top && y<5 && (!l||x>=5)&&(!rr||x<11))center[i]=left[x*16+y];
                    if(bottom && y>=11 && (!l||x>=5)&&(!rr||x<11))center[i]=right[x*16+y];
                }
                return center;
            }
            var pixels=(uint[])_masonry[(r.Bank,r.IDs[Math.Clamp(part.Panel-1,0,r.IDs.Length-1)])].Clone();
            if(r.Key)
            {
                uint matte=_masonry[(r.Bank,52)][0];
                for(int n=0;n<pixels.Length;n++)if(pixels[n]==matte)pixels[n]=0;
            }
            return pixels;
        }
    }
}
