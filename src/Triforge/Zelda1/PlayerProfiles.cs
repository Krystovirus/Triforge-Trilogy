using System.Collections.Generic;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1;

internal sealed class PlayerProfiles : IInitializable
{
	public int Version { get; set; }

	public List<PlayerProfile> Profiles { get; set; }

	public void Initialize()
	{
		if (Profiles == null)
		{
			Profiles = PlayerProfile.MakeDefaults();
		}
		foreach (PlayerProfile profile in Profiles)
		{
			profile.Initialize();
		}
	}

	public static PlayerProfiles MakeDefault()
	{
		return new PlayerProfiles
		{
			Profiles = PlayerProfile.MakeDefaults()
		};
	}
}
