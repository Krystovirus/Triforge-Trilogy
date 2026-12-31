using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

public static partial class PortState
{
    /// <summary>
    /// A whole game kept aside in memory (several players, each anywhere): the console's memory, its picture, and the same statics as a state in memory.
    /// <see cref="CopyLive"/> copies the one that plays into it, the objects it already has filled again; <see cref="Exchange"/> puts it in the place of
    /// the one that plays, which is kept here instead: no copy but of the console's memory and of what the code holds for good (readonly).
    /// </summary>
    internal sealed class Aside
    {
        private readonly byte[] _ram = new byte[ZeldaRtl.Env.ram.Length];
        private Ppu _ppu;
        private Dma _dma;
        private readonly object[] _values = new object[Fields().Count];
        internal Ppu Ppu => _ppu;
        private static Part[] s_statics;

        internal void CopyLive()
        {
            var env = ZeldaRtl.Env;
            Buffer.BlockCopy(env.ram, 0, _ram, 0, _ram.Length);
            var c = new Copier();
            c.Same(env.ram); c.Same(env.sram); c.Same(Ram.g_ram); c.Same(Ram.sram);
            var fields = Fields();
            foreach (var f in fields)   // (what is always there: any other that points at it goes on doing so)
                if (f.IsInitOnly && !f.FieldType.IsValueType && f.GetValue(null) is { } always)
                    c.Same(always);
            bool mixed = _ppu?.extMixed ?? false;
            _ppu = (Ppu)c.Of(env.ppu, _ppu);
            _ppu.extMixed |= mixed;   // (what is in it is cleared as its next picture begins)
            _dma = (Dma)c.Of(env.dma, _dma);
            s_statics ??= fields.Select(f => new Part(f, f.FieldType.IsValueType && Blittable(f.FieldType).Unmanaged, f.FieldType.IsValueType, false)).ToArray();
            for (int i = 0; i < fields.Count; i++)
            {
                var (f, plain, isValue, _) = s_statics[i];
                object now = f.GetValue(null);
                _values[i] = plain ? now : f.IsInitOnly && !isValue ? c.Contents(now, _values[i]) : c.Value(now, f.FieldType, _values[i]);
            }
        }

        internal void Exchange()
        {
            var env = ZeldaRtl.Env;
            Swap(env.ram.AsSpan(0, _ram.Length), _ram);
            (env.ppu, _ppu) = (_ppu, env.ppu);
            (env.dma, _dma) = (_dma, env.dma);
            env.vram = env.ppu.vram;
            var fields = Fields();
            for (int i = 0; i < fields.Count; i++)
            {
                var f = fields[i];
                object now = f.GetValue(null);
                if (!f.IsInitOnly)
                {
                    f.SetValue(null, _values[i]);
                    _values[i] = now;
                }
                else if (!f.FieldType.IsValueType && now != null)
                    SwapContents(now, _values[i]);
            }
            OpenWorld.AfterRestore();
        }

        private static void Swap(Span<byte> a, Span<byte> b)
        {
            Span<byte> t = stackalloc byte[4096];
            for (int at = 0; at < a.Length; at += t.Length)
            {
                int n = Math.Min(t.Length, a.Length - at);
                a.Slice(at, n).CopyTo(t);
                b.Slice(at, n).CopyTo(a[at..]);
                t[..n].CopyTo(b[at..]);
            }
        }

        private static void SwapContents(object a, object b)
        {
            if (a is Array x)
            {
                var y = (Array)b;
                var raw = Blittable(x.GetType().GetElementType());
                if (raw.Unmanaged)
                    Swap(ArrayBytes(x, raw.Size), ArrayBytes(y, raw.Size));
                else
                    for (int i = 0; i < x.Length; i++)
                    {
                        object v = x.GetValue(i);
                        x.SetValue(y.GetValue(i), i);
                        y.SetValue(v, i);
                    }
                return;
            }
            foreach (var f in AllFields(a.GetType()))
            {
                object v = f.GetValue(a);
                f.SetValue(a, f.GetValue(b));
                f.SetValue(b, v);
            }
        }
    }

