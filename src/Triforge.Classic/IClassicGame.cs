namespace Triforge.Classic;

/// <summary>The player's buttons, as the NES's controller gives them, and those Triforge adds.</summary>
[Flags]
public enum ClassicButtons
{
    None = 0,
    Right = 1, Left = 2, Down = 4, Up = 8, Start = 16, Select = 32, B = 64, A = 128,
    /// <summary>The item before the one on B, and the one after it.</summary>
    ItemBefore = 256, ItemAfter = 512,
}

/// <summary>One of the two NES games, as the engine plays it.</summary>
public interface IClassicGame
{
    /// <summary>Its name, for the window.</summary>
    string Name { get; }

    /// <summary>One frame, a sixtieth of a second.</summary>
    void Frame(ClassicButtons buttons);

    /// <summary>The picture of now, as wide as <paramref name="picture"/> is.</summary>
    void Draw(ClassicPicture picture);

    /// <summary>What the light and the water need to know of the picture drawn last.</summary>
    ClassicScene Scene { get; }

    /// <summary>The same as a world in three dimensions (<see cref="ClassicStage.Shown"/>: it has one now); null: the game has none at all.</summary>
    ClassicStage? Stage => null;

    /// <summary>The new pictures (cliffs, grass, relief), or the original's own.</summary>
    bool Modern { get; set; }

    /// <summary>The hearts and the counters are on a panel beside the game: its picture is without them.</summary>
    bool CountersAway { get; set; }

    /// <summary>The sound of the frames played, mixed for that many channels.</summary>
    void Sound(short[] to, int frames, int channels);

    /// <summary>What the player has made easier in it.</summary>
    ClassicHelp Help { get; }

    /// <summary>A game file is played (not the title, nor the choice of the file).</summary>
    bool Playing { get; }

    /// <summary>The game can be saved now.</summary>
    bool CanSave { get; }
    void Save();

    /// <summary>Back to the choice of the game file.</summary>
    void Reset();

    /// <summary>The game file played, 1 to 3 (0: none).</summary>
    int File { get; }

    /// <summary>The game file played has just been begun (its time is counted from its start).</summary>
    bool Begun { get; }

    /// <summary>A game file was erased, that number: those after it take the place before theirs.</summary>
    event Action<int>? Erased;

    /// <summary>What can be achieved in it.</summary>
    IReadOnlyList<ClassicFeat> Feats { get; }

    /// <summary>The game's own sound of something found.</summary>
    void Cheer();

    /// <summary>The panel's map has its marks (<see cref="ClassicPanel.Marks"/>).</summary>
    bool WantsMarks { get; set; }

    /// <summary>A dungeon is one place: the rooms seen stay there, and one walks from one into the next (shown in three dimensions only).</summary>
    bool OpenDungeons { get => false; set { } }

    /// <summary>What a panel beside the game shows; null while nothing is played.</summary>
    ClassicPanel? Panel { get; }

    /// <summary>The tests' way to a place (--TF_PLACE): its number is the game's own affair.</summary>
    void Visit(int place);

    /// <summary>All of the game at this moment, to be taken up again; null: not a moment to keep (nothing played).</summary>
    byte[]? TakeState();

    /// <summary>
    /// The game is again at that moment (<see cref="TakeState"/>); false: it is none of this game's, and nothing changed. <paramref name="back"/>: the game goes
    /// back over what was played, nothing is heard.
    /// </summary>
    bool GiveState(byte[] state, bool back);

    /// <summary>The frames from here were played before: they are neither saved nor heard.</summary>
    bool Again { get; set; }

    /// <summary>The player touched that item of the panel: it goes on B.</summary>
    void Choose(int item);
}

/// <summary>
/// Something to achieve: done when <paramref name="Now"/> reaches <paramref name="Goal"/> (1: at once, no progress shown). Read from the game after each
/// frame, never changing it.
/// </summary>
public sealed record ClassicFeat(string Id, string Name, string Description, int Goal, Func<int> Now, bool Hidden = false);

/// <summary>A picture of the game's for the panel: width x height colours (0xAABBGGRR, 0: nothing).</summary>
public sealed record ClassicImage(int Width, int Height, uint[] Pixels);

/// <summary>An item of the panel: its picture (null: not had yet), its count, whether it is the one on B, whether it can be.</summary>
public sealed record ClassicItem(int Id, ClassicImage? Picture, int? Count, bool Chosen, bool Usable);

/// <summary>What is shown beside the game: the hearts, the counters, the items, the map.</summary>
public sealed class ClassicPanel
{
    /// <summary>Hearts in 256ths, and how many the player has at most.</summary>
    public int Hearts, MostHearts;
    public int Rupees, Keys, Bombs, MostBombs;
    public bool AnyKey;
    /// <summary>The counters' pictures.</summary>
    public ClassicImage? RupeePicture, BombPicture, KeyPicture;
    public IReadOnlyList<ClassicItem> Items = [];
    /// <summary>What is always worn or carried (sword, shield, ring...).</summary>
    public IReadOnlyList<ClassicItem> Gear = [];
    /// <summary>The map: its picture, and where the player is on it (0 to 1).</summary>
    public ClassicImage? Map;
    public float MapX, MapY;
    /// <summary>Which map it is, where the game has several (0 to 3).</summary>
    public int MapId;
    /// <summary>Which of the outside's 16 x 8 places Link has been in, where the game keeps it; null: it does not, or he is not outside.</summary>
    public bool[]? Seen;
    /// <summary>The dungeon's number; 0: outside.</summary>
    public int Level;
    /// <summary>The magic, counted as the hearts are; MostMagic 0: the game has none.</summary>
    public int Magic, MostMagic;
    /// <summary>The crystals set in the palaces' statues, of so many (0: the game has none), and Link's levels.</summary>
    public int Crystals, MostCrystals, Attack, MagicLevel, LifeLevel;
    public int Triforce;
    /// <summary>Which of its pieces: a bit each.</summary>
    public int TriforcePieces;
    public bool HasMap, HasCompass;
    /// <summary>What there is on the map worth the way, as far as Link can come (made only when <see cref="IClassicGame.WantsMarks"/>).</summary>
    public IReadOnlyList<ClassicMark> Marks = [];
    /// <summary>Another number for another map picture: the panel makes its texture again.</summary>
    public int MapVersion;
}
