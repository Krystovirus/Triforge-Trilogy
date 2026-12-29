namespace Triforge.Zelda1.Actors;

internal sealed class BouldersActor : Actor
{
	private const int MaxBoulders = 3;

	public static int Count;

	public BouldersActor(Game game, int x, int y)
		: base(game, ObjType.Boulders, x, y)
	{
		int random = JumperActor.JumperStartDirs.GetRandom();
		base.ObjTimer = (byte)(random * 4);
		Decoration = 0;
	}

	public override void Update()
	{
		if (base.ObjTimer != 0)
		{
			return;
		}
		if (Count < 3)
		{
			Point observedPlayerPos = base.Game.World.GetObservedPlayerPos();
			byte @byte = Dice.Now.GetByte();
			@byte = ((observedPlayerPos.X >= 128) ? ((byte)(@byte | 0x80u)) : ((byte)(@byte % 128)));
			ObjectSlot objectSlot = base.Game.World.FindEmptyMonsterSlot();
			if (objectSlot >= ObjectSlot.Monster1)
			{
				Actor obj = Actor.FromType(ObjType.Boulder, base.Game, @byte, 64);
				base.Game.World.SetObject(objectSlot, obj);
				base.ObjTimer = (byte)Dice.Now.Next(32);
			}
		}
		else
		{
			byte byte2 = Dice.Now.GetByte();
			base.ObjTimer = (byte)((base.ObjTimer + byte2) % 256);
		}
	}

	public override void Draw()
	{
	}

	public static void ClearRoomData()
	{
		Count = 0;
	}
}
