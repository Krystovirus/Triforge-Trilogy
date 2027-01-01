namespace Triforge.Zelda2;

/// <summary>
/// Zelda II's own logic (the other parts of this class, one for each bank of the cartridge's program) and what it stands on: its memory,
/// its three registers, and the ways out to the picture (<see cref="Screen"/>), the sound (<see cref="Zelda2Sound"/>) and the buttons.
/// </summary>
public sealed partial class Zelda2Code
{
    /// <summary>The game's memory, $0000 to $07FF: where Link is, what he has, every enemy.</summary>
    public readonly byte[] R = new byte[0x800];
    /// <summary>What the cartridge keeps, $6000 to $7FFF: the three game files, and the place being played.</summary>
    public readonly byte[] Kept = new byte[0x2000];

    /// <summary>What the player has made easier.</summary>
    public Classic.ClassicHelp Help { get; } = new();
    private byte Softened(byte hit) => Help.Damage switch { 0 => hit, 1 => (byte)((hit + 1) >> 1), _ => 0 };

    private readonly byte[] _prg;
    private byte A, X, Y, S, T;
    private bool C, V, _c;
    private byte _n, _z;        // what the last result was: below zero (bit 7 of _n), zero (_z)
    private int _to;            // where the last routine that ended goes on

    public Screen Screen { get; }
    public Zelda2Sound Sound { get; }

    /// <summary>The player's buttons, as the console's controller gives them: A, B, Select, Start, Up, Down, Left, Right from bit 7 down.</summary>
    public byte Pad { get; set; }
    private int _padAt;

    /// <summary>The bank of the program at $8000.</summary>
    public int Bank { get; private set; }

    public Zelda2Code(byte[] prg, byte[] chr, int soundRate)
    {
        _prg = prg;
        Screen = new Screen(chr);
        Sound = new Zelda2Sound(prg, soundRate);
        Start();
    }

    // ---- The frame

    /// <summary>The console is switched on.</summary>
    public void Start()
    {
        Array.Clear(R);
        Screen.Reset();
        (A, X, Y, S, C, V, _n, _z) = (0, 0, 0, 0xFF, false, false, 0, 1);
        Bank = 5;
        Outside(ResetMemory);
    }

    /// <summary>One frame, a sixtieth of a second: what the game does each time the screen has been drawn, then the loading of a place when one is asked for.</summary>
    public void Frame()
    {
        Screen.BeginFrame();
        if (Screen.CallsFrames)
        {
            byte before = S;
            Push(0xFF); Push(0xFF); Push((byte)(Flags & 0xEF));
            TheFrame();
            if (S != before)
                throw new InvalidOperationException($"Zelda II: the frame did not end where it began (mode {R[0x736]}, bank {Bank}).");
        }
        // (the console does this between two frames, over several: with the screen black, and only the music going on)
        if (R[0x736] is 0x08 or 0x14 && R[0x76C] == 1)
        {
            R[0x100] = 0x40;
            Outside(LoadPlace);
            R[0x100] = 0xC0;
        }
        Sound.EndFrame();
    }

    private void Outside(Action routine)
    {
        From(0xFFFE);
        routine();
        if (_to != 0xFFFE)
            throw new InvalidOperationException($"Zelda II: a routine ended at {_to:X4} (mode {R[0x736]}, bank {Bank}).");
    }

    /// <summary>Where the three game files are in <see cref="Kept"/> (from $6000), with their copies.</summary>
    public const int Files = 0x7400, FilesSize = 0x400;
    /// <summary>The game wrote in its files since this was last put back to false.</summary>
    public bool KeptChanged { get; set; }

    /// <summary>The game's own saving of the file being played, asked for between two frames.</summary>
    public void SaveGame()
    {
        // (the game only saves with no place on the screen, and writes its copy over the place's squares: they are put back)
        byte[] before = R[..0x10], place = Kept[..(Files - 0x6000)], rest = Kept[(Files - 0x6000 + FilesSize)..];
        (byte a, byte x, byte y, int bank) = (A, X, Y, Bank);
        Bank = 5;
        Outside(SaveFile);
        before.CopyTo(R, 0);
        place.CopyTo(Kept, 0);
        rest.CopyTo(Kept, Files - 0x6000 + FilesSize);
        (A, X, Y, Bank) = (a, x, y, bank);
    }

