using System;

namespace Triforge.Classic;

public sealed record ClassicFeat(string Id, string Name, string Description, int Goal, Func<int> Now, bool Hidden = false);
