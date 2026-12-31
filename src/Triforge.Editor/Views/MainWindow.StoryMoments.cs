using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // The remaining GameStory rules are runtime decisions, not editable
    // StoryGate overrides. Keep these distinct from the four project gates.
    private static IEnumerable<GameEntry> OtherStoryRules()
    {
        foreach (var rule in Enum.GetValues<StoryRule>())
        {
            if (GameState.Gates.Any(g=>g.Rule==rule)) continue;
            string detail=rule switch
            {
                StoryRule.SpawnMenu => "Offer a starting point from chapter 2 unless the old man's cave is selected.",
                StoryRule.DarkWorldRespawn => "Remain in the Dark World after death from chapter 3.",
                StoryRule.Equipment => "Enable equipment and the Select menu once the story begins.",
                StoryRule.SaveOnDeath => "Save on death after the opening chapter.",
                StoryRule.Intro => "Link wakes to Zelda's call at chapter 0 while the Uncle is still home.",
                StoryRule.Rain => "Rain and darkness until the world reaches step 2.",
                _ => "Game.Story evaluates this rule."
            };
            yield return new(GameGroup.Changes,Events.Words(rule.ToString()),detail) { Rule=rule,
                Source="GameStory · "+rule, Quest=true };
        }
    }

    // Hints describe the stock game. They are never used to dispatch a scene,
    // assign a sprite to an absent room or change a project's flags.
    private static GameEntry DescribeMoment(GameEntry e)
    {
        if (e.Rule!=null)
        {
            e.Quest=true;
            e.Source="GameStory · "+e.Rule;
            if (e.Rule==StoryRule.GanonsTower) e.Words=[0x13b];
        }
        if (e.After && kAreaEvents.ContainsKey(e.Node.Id)) e.Quest=true;
        if (e.Group==GameGroup.Bosses)
        {
            // Dungeon.kBossRooms: rematches use different room tags. A multi-part
            // encounter has a single progression flag and one place in this list.
            e.Quest=true;
            e.Source="Dungeon · "+e.Key;
            e.Scenes=e.Node.Id switch
            {
                0xc8 or 0x33 or 0x07 => ["PendantGot"],
                0x06 or 0x5a or 0x29 or 0x90 or 0xde or 0xa4 or 0xac => ["CrystalGot","MaidenSpoke"],
                0x20 => ["AgahnimBeaten"], 0x0d => ["PyramidOpened"], _ => []
            };
            if (e.Node.Id==0x20) e.Words=[0x13f,0x140];
            if (e.Node.Id==0x0d) e.Words=[0x141];
            if (e.Sprite==0xd6) e.Words=[0x16f,0x170];
            if (e.Sprite==0xce) e.Words=[0x123];
            string effect=e.Scenes.FirstOrDefault() switch
            {
                "PendantGot" => "Heart container → dungeon prize → pendant scene",
                "CrystalGot" => "Heart container → crystal → maiden's message",
                "AgahnimBeaten" => "The castle battle leads to the Dark World.",
                "PyramidOpened" => "The tower battle leads to the pyramid opening.",
                _ when e.Node.Id==0 => "The Ganon door rule leads to the Triforce room and ending.",
                _ => "Check the rematch or room rules here."
            };
            return e with { Detail=effect };
        }
        if (e.Sprite<0) return e;
        // These handlers select text indirectly. Match the engine's tile position
        // before the map editor adds the half-tile offset for drawing each pin.
        if (e.Mark?.Source is OverworldSprite ow)
        {
            if (e.Sprite==0x3f)
            {
                int row=ow.Y&15;
                bool castle=e.Key=="area:1B" && (row==5 || row==9);
                e.Words=castle ? [row==5 ? 0xb2 : 0xb3] : Enumerable.Range(0x0f,7).ToArray();
                e.Quest=true;
                e.Source="Sprite_TutorialGuardOrBarrier";
                return e with { Group=GameGroup.People, Detail=castle ?
                    "This castle guard has a fixed line on contact." :
                    "Guards share a counter. Contact advances to the next of seven messages, then starts over." };
            }
            if (e.Sprite==0x25)
            {
                // Prep_TalkingTree subtracts 8 px from tile X * 16. Only the
                // second branch in TalkingTree_Mouth asks for an area hint.
                int hint=e.Node.Id switch { 0x58=>0x7e, 0x5d=>0x7f, 0x72=>0x80, 0x6b=>0x81, _=>0 };
                e.Words=(ow.X&1)==0 ? [0x82] : hint!=0 ? [0x7d,hint] : [0x7d];
                e.Source="TalkingTree_Mouth";
                e.Quest=true;
                return e with { Group=GameGroup.People, Detail=e.Words.Length==2 ?
                    "After the tree spits out a bomb, talk to it for a greeting and a hint for this area." :
                    "After the tree spits out a bomb, talk to it for its response." };
            }
        }
        if (e.Sprite is 0xb9 or 0xc8) e=e with { Group=GameGroup.People };
        if (e.Sprite==0x65) e.Words=[0x85,0x86,0x87,0x88];
        if (e.Sprite==0xd5) e.Words=[0x187,0x188,0x189,0x18a,0x18b,0x18c];
        // Keep incidental enemy transformations in the objects category.
        if (e.Sprite==0x0d) { e.Words=[0x17a,0x17b]; e.Source="Sprite_Cukeman"; return e with {Detail="Talk to the transformed Buzzblob to alternate between two lines."}; }
        if (e.Sprite==0x0b) { e.Words=[0x17d]; e.Source="Sprite_ChickenLady"; return e with {Detail="A Cucco that transforms into a woman speaks after a short delay."}; }
        if (e.Sprite==0x4d) { e.Words=[0x174]; e.Source="Toppo_Flustered"; return e with {Detail="Contact with a flustered Toppo can reveal a message."}; }
        if (e.Sprite==0xd2) { e.Words=[0x176]; e.Source="Sprite_D2_FloppingFish"; return e with {Detail="A rescued fish speaks as it jumps and leaves a reward."}; }
        if (e.Sprite==0xc8)
        {
            e.Words=[0x15a];
            e.Quest=true;
            e.Source="Sprite_BigFairy";
            return e with { Detail="Approach the fairy to start the conversation and restore health." };
        }
        // People.Says covers direct calls. Some handlers select a different
        // role by room or write dialogue_message_index before opening a box.
        if (e.Group==GameGroup.People && e.Sprite is not (0x79 or 0xe3) && (e.Sprite!=0x3b || e.Key=="room:107")) e.Quest=true;
        if (e.Sprite==0xb3) e.Words=e.Key=="area:80" ? [0xb6,0xb7] : [0xbc,0xbd];
        if (e.Sprite==0x2e && e.Key=="area:2A") e.Words=[];
        if (e.Sprite==0x1a && e.Key=="area:69") e.Words=[0xe1,0xe2];
        if (e.Sprite==0x3b && e.Key=="room:107") return e with {Title="Library · Book of Mudora",Detail="Dash into the shelf to knock down the book."};
        if (e.Sprite==0x16 && e.Node.Kind==MapKind.Room)
        {
            bool aginah=(e.Node.Id&255)==10; // SpritePrep.Prep_Sage
            e.Words=aginah ? [0x125,0x126,0x127,0x128,0x129] : [0x30,0x31,0x32,0x33,0x34,0x37,0x38,0x39];
            e.Source=aginah ? "Sprite_Aginah" : "Sprite_Sahasrahla";
            return e with {Title=aginah ? "Aginah · Book of Mudora" : "Sahasrahla · Pegasus Boots",
                Detail=aginah ? "The first conversation sets Aginah spoke (switch 9005). Later hints depend on the book, pendants and sword." :
                    "The green pendant and whether Link already has the boots change the elder's response."};
        }
        if (e.Sprite==0xAD) e.Scenes=e.Key=="room:0E4" ? ["OldManHome"] : ["OldManFollows"];
        if (e.Sprite==0x2E && e.Key=="area:6A") e.Scenes=["FluteKidDone"];
        if (e.Sprite==0x1A && e.Key=="area:69") e.Scenes=["SmithyPartnerHome"];
        var moment=(e.Key,e.Sprite) switch
        {
            ("area:43",0xB9) => ("Bully and pink ball · Moon Pearl","PinkBall_HandleMessage / Bully_HandleMessage",
                "Each character has a different line on contact depending on whether Link has the Moon Pearl.",new[]{0x15b,0x15c,0x15d,0x15e}),
            ("area:58",0x14) => ("Thieves' Town · pull the grate","Sprite_14_ThievesTownGrate",
                "Pull the grate in the Village of Outcasts to open the dungeon entrance.",e.Words),
            ("area:81",0x52) => ("King Zora · buy the flippers","Sprite_52_KingZora",
                "Accept the offer and pay 500 rupees. The flippers are handed over by a water sprite.",new[]{0x142,0x143,0x144,0x145,0x146}),
            ("area:4F",0xC0) => ("Catfish · Quake medallion","Catfish_BigFish",
                "Disturb the pool. The response changes if Link already has Quake.",new[]{0x12a,0x12b}),
            ("area:5E",0xB6) => ("Kiki · Palace of Darkness","Kiki_OfferInitialService / Kiki_OfferEntranceService",
                "Pay 10 rupees for Kiki to follow and 100 more at the entrance to open the palace.",new[]{0x11e,0x11f,0x120,0x11b,0x11d,0x11c}),
            ("area:16",0x36) => ("Witch · trade the mushroom","Sprite_Witch",
                "Bring the mushroom to the witch and return to the potion shop for the powder.",e.Words),
            ("room:102",0x1F) => ("Sick kid · bug net","Sprite_1F_SickKid",
                "Bring a bottle. The child gives the net and uses another line after the gift.",e.Words),
            ("area:03",0xF2) => ("Ether tablet","EtherTablet","Read the inscription with the Book of Mudora. The sword affects the result.",new[]{0x10d,0x10e}),
            ("area:30",0xF2) => ("Bombos tablet","BombosTablet","Read the inscription with the Book of Mudora. The sword affects the result.",new[]{0x10d,0x10f}),
            ("room:11C",0xB5) => ("Bomb shop · super bomb","Sprite_BombShop_Clerk",
                "Crystal and smith progress affect the super bomb offer. Game fixes can change the smith requirement.",e.Words.Concat(new[]{0x117,0x118}).Distinct().ToArray()),
            ("room:030",0xC1) => ("Agahnim takes Zelda","CutsceneAgahnim_Agahnim",
                "The tower cutscene before the first Agahnim battle.",new[]{0x13d,0x13e}),
            ("room:045",0xB7) => ("Blind · the missing maiden","Sprite_B7_BlindMaiden",
                "Talk to the maiden to start the escort. Bring her into the light in Blind's room.",e.Words),
            ("area:18",0x1D) => ("Flute · release the bird","Flute quest","Play the flute at the Kakariko weather vane.",e.Words),
            ("area:2A",0x1D) => ("Flute · dig in the grove","Flute quest","Dig up the flute in the Light World.",e.Words),
            _ => default
        };
        if (moment.Item1==null) return e;
        e.Quest=true;
        e.Source=moment.Item2;
        e.Words=moment.Item4;
        return e with { Title=moment.Item1, Detail=moment.Item3 };
    }

    // Suggested navigation between stock locations, never a scripted edge.
    private static readonly ((string map,int type) from,(string map,int type) to)[] QuestPaths =
    {
        (("area:00",0xE7),("area:16",0x36)), (("area:16",0x36),("room:109",0xE9)),
        (("area:6A",0x2E),("area:2A",0x1D)), (("area:2A",0x1D),("area:18",0x1D)),
        (("area:58",0x14),("room:045",0xB7)),
        (("room:045",0xB7),("room:0AC",0xCE)), (("room:030",0xC1),("room:020",0x7A)),
        (("room:0F0",0xAD),("room:0E4",0xAD)), (("area:69",0x1A),("room:121",0x1A)),
        (("area:62",0xB4),("area:3A",0x39)), (("room:107",0x3B),("room:10A",0x16)),
        (("room:10A",0x16),("area:30",0xB3)), (("room:00D",0x7A),("room:000",0xD6))
    };
}