    // ---- Its states

    /// <summary>A state being written, or read back: the same steps for both.</summary>
    internal sealed class Held(byte[]? from)
    {
        private readonly MemoryStream _to = new();
        private int _at;

        public byte[] Made => _to.ToArray();
        public void Bytes(Span<byte> v) { if (from == null) _to.Write(v); else { from.AsSpan(_at, v.Length).CopyTo(v); _at += v.Length; } }
        public void Byte(ref byte v) => Bytes(new Span<byte>(ref v));
        public void Flag(ref bool v) { byte b = (byte)(v ? 1 : 0); Byte(ref b); v = b != 0; }
        public void Number(ref int v)
        {
            Span<byte> b = stackalloc byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32LittleEndian(b, v);
            Bytes(b);
            v = System.Buffers.Binary.BinaryPrimitives.ReadInt32LittleEndian(b);
        }
    }

    /// <summary>All of the game but its three files, which stay as they are.</summary>
    internal void State(Held held)
    {
        held.Bytes(R);
        held.Bytes(Kept.AsSpan(0, Files - 0x6000));
        held.Bytes(Kept.AsSpan(Files - 0x6000 + FilesSize));
        held.Byte(ref A); held.Byte(ref X); held.Byte(ref Y); held.Byte(ref S); held.Byte(ref T); held.Byte(ref _n); held.Byte(ref _z);
        held.Flag(ref C); held.Flag(ref V); held.Flag(ref _c);
        int bank = Bank;
        held.Number(ref bank); held.Number(ref _to); held.Number(ref _padAt); held.Number(ref _told); held.Number(ref _bits);
        Bank = bank;
        Screen.State(held);
    }

    // ---- What is past the sides

    private readonly byte[] _keptR = new byte[0x800], _keptKept = new byte[0x2000];

    /// <summary>
    /// The sprites of the enemies and the things that are in the place but past the screen's sides: the game's own routine for them, once more, as if the view
    /// were <paramref name="by"/> points farther along; then all is put back as it was. The game goes on with nothing of it.
    /// </summary>
    /// <returns>false: it could not be asked now</returns>
    internal bool Beside(int by, Span<byte> sprites)
    {
        R.CopyTo(_keptR, 0);
        Kept.CopyTo(_keptKept, 0);
        var (a, x, y, s, t, c, v, _c1, n, z, to, bank, told, bits, changed) = (A, X, Y, S, T, C, V, _c, _n, _z, _to, Bank, _told, _bits, KeptChanged);
        bool done = true;
        try
        {
            int at = (R[0x72A] << 8 | R[0x72C]) + by;
            (R[0x72A], R[0x72C]) = ((byte)(at >> 8), (byte)at);
            R.AsSpan(0x200, 0x100).Fill(0xF8);
            Bank = R[0x769] & 7;
            _beside = true;
            From(0xFFFE);
            At_7D5A7();
            R.AsSpan(0x200, 0x100).CopyTo(sprites);
        }
        catch (Exception e) when (e is InvalidOperationException or IndexOutOfRangeException) { done = false; }
        _beside = false;
        _keptR.CopyTo(R, 0);
        _keptKept.CopyTo(Kept, 0);
        (A, X, Y, S, T, C, V, _c, _n, _z, _to, Bank, _told, _bits, KeptChanged) = (a, x, y, s, t, c, v, _c1, n, z, to, bank, told, bits, changed);
        return done;
    }

    private bool _beside;

    // ---- Calls

    // A call keeps where it comes from in the game's own memory, as the console does: some routines take it away, to end the one that called them too.
    private void From(int back) { Push((byte)(back >> 8)); Push((byte)back); }
    private void Back() { int low = Pull(); _to = low | Pull() << 8; }
    private void BackFromFrame() { Flags = Pull(); Back(); }

