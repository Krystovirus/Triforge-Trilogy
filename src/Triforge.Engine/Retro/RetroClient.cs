using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Triforge.Diagnostics;

namespace Triforge.Retro;

/// <summary>An achievement of the site's set, as the player has it now.</summary>
public sealed record RetroAchievement(uint Id, string Title, string Description, uint Points, bool Unlocked, DateTime? At, string Badge, string LockedBadge,
    string Progress, float Percent, int Group, string GroupName, float Rarity);

/// <summary>The game as the site knows it, and how far the player is.</summary>
public sealed record RetroGame(uint Id, string Title, string Badge, int Total, int Unlocked, int Unsupported, int Points, int PointsUnlocked);

/// <summary>
/// rcheevos' client, run by one thread, the game's: what the site answers waits in a list until <see cref="Pump"/> gives it to the client.
/// Casual mode only (triforge_retro.c).
/// </summary>
internal sealed class RetroClient : IDisposable
{
    internal const int Triggered = 1, ChallengeShow = 5, ChallengeHide = 6, ProgressShow = 7, ProgressHide = 8, ProgressUpdate = 9,
        Completed = 15, ServerError = 16, Disconnected = 17, Reconnected = 18, SetCompleted = 19;

    internal readonly record struct Told(int Type, RetroAchievement Achievement, string Text, string Api, int Result);

    private sealed record Answer(IntPtr Callback, IntPtr Data, int Status, byte[] Body);

    private readonly Func<uint, int> _read;
    private readonly Action<Told> _told;
    private readonly HttpClient _http = RetroSite.Client(30);
    private readonly ConcurrentQueue<Answer> _answers = new();
    private readonly CancellationTokenSource _stop = new();
    private int _asking;
    private IntPtr _client;
    // (kept: the library holds them)
    private readonly RetroNative.Read _onRead;
    private readonly RetroNative.Call _onCall;
    private readonly RetroNative.Told _onTold;
    private readonly RetroNative.Log _onLog;
    private readonly List<RetroNative.Done> _waited = new();

    /// <param name="read">The byte at an address of the console's memory as the site counts them, -1: none there.</param>
    internal unsafe RetroClient(Func<uint, int> read, Action<Told> told)
    {
        (_read, _told) = (read, told);
        _onRead = Read;
        _onCall = Ask;
        _onTold = Tell;
        _onLog = m => GameLog.Log("retro: " + RetroNative.Text(m));
        _client = RetroNative.tfra_create(_onRead, _onCall, _onTold, _onLog);
        if (_client == IntPtr.Zero)
            throw new InvalidOperationException("the client could not be made");
        if (RetroSite.TestHost != null)
            RetroNative.tfra_host(_client, RetroSite.TestHost);
    }

    private unsafe uint Read(uint address, byte* buffer, uint count)
    {
        for (uint i = 0; i < count; i++)
        {
            int b = _read(address + i);
            if (b < 0)
                return i;
            buffer[i] = (byte)b;
        }
        return count;
    }

    // ---- the site ----

    /// <summary>Requests the site has not answered yet.</summary>
    internal int Asking => Volatile.Read(ref _asking) + _answers.Count;

    private void Ask(IntPtr url, IntPtr post, IntPtr type, IntPtr answer, IntPtr data)
    {
        string to = RetroNative.Text(url), what = RetroNative.Text(post), kind = RetroNative.Text(type);
        Interlocked.Increment(ref _asking);
        Task.Run(async () =>
        {
            Answer got;
            try
            {
                using var request = new HttpRequestMessage(what == null ? HttpMethod.Get : HttpMethod.Post, to);
                if (what != null)
                    request.Content = new StringContent(what, Encoding.UTF8, kind ?? "application/x-www-form-urlencoded");
                using var response = await _http.SendAsync(request, _stop.Token).ConfigureAwait(false);
                got = new Answer(answer, data, (int)response.StatusCode, await response.Content.ReadAsByteArrayAsync(_stop.Token).ConfigureAwait(false));
            }
            catch (Exception ex) { got = new Answer(answer, data, 0, Encoding.UTF8.GetBytes(ex is OperationCanceledException ? "no answer in time" : ex.Message)); }
            _answers.Enqueue(got);
            Interlocked.Decrement(ref _asking);
        });
    }

    /// <summary>What the site answered since the last time, given to the client.</summary>
    internal unsafe void Pump()
    {
        while (_client != IntPtr.Zero && _answers.TryDequeue(out var a))
            fixed (byte* body = a.Body.Length == 0 ? new byte[1] : a.Body)
                RetroNative.tfra_answer(a.Callback, a.Data, a.Status, body, a.Body.Length);
    }

