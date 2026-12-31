namespace Triforge.Api;

/// <summary>
/// A look that plays an animation with a clock of its own, once or in a loop: <see cref="SpritePictures.Play"/>, <see cref="SpritePictures.Hold"/>.
/// Give it to an actor (<see cref="Actor.Look"/>) and call <see cref="Tick"/> once a frame; put the actor's own look back when <see cref="IsOver"/>.
/// </summary>
public interface IActorAnimation : ILook
{
    /// <summary>It was played to its end (never, in a loop).</summary>
    bool IsOver { get; }

    /// <summary>One frame of the game more.</summary>
    void Tick();
}