    private void Push(byte v) => R[0x100 + S--] = v;
    private byte Pull() => R[0x100 + ++S];

    /// <summary>The routine at an address the game worked out, in the bank that is in.</summary>
    private void Go(int at)
    {
        bool gone = at >= 0xC000 ? GoIn7(at) : Bank switch { 0 => GoIn0(at), 1 => GoIn1(at), 2 => GoIn2(at), 3 => GoIn3(at), 4 => GoIn4(at), 5 => GoIn5(at), 6 => GoIn6(at), _ => GoIn7(at) };
        if (!gone)
            Lost(at);
    }

    private void Lost(int at) => throw new InvalidOperationException($"Zelda II: no routine at {at:X4} of bank {Bank} (mode {R[0x736]}, routine {R[0x73D]}).");

    private byte Flags
    {
        get => (byte)(_n & 0x80 | (V ? 0x40 : 0) | 0x30 | (_z == 0 ? 2 : 0) | (C ? 1 : 0));
        set { _n = value; V = (value & 0x40) != 0; _z = (byte)(~value & 2); C = (value & 1) != 0; }
    }

    // ---- Sums

    private void Add(byte v)
    {
        int sum = A + v + (C ? 1 : 0);
        V = ((A ^ sum) & (v ^ sum) & 0x80) != 0;
        C = sum > 0xFF;
        A = (byte)sum;
    }

    private void AddOnly(byte v) => A = (byte)(A + v + (C ? 1 : 0));
    private void Sub(byte v) => Add((byte)~v);
    private void SubOnly(byte v) => A = (byte)(A - v - (C ? 0 : 1));

    // ---- Memory

    private int Word(int at) => at < 0xFF ? R[at] | R[at + 1] << 8 : Read(at) | Read(at == 0xFF ? 0 : at + 1) << 8;

    /// <summary>A byte of the game's memory, of what is kept, or of the cartridge.</summary>
    public byte Read(int at)
    {
        at &= 0xFFFF;
        if (at >= 0xC000) return _prg[0x1C000 + (at & 0x3FFF)];
        if (at >= 0x8000) return _prg[Bank << 14 | at & 0x3FFF];
        if (at >= 0x6000) return Kept[at & 0x1FFF];
        if (at < 0x2000) return R[at & 0x7FF];
        if (at < 0x4000) return _beside ? (byte)0 : Screen.Read(at & 7);
        if (at != 0x4016) return 0;
        return (byte)(0x40 | (_padAt < 8 ? Pad >> 7 - _padAt++ & 1 : 1));
    }

    private void Write(int at, byte v)
    {
        at &= 0xFFFF;
        if (at >= 0x8000) Mapper(at, v);
        else if (at >= 0x6000)
        {
            KeptChanged |= at is >= Files and < Files + FilesSize && Kept[at & 0x1FFF] != v;
            Kept[at & 0x1FFF] = v;
        }
        else if (at < 0x2000) R[at & 0x7FF] = v;
        else if (_beside) { }
        else if (at < 0x4000) Screen.Write(at & 7, v);
        else if (at == 0x4014) Screen.TakeSprites(R.AsSpan(v << 8 & 0x7FF, 0x100));
        else if (at == 0x4016) _padAt = 0;
        else if (at < 0x4018) Sound.Ask(at & 31, v);
    }

    // The cartridge is told what to put in, a bit at a time: five writes make one number.
    private int _told, _bits;

    private void Mapper(int at, byte v)
    {
        if ((v & 0x80) != 0) { (_told, _bits) = (0, 0); return; }
        _told |= (v & 1) << _bits;
        if (++_bits < 5) return;
        switch (at >> 13 & 3)
        {
            case 0 or 1 or 2 when _beside: break;
            case 0: Screen.Mirroring = _told & 3; Screen.Halves = (_told & 16) != 0; break;
            case 1: Screen.LowPictures = _told; break;
            case 2: Screen.HighPictures = _told; break;
            default: Bank = _told & 7; break;
        }
        (_told, _bits) = (0, 0);
    }
}
