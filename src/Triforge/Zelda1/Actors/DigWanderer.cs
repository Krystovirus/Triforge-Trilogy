using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal abstract class DigWanderer : WandererWalkerActor
{
	protected ImmutableArray<int> StateTimes;

	protected int State;

	private readonly ImmutableArray<WalkerSpec> _stateSpecs;

	public static readonly ImmutableArray<AnimationId> MoundAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkThrust_Down,
		AnimationId.LinkThrust_Down,
		AnimationId.LinkThrust_Down,
		AnimationId.LinkThrust_Down
	});

	protected DigWanderer(Game game, ObjType type, ImmutableArray<WalkerSpec> specs, ImmutableArray<int> stateTimes, int x, int y)
		: base(game, type, specs[0], 160, x, y)
	{
		base.ObjTimer = 0;
		_stateSpecs = specs;
		StateTimes = stateTimes;
	}

	public override void Update()
	{
		Move();
		UpdateDig();
	}

	protected void UpdateDig()
	{
		if (base.ObjTimer == 0)
		{
			State = (State + 1) % 6;
			base.ObjTimer = (byte)StateTimes[State];
			SetSpec(_stateSpecs[State]);
		}
		Animator.Advance();
		bool flag = State == 3;
		if (!flag)
		{
			bool flag2 = this is ZoraActor;
			if (flag2)
			{
				int state = State;
				bool flag3 = ((state == 2 || state == 4) ? true : false);
				flag2 = flag3;
			}
			flag = flag2;
		}
		if (flag)
		{
			CheckCollisions();
		}
	}

	public override void Draw()
	{
		if (State != 0)
		{
			base.Draw();
		}
	}
}
