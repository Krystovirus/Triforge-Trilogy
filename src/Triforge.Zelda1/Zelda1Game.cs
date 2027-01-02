using Triforge.Classic;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;
using Triforge.Zelda1.UI;

namespace Triforge.Zelda1;

/// <summary>The Legend of Zelda (1986), as the engine plays it.</summary>
public sealed class Zelda1Game : IClassicGame
{
    private readonly Game _game;
    private readonly ClassicPicture _own = new();
    private TitleScreen? _title;       // (null: past it)

    /// <param name="prg">the cartridge's program (NesRom.Prg), of a version Triforge plays</param>
    /// <param name="language">the language of its letters (NesVersion.Language)</param>
    /// <param name="saves">the folder of the game files (null: nothing kept)</param>
    /// <param name="soundRate">samples a second (0: no sound)</param>
    public Zelda1Game(byte[] prg, string language, string? saves, int soundRate)
    {
        UI.Words.Use(language);
        SaveFolder.Use(saves);
        Asset.Load(prg);
        Graphics.Picture = _own;
        _game = new Game();
        if (soundRate > 0)
            _game.Sound.Start(prg, soundRate);
        if (TitleScreen.IsIn(prg))
            _title = new TitleScreen(_game, prg);
    }

    public string Name => "The Legend of Zelda";

    internal Game Game => _game;

    public void Frame(ClassicButtons buttons)
    {
        _game.Input.Set((int)buttons);
        if (_title != null)
        {
            _title.Frame();
            _game.Pass();
            if (!_title.Over) return;
            _title = null;
            _game.World.LeaveToFiles();
            return;
        }
        _game.Update();
    }

    public void Draw(ClassicPicture picture)
    {
        Graphics.Picture = picture;
        picture.Unclip();
        picture.Into = ClassicLayer.Ground;
        picture.Modern = Graphics.Modern;
        (picture.WorldX, picture.WorldY) = _game.World.Origin;
        picture.Fill(Colours.Black);
        picture.Cards.Clear();
        _game.World.BeginPicture();
        if (_title != null) (picture.WorldX, picture.WorldY) = (0, 0);
        if (_title != null) _title.Draw(picture);
        else _game.Draw();
        if (picture.KeepCards && _title == null) _game.World.Describe(Stage);
        else Stage.Clear();
        picture.Finish(signsOnly: Stage.Shown && Stage.Curtain == 0);
        if (_title != null) Scene.Clear();
        else _game.World.Describe(Scene);
        Graphics.Picture = _own;
    }

    // ---- its states

    private StateKeeper? _keeper;

    private StateKeeper Keeper => _keeper ??= new StateKeeper(typeof(Zelda1Game).Assembly, "Triforge.Zelda1", [("game", _game)], (type, name) => new TileImage(new Asset(name)), [.. Graphics.Held, ("statues", Statues.Held)]);

    public byte[]? TakeState()
    {
        return !Playing || _game.World.Profile == null ? null : [(byte)'1', .. Keeper.Take()];
    }

    public bool GiveState(byte[] state, bool back)
    {
        var files = SaveFolder.Profiles.Profiles;
        if (state.Length < 10 || state[0] != '1') return false;
        byte[]? now = back ? null : Keeper.Take();
        try { Keeper.Give(state[1..]); }
        catch (Exception e) when (now != null && e is InvalidDataException or IOException or ArgumentException or KeyNotFoundException or InvalidCastException or NullReferenceException)
        {
            Keeper.Give(now!);
            return false;
        }
        // the game file it is of is as it was then; the other ones stay as they are
        var played = _game.World.Profile!;
        int file = files.FindIndex(p => p.Id == played.Id);
        if (file >= 0) files[file] = played;
        else if (files.Count < SaveFolder.MaxProfiles) files.Add(played);
        else if (now != null) { Keeper.Give(now); return false; }
        _title = null;
        _game.World.TakenUp();
        if (!back) _game.Sound.TakenUp();
        return true;
    }

    public bool Again
    {
        get => SaveFolder.Quiet;
        set { if (SaveFolder.Quiet != value) { SaveFolder.Quiet = _game.Sound.Quiet = value; if (!value) _game.Sound.TakenUp(); } }
    }

    public ClassicHelp Help => Game.Help;

    public bool OpenDungeons { get => World.OpenDungeons; set => World.OpenDungeons = value; }

    public bool WantsMarks { get => World.WantsMarks; set => World.WantsMarks = value; }

    public ClassicScene Scene { get; } = new();
    public ClassicStage Stage { get; } = new();

    public bool Modern { get => Graphics.Modern; set => Graphics.Modern = value; }
    public bool CountersAway { get => Graphics.CountersAway; set => Graphics.CountersAway = value; }

    public void Sound(short[] to, int frames, int channels) => _game.Sound.Take(to, frames, channels);

    public bool Playing => _game.World.IsPlayed;
    public bool CanSave => Playing;
    public void Save() => SaveFolder.SaveProfiles();
    public void Reset() => _game.World.LeaveToFiles();

    public int File
    {
        get
        {
            int at = Playing ? SaveFolder.Profiles.Profiles.IndexOf(_game.World.Profile) + 1 : 0;
            return at <= SaveFolder.MaxProfiles ? at : 0;
        }
    }

    public bool Begun => _game.World.Profile is { } p && p.GetItem(ItemSlot.Sword) == 0 && p.GetItem(ItemSlot.HeartContainers) == PlayerProfile.DefaultHearts && _game.World.PlacesSeen <= 1;

    public event Action<int>? Erased { add => SaveFolder.Erased += value; remove => SaveFolder.Erased -= value; }

    public IReadOnlyList<ClassicFeat> Feats => _feats ??= Zelda1Feats.Of(_game);
    private IReadOnlyList<ClassicFeat>? _feats;

    /// <summary>The same with no game, for their texts.</summary>
    public static IReadOnlyList<ClassicFeat> FeatTexts => Zelda1Feats.Of(null!);

    public void Cheer() => _game.Sound.PlayEffect(SoundEffect.Secret);

    public ClassicPanel? Panel => Playing ? _game.World.MakePanel() : null;

    public void Visit(int place)
    {
        if (Playing)
            _game.World.Visit(place);
    }

    public void Choose(int item)
    {
        if (!Playing)
            return;
        _game.World.Menu.SelectItem((ItemSlot)item);
        _game.Sound.PlayEffect(SoundEffect.Cursor);
    }
}
