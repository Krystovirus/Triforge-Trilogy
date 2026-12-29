using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace Triforge.Zelda1;

internal static class PlayerProfileExtensions
{
	public static bool IsActive([MaybeNullWhen(false)] this PlayerProfile? profile)
	{
		if (profile != null)
		{
			return !string.IsNullOrEmpty(profile.Name);
		}
		return false;
	}

	public static int GetIndex(this List<PlayerProfile> profiles, int page, int index)
	{
		return page * 3 + index;
	}

	public static PlayerProfile? GetProfile(this List<PlayerProfile> profiles, int page, int index)
	{
		int index2 = profiles.GetIndex(page, index);
		if (index2 < profiles.Count)
		{
			return profiles[index2];
		}
		return null;
	}
}
