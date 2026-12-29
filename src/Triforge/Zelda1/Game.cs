using Triforge.Zelda1.Actors;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1;

internal sealed class Game
{
	public static class Cheats
	{
		public static bool SpeedUp;

		public static bool GodMode;

		public static bool NoClip;
	}

	public Link Link;

	public readonly Sound Sound = new Sound();

	public readonly GameEnhancements Enhancements = new GameEnhancements();

	public readonly Input Input = new Input();

	public World World;

	public int FrameCounter { get; private set; }

	public Game()
	{
		World = new World(this);
	}

	public void Update()
	{
		int frameCounter = FrameCounter + 1;
		FrameCounter = frameCounter;
		World.Update();
		Input.Update();
	}

	public void Pass()
	{
		int frameCounter = FrameCounter + 1;
		FrameCounter = frameCounter;
		Input.Update();
	}

	public void Draw()
	{
		World.Draw();
	}

	public ObjectSlot ShootFireball(ObjType type, int x, int y)
	{
		if (World.TryFindEmptyMonsterSlot(out var slot))
		{
			FireballProjectile obj = new FireballProjectile(this, type, x + 4, y, 1.75f);
			World.SetObject(slot, obj);
			return slot;
		}
		return ObjectSlot.NoneFound;
	}

	public void AutoSave()
	{
		SaveFolder.SaveProfiles();
	}
}
