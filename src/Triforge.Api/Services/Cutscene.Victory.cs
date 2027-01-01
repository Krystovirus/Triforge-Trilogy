using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Api;

// Cutscene: Link's victory, as at a dungeon's end.
public sealed partial class Cutscene
{
    /// <summary>
    /// Link's victory, as the game plays it at a dungeon's end, wherever he is: its tune, his hearts and his magic filled up, his turn with the
    /// sword, and the sword held up for so many frames. All the players' Links do it, nothing hurts them and the enemies stand still.
    /// It waits until he is free (a text read to its end, a jump over, what he carries put down). A rabbit, or Link in deep water, only turns
    /// to us. When the game plays its own just then (a boss's prize taken, Agahnim beaten), that one is it: there are never two.
    /// The sword is still up in the steps that follow at once: a page opened there shows over it, its music going on (<see cref="Presentation.Ui.UiScreen.KeepsSound"/>).
    /// <code>
    /// new Cutscene().Victory().Say("The island is safe again.").Start();
    /// </code>
    /// </summary>
    /// <param name="frames">For how long the sword is up (75).</param>
    public Cutscene Victory(int frames = 75)
    {
        _victories++;
        _steps.Add(() =>
        {
            var st = new Step { ForAll = true, Stirs = true, Cut = () => LinkVictory.Lower() };
            var stage = Stage.Waits;
            int since = 0;      // frames in that stage
            bool games = false; // it is the game's own
            void Go(Stage to) => (stage, since) = (to, -1);
            st.Update = _ =>
            {
                since++;
                st.Held = 0;
                st.PassButtons = main_module_index == 0x0e;   // (a text, to be read)
                if (LinkVictory.OfTheGame is >= 0 and var at)
                {
                    if (!games && main_module_index != 19)   // (with a pendant the tune has begun as it was taken)
                        GameSound.Instance.PlayMusic(MusicTrack.BossBeaten);
                    games = true;
                    if (at != 3)
                        return false;
                    if (stage != Stage.Up)
                        Go(Stage.Up);
                    if (since >= frames)
                        return Celebrated();
                    LinkVictory.HoldOn();
                    return false;
                }
                if (!WorldRegistry.Instance.IsPlaying)
                    return false;
                switch (stage)
                {
                    case Stage.Waits:
                        if (LinkVictory.LetGo() && since % 8 == 0)
                            st.Held = Buttons.A;
                        if ((!LinkVictory.CanTurn && !LinkVictory.CannotTurn || LinkVictory.StillFalls) && since < 60 * 10)
                            return false;
                        st.Stirs = false;
                        GameSound.Instance.PlayMusic(MusicTrack.BossBeaten);
                        Go(Stage.Fills);
                        return false;
                    case Stage.Fills:
                        LinkVictory.FaceUs();
                        if (LinkVictory.Fill() || since > 60 * 6)
                            Go(Stage.Rests);
                        return false;
                    case Stage.Rests:
                        if (since < 16)
                            return false;
                        if (LinkVictory.CanTurn)
                            LinkVictory.Turn();
                        Go(Stage.Turns);
                        return false;
                    case Stage.Turns:
                        if (LinkVictory.IsTurning && since < 120)
                            return false;
                        if (LinkVictory.CanTurn)
                            LinkVictory.Ring();
                        Go(Stage.Up);
                        LinkVictory.Raise();
                        return false;
                    default:
                        LinkVictory.Raise();
                        return since >= frames && Celebrated();
                }
            };
            return st;
        });
        return this;
    }

    private int _victories, _celebrated;
    private bool Celebrated() => ++_celebrated > 0;

    /// <summary>Its victory is still to come: it goes on while the game plays one of its own.</summary>
    internal bool WillCelebrate => _celebrated < _victories;

    private enum Stage { Waits, Fills, Rests, Turns, Up }
}
