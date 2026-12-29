using System;
using System.IO;
using System.Text.Json;
using Triforge.Classic;

namespace Triforge.Zelda1.IO;

internal static class SaveFolder
{
	public const int MaxProfiles = 3;

	private const string FileName = "zelda1.json";

	[Unkept]
	private static string? s_folder;

	[Unkept]
	private static PlayerProfiles? s_profiles;

	[Unkept]
	public static bool Quiet;

	public static PlayerProfiles Profiles => s_profiles ?? (s_profiles = Load());

	[field: Unkept]
	public static event Action<int>? Erased;

	public static void Erase(int index)
	{
		Profiles.Profiles.RemoveAt(index);
		SaveProfiles();
		SaveFolder.Erased?.Invoke(index + 1);
	}

	public static void Use(string? folder)
	{
		s_folder = folder;
		s_profiles = null;
	}

	private static PlayerProfiles Load()
	{
		string text = ((s_folder == null) ? null : Path.Combine(s_folder, "zelda1.json"));
		if (text == null || !File.Exists(text))
		{
			return PlayerProfiles.MakeDefault();
		}
		try
		{
			PlayerProfiles? obj = JsonSerializer.Deserialize(File.ReadAllText(text), JsonTypeInfos.Default.PlayerProfiles) ?? PlayerProfiles.MakeDefault();
			obj.Initialize();
			return obj;
		}
		catch (JsonException)
		{
			File.Copy(text, text + ".unreadable", true);
			return PlayerProfiles.MakeDefault();
		}
	}

	public static bool SaveProfiles()
	{
		if (s_folder == null || Quiet)
		{
			return true;
		}
		Directory.CreateDirectory(s_folder);
		string text = Path.Combine(s_folder, "zelda1.json");
		File.WriteAllText(text + ".new", JsonSerializer.Serialize(Profiles, JsonTypeInfos.Default.PlayerProfiles));
		File.Move(text + ".new", text, true);
		return true;
	}
}