    private static readonly Dictionary<Type, FieldInfo[]> s_allFields = new();
    private static FieldInfo[] AllFields(Type t)
    {
        if (s_allFields.TryGetValue(t, out var fs))
            return fs;
        var list = new List<FieldInfo>();
        for (var b = t; b != null && b != typeof(object) && b != typeof(ValueType); b = b.BaseType)
            list.AddRange(b.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly));
        return s_allFields[t] = list.ToArray();
    }

    // A type's fields, with what is asked of each at every copy.
    private readonly record struct Part(FieldInfo Field, bool Plain, bool IsValue, bool Drawn);
    private static readonly Dictionary<Type, Part[]> s_parts = new();
    private static Part[] Parts(Type t)
    {
        if (!s_parts.TryGetValue(t, out var parts))
            s_parts[t] = parts = Array.ConvertAll(AllFields(t).OrderBy(f => f == kShown ? 0 : 1).ToArray(), f => new Part(f, f.FieldType.IsValueType && Blittable(f.FieldType).Unmanaged, f.FieldType.IsValueType, kDrawn.Contains(f)));
        return parts;
    }

    private static readonly FieldInfo kShown = typeof(Ppu).GetField("shownColors", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly HashSet<FieldInfo> kDrawn = new(new[] { "enhInfo", "enhObj", "extMix" }
        .Select(n => typeof(Ppu).GetField(n, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)).Where(f => f != null));

    // Objects copied with all they reach, those shared staying shared; hooks, and what holds nothing of the game (a stream, a mod's picture), are the same in the copy.
    private sealed class Copier
    {
        private readonly Dictionary<object, object> _of = new(ReferenceEqualityComparer.Instance);
        public int Count => _of.Count;
        public void Same(object o) => _of[o] = o;

        public object Value(object v, Type declared, object into) =>
            v == null || declared.IsValueType && Blittable(declared).Unmanaged ? v : v.GetType().IsValueType ? Struct(v) : Of(v, into);

        private object Struct(object boxed)
        {
            var t = boxed.GetType();
            if (Blittable(t).Unmanaged)
                return boxed;
            object to = RuntimeHelpers.GetObjectValue(boxed);
            if (ReferenceEquals(to, boxed))
                return boxed;
            foreach (var (f, plain, _, _) in Parts(t))
                if (!plain)
                    f.SetValue(to, Value(f.GetValue(boxed), f.FieldType, null));
            return to;
        }

        public object Of(object v, object into) => v == null ? null : _of.TryGetValue(v, out var known) ? known : IsKept(v.GetType()) ? v : Contents(v, into);

        private static readonly Dictionary<Type, bool> s_kept = new();
        private static bool IsKept(Type t) => s_kept.TryGetValue(t, out bool kept) ? kept : s_kept[t] = Keeps(t);
        private static bool Keeps(Type t) => t == typeof(string) || typeof(Delegate).IsAssignableFrom(t) || typeof(Type).IsAssignableFrom(t)
                                              || t == typeof(Ppu.ExtImage) || typeof(System.Collections.IEqualityComparer).IsAssignableFrom(t) || t.Name.EndsWith("Comparer`1") || t.Name.EndsWith("Comparer") || !t.IsArray && !IsOfGame(t);

        /// <summary>A copy of what is in it, in <paramref name="into"/> when that is of its kind and nothing else's copy yet.</summary>
        public object Contents(object v, object into)
        {
            if (v == null)
                return null;
            var t = v.GetType();
            bool again = into != null && !ReferenceEquals(into, v) && into.GetType() == t && _used.Add(into);
            if (v is Array a)
            {
                var to = again && ((Array)into).Length == a.Length ? (Array)into : (Array)a.Clone();
                _of.TryAdd(v, to);
                var et = t.GetElementType();
                var raw = Blittable(et);
                if (raw.Unmanaged)
                {
                    if (ReferenceEquals(to, into))
                        ArrayBytes(a, raw.Size).CopyTo(ArrayBytes(to, raw.Size));
                }
                else
                    for (int i = 0; i < a.Length; i++)
                        to.SetValue(Value(a.GetValue(i), et, ReferenceEquals(to, into) ? to.GetValue(i) : null), i);
                return to;
            }
            object o = again ? into : RuntimeHelpers.GetUninitializedObject(t);
            _of.TryAdd(v, o);
            // (the table before the brightness it is made of)
            foreach (var (f, plain, isValue, drawn) in Parts(t))
                if (plain)
                    f.SetValue(o, f.GetValue(v));
                else if (f == kShown && ((Ppu)v).ShowsAs((Ppu)o))   // (made of the brightness alone, which is the same)
                    continue;
                else if (drawn)   // (made again with each picture: only room for it)
                {
                    var from = (Array)f.GetValue(v);
                    if (from == null || (f.GetValue(o) as Array)?.Length != from.Length)
                        f.SetValue(o, from == null ? null : Array.CreateInstance(from.GetType().GetElementType(), from.Length));
                }
                else
                    f.SetValue(o, Value(f.GetValue(v), f.FieldType, again && !isValue ? f.GetValue(o) : null));
            return o;
        }
        private readonly HashSet<object> _used = new(ReferenceEqualityComparer.Instance);
    }
}
