using System;
using System.IO;
using Triforge.Host.Talk;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;

namespace Triforge.Host.Lan;

/// <summary>
/// What the players say to each other. The device whose game it is gives it to all of them, the one who said it too: what a player sees over
/// their own Link, the others see. Whose it is, it knows by itself. Nothing of it is kept: not in the log, not in a report.
/// </summary>
internal sealed partial class LanPlay
{
    private const int kMostSaid = 6, kSaidIn = 5;   // one player's: no more than that many, in that many seconds

    public override void Talk()
    {
        if (!Running || State is not (NetState.Open or NetState.Joined))
            return;
        int who = Party.LastPlayer;
        UiScreens.Open(new TalkRing(who, words => Say(who, words), () => Write(who)));
    }

    // On the keys drawn on the screen: with a controller, with the fingers.
    private void Write(int who) => UiScreens.Open(new DescribeScreen(
        new(EngineTexts.TalkTitle, EngineTexts.TalkOwnHelp.Format(Words.Most), null, (-1, ""), EngineTexts.TalkSend, new[] { "" }, Words.Most), (text, _) => Say(who, new Words(Words.Typed, text))));

    private void Say(int who, Words words)
    {
        if (words.Clean() is not { } said)
            return;
        if (State == NetState.Joined && _peer != null)
            LanLink.Send(_peer, Message(w => Put(w, said)));
        else if (State == NetState.Open && who < Party.Seats.Count && Party.Seats[who] is { IsHere: true } seat)
            Spread(seat.Color, seat.Name ?? Name, said);
    }

    // From a player of another device, for everybody. Too many at once: the rest is not.
    private void Says(Guest from, BinaryReader r)
    {
        var words = Take(r).Clean();
        double now = Clock;
        while (from.Said.Count != 0 && now - from.Said.Peek() > kSaidIn)
            from.Said.Dequeue();
        if (from.Said.Count >= kMostSaid || words is not { } said)
            return;
        from.Said.Enqueue(now);
        Spread(from.Seat.Color, from.Name, said);
    }

    private void Spread(int color, string name, Words said)
    {
        var message = Message(w =>
        {
            w.Write((byte)color);
            w.Write(name);
            Put(w, said);
        });
        foreach (var g in _guests)
            LanLink.Send(g.Peer, message);
        TalkBubbles.Say(color, name, said);
    }

    // From the device whose game it is.
    private void Said(BinaryReader r)
    {
        int color = r.ReadByte();
        string name = Clean(r.ReadString());
        if (Take(r).Clean() is { } said && color < PlayerColors.Count)
            TalkBubbles.Say(color, name, said);
    }

    private static byte[] Message(Action<BinaryWriter> put)
    {
        using var m = new MemoryStream();
        using (var w = new BinaryWriter(m))
        {
            w.Write((byte)LanMessage.Talk);
            put(w);
        }
        return m.ToArray();
    }

    private static void Put(BinaryWriter w, Words said)
    {
        w.Write(said.What);
        if (said.What == Words.Typed)
            w.Write(said.Text);
    }

    private static Words Take(BinaryReader r) => r.ReadByte() is var what && what == Words.Typed ? new(what, r.ReadString()) : new(what);
}
