using System.Linq;
using Triforge.Api;

namespace StartMenuBelow;

/// <summary>The menu's words: in Russian when Triforge's own menus are, else in English (the items' names are then the API's).</summary>
internal static class Words
{
    private static bool s_ru;

    /// <summary>The language of Triforge's menus, seen in one of its texts.</summary>
    public static void Choose() => s_ru = Game.Texts.Engine.Find("panel.items")?.Text?.Any(c => c is >= '\u0400' and <= '\u04ff') == true;

    public static string Menu => s_ru ? "Меню Start" : "Start menu";
    public static string Items => s_ru ? "Предметы" : "Items";
    public static string Actions => s_ru ? "Действия" : "Do";
    public static string Pendants => s_ru ? "Кулоны" : "Pendants";
    public static string Crystals => s_ru ? "Кристаллы" : "Crystals";
    public static string Bottles => s_ru ? "Бутылки" : "Bottles";
    public static string Equipment => s_ru ? "Снаряжение" : "Equipment";
    public static string Dungeon => s_ru ? "Подземелье" : "Dungeon";
    public static string Hearts => s_ru ? "Части сердца" : "Pieces of heart";
    public static string Nothing => s_ru ? "Пусто" : "Nothing";

    // in the order of the bits of what Link can do, as the game writes them
    private static readonly string[] s_can = { "Lift", "Read", "Talk", "Pull", "Run", "Swim" };
    private static readonly string[] s_canRu = { "Поднять", "Читать", "Говорить", "Тащить", "Бежать", "Плыть" };
    public static string Can(int i) => (s_ru ? s_canRu : s_can)[i];

    public static string Of(Item item) => !s_ru ? item.Name : (item.YItem, item.Level) switch
    {
        (ItemId.Bow, 1) => "Лук", (ItemId.Bow, 2) => "Лук и стрелы", (ItemId.Bow, 3) => "Лук", (ItemId.Bow, _) => "Лук и серебряные стрелы",
        (ItemId.Boomerang, 1) => "Бумеранг", (ItemId.Boomerang, _) => "Магический бумеранг",
        (ItemId.Hookshot, _) => "Крюк-кошка", (ItemId.Bombs, _) => "Бомбы",
        (ItemId.Mushroom, 1) => "Гриб", (ItemId.Mushroom, _) => "Магический порошок",
        (ItemId.FireRod, _) => "Огненный жезл", (ItemId.IceRod, _) => "Ледяной жезл",
        (ItemId.Bombos, _) => "Бомбос", (ItemId.Ether, _) => "Этер", (ItemId.Quake, _) => "Квейк",
        (ItemId.Lamp, _) => "Лампа", (ItemId.Hammer, _) => "Магический молот",
        (ItemId.Flute, 1) => "Лопата", (ItemId.Flute, _) => "Флейта", (ItemId.BugNet, _) => "Сачок", (ItemId.Book, _) => "Книга Мудоры",
        (ItemId.CaneOfSomaria, _) => "Трость Сомарии", (ItemId.CaneOfByrna, _) => "Трость Бирны",
        (ItemId.Cape, _) => "Магический плащ", (ItemId.Mirror, _) => "Магическое зеркало", _ => item.Name,
    };

    public static string Of(Bottle bottle) => !s_ru ? bottle.Name : bottle.Content switch
    {
        BottleContent.Mushroom => "Гриб", BottleContent.Empty => "Пустая бутылка", BottleContent.RedPotion => "Красное зелье",
        BottleContent.GreenPotion => "Зелёное зелье", BottleContent.BluePotion => "Синее зелье", BottleContent.Fairy => "Фея",
        BottleContent.Bee => "Пчела", BottleContent.GoodBee => "Хорошая пчела", _ => bottle.Name,
    };
}
