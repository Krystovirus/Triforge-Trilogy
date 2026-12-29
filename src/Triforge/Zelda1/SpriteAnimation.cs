namespace Triforge.Zelda1;

internal sealed class SpriteAnimation
{
	private readonly SpriteAnimationStruct _animStruct;

	public SpriteFrame[] Frames { get; }

	public SpriteFrame FrameA => Frames[0];

	public byte Length => _animStruct.Length;

	public byte Width => _animStruct.Width;

	public byte Height => _animStruct.Height;

	public SpriteAnimation(SpriteAnimationStruct animStruct, SpriteFrame[] frames)
	{
		Frames = frames;
		_animStruct = animStruct;
	}
}