    // ---- what happens ----

    private static RetroAchievement Of(in RetroNative.Achievement a) => new(a.Id, RetroNative.Text(a.Title) ?? "", RetroNative.Text(a.Description) ?? "", a.Points,
        a.Unlocked != 0, a.UnlockTime > 0 ? DateTimeOffset.FromUnixTimeSeconds(a.UnlockTime).LocalDateTime : null, RetroNative.Text(a.BadgeUrl), RetroNative.Text(a.BadgeLockedUrl),
        RetroNative.Text(a.Progress), a.Percent, a.Bucket, RetroNative.Text(a.Label), a.Rarity);

    private unsafe void Tell(RetroNative.Event* e)
    {
        try { _told(new Told((int)e->Type, e->HasAchievement != 0 ? Of(e->Achievement) : null, RetroNative.Text(e->Text), RetroNative.Text(e->Api), e->Result)); }
        catch (Exception ex) { GameLog.LogError("retro: " + ex); }   // (nothing of ours goes through the library's own code)
    }

    private RetroNative.Done Once(Action<int, string> then)
    {
        RetroNative.Done d = null;
        d = (result, error) =>
        {
            try { then(result, RetroNative.Text(error)); }
            catch (Exception ex) { GameLog.LogError("retro: " + ex); }
        };
        _waited.Add(d);
        return d;
    }

    internal void Login(string user, string token, Action<int, string> then) => RetroNative.tfra_login(_client, user, token, Once(then));
    internal void Load(string print, Action<int, string> then) => RetroNative.tfra_load(_client, print, Once(then));
    internal bool Loaded => _client != IntPtr.Zero && RetroNative.tfra_loaded(_client) != 0;
    internal void Frame() => RetroNative.tfra_frame(_client);
    internal void Idle() => RetroNative.tfra_idle(_client);
    internal void Reset() => RetroNative.tfra_reset(_client);

    /// <summary>How far each achievement is, to put back with the moment of the game it goes with; null: nothing to keep.</summary>
    internal unsafe byte[] Progress()
    {
        int size = Loaded ? RetroNative.tfra_progress_size(_client) : 0;
        if (size <= 0)
            return null;
        var kept = new byte[size];
        fixed (byte* p = kept)
            return RetroNative.tfra_progress_save(_client, p, size) == 0 ? kept : null;
    }

    /// <summary>Puts it back; null, or not one of this set: each achievement from its beginning.</summary>
    internal unsafe void PutBack(byte[] kept)
    {
        if (!Loaded)
            return;
        int result = -1;
        if (kept is { Length: > 0 })
            fixed (byte* p = kept)
                result = RetroNative.tfra_progress_load(_client, p, kept.Length);
        if (result != 0)
            RetroNative.tfra_progress_load(_client, null, 0);
    }

    internal unsafe RetroGame Game()
    {
        RetroNative.Game g;
        return _client != IntPtr.Zero && RetroNative.tfra_game(_client, &g) != 0
            ? new RetroGame(g.Id, RetroNative.Text(g.Title), RetroNative.Text(g.BadgeUrl), (int)g.Total, (int)g.Unlocked, (int)g.Unsupported, (int)g.Points, (int)g.PointsUnlocked) : null;
    }

    internal unsafe List<RetroAchievement> List()
    {
        var list = new List<RetroAchievement>();
        RetroNative.Visit visit = a => list.Add(Of(*a));
        if (Loaded)
            RetroNative.tfra_list(_client, visit);
        GC.KeepAlive(visit);
        return list;
    }

    /// <summary>What the player is doing, in the words of the set's author (what their page of the site shows).</summary>
    internal unsafe string Presence()
    {
        byte* at = stackalloc byte[256];
        int n = Loaded ? RetroNative.tfra_presence(_client, at, 256) : 0;
        return n > 0 ? Encoding.UTF8.GetString(at, Math.Min(n, 255)) : null;
    }

    public void Dispose()
    {
        if (_client == IntPtr.Zero)
            return;
        var client = _client;
        _stop.Cancel();
        // each request has its answer before the client goes: it holds what each one is for
        for (int i = 0; i < 100 && Volatile.Read(ref _asking) > 0; i++)
            Thread.Sleep(5);
        Pump();
        _client = IntPtr.Zero;
        RetroNative.tfra_destroy(client);
        _http.Dispose();
        GC.KeepAlive(_waited);
    }
}
