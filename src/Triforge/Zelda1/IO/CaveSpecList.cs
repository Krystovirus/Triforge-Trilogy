using System.Runtime.CompilerServices;
using System.Text;

namespace Triforge.Zelda1.IO;

internal record CaveSpecList(CaveSpecListStruct Spec, CaveSpec[] Frames)
{
	public int Count => Spec.Count;

	public CaveSpec this[int i] => Frames[i];

	[CompilerGenerated]
	protected virtual bool PrintMembers(StringBuilder builder)
	{
		RuntimeHelpers.EnsureSufficientExecutionStack();
		builder.Append("Spec = ");
		builder.Append(Spec.ToString());
		builder.Append(", Frames = ");
		builder.Append(Frames);
		builder.Append(", Count = ");
		builder.Append(Count.ToString());
		return true;
	}
}
