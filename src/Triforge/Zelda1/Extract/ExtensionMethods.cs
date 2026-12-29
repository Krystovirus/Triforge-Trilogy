using System;

namespace Triforge.Zelda1.Extract;

internal static class ExtensionMethods
{
	public static bool EqualsIgnore(this string stringA, string stringB)
	{
		return stringA.Equals(stringB, StringComparison.InvariantCultureIgnoreCase);
	}
}
