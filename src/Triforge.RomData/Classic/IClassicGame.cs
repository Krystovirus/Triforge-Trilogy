using System;
using System.Collections.Generic;

namespace Triforge.Classic;

public interface IClassicGame
{
	string Name { get; }

	ClassicScene Scene { get; }

	bool Modern { get; set; }

	bool Playing { get; }

	bool CanSave { get; }

	int File { get; }

	bool Begun { get; }

	IReadOnlyList<ClassicFeat> Feats { get; }

	ClassicPanel? Panel { get; }

	bool Again { get; set; }

	event Action<int>? Erased;

	void Frame(ClassicButtons buttons);

	void Draw(ClassicPicture picture);

	void Sound(short[] to, int frames, int channels);

	void Save();

	void Reset();

	void Cheer();

	void Visit(int place);

	byte[]? TakeState();

	bool GiveState(byte[] state, bool back);

	void Choose(int item);
}
