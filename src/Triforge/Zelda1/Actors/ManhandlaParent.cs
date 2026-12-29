using System.Collections.Generic;

namespace Triforge.Zelda1.Actors;

internal sealed class ManhandlaParent
{
	public int PartsDied;

	public Direction FacingAtFrameBegin;

	public Direction BounceDir;

	public List<ManhandlaActor> Parts = new List<ManhandlaActor>();
}
