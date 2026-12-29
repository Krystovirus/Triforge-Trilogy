using System.Collections.Generic;
using Triforge.Classic;

namespace Triforge.Zelda1.UI;

internal static class Words
{
	private const string Alike = "АAВBЕEЗ3КKМMНHОOРPСCТTУYХX";

	private const string Own = "БГДЖИЛПЮФЦЧШЩЬЫЪ";

	private const int FirstOwn = 48;

	private static readonly Dictionary<string, string> s_russian = new Dictionary<string, string>
	{
		["- s e l e c t -"] = " - В Ы Б О Р -",
		[" name "] = " ИМЯ ",
		[" life "] = " ЖИЗНЬ ",
		["register your name"] = "НОВАЯ ИГРА",
		["elimination mode"] = "УДАЛИТЬ ИГРУ",
		["Elimination  Mode"] = " УДАЛИТЬ  ИГРУ  ",
		["Elimination End"] = "НАЗАД",
		["Press Start To Register"] = "START - НАЧАТЬ",
		["Continue"] = "ПРОДОЛЖИТЬ",
		["Save"] = "СОХРАНИТЬ",
		["Retry"] = "НЕ СОХРАНЯТЬ",
		["game over"] = "КОНЕЦ ИГРЫ",
		["link"] = "ЛИНК",
		["page"] = "СТРАНИЦА",
		["level-"] = "УРОВЕНЬ-",
		["-life-"] = "-ЖИЗНЬ-",
		["inventory"] = "ИНВЕНТАРЬ",
		["use b button"] = "НА КНОПКЕ B",
		["for this"] = "",
		["map"] = "КАРТА",
		["compass"] = "КОМПАС",
		["triforce"] = "ТРИФОРС"
	};

	[Unkept]
	private static bool s_russianLetters;

	public static string[] Letters
	{
		get
		{
			if (s_russianLetters)
			{
				return new string[4] { "А Б В Г Д Е Ж З И Й К", "Л М Н О П Р С Т У Ф Х", "Ц Ч Ш Щ Ъ Ы Ь Э Ю Я -", "0 1 2 3 4 5 6 7 8 9 ." };
			}
			return new string[4] { "A B C D E F G H I J K", "L M N O P Q R S T U V", "W X Y Z - . , ! ' & .", "0 1 2 3 4 5 6 7 8 9  " };
		}
	}

	public static void Use(string language)
	{
		s_russianLetters = language == "ru";
	}

	public static string Say(string english)
	{
		if (!s_russianLetters || !s_russian.TryGetValue(english, out string value))
		{
			return english;
		}
		return value;
	}

	public static int? Tile(char c)
	{
		c = char.ToUpperInvariant(c);
		if ((c < 'А' || c > 'Я') ? true : false)
		{
			return null;
		}
		int num = "АAВBЕEЗ3КKМMНHОOРPСCТTУYХX".IndexOf(c);
		if (num >= 0 && num % 2 == 0)
		{
			return ZeldaString.ByteFromChar("АAВBЕEЗ3КKМMНHОOРPСCТTУYХX"[num + 1]);
		}
		num = "БГДЖИЛПЮФЦЧШЩЬЫЪ".IndexOf(c);
		if (num >= 0)
		{
			return 48 + num;
		}
		return c switch
		{
			'Э' => 42, 
			'Я' => 43, 
			'Й' => 45, 
			_ => null, 
		};
	}
}
