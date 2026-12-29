// His second look: a paper puppet. Marker drawings, cut out with scissors, on a wooden stick; signs hang on threads.
// The rules of the look: a drawing never bends. The whole card tilts, slides and hops; for something new a new drawing is swapped in, at most 10 times a second. Only the mouth and the eyes change at once.
// Everything he does is worked out in Blocky.Update, so camera, voice, poses, moods and the timeline drive both looks the same way.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

// One sheet: what is drawn on it, and the scissor line round it.
public class Cutout
{
    public const string INK = "#1c1417", PAPER = "#eadfcb", HAIR = "#7d6680", JACKET = "#8b8b91", SKIN = "#d9a073", WOOD = "#c79a63", BLUE = "#5fa8d8", GOLD = "#f2b632", HAND = "#ecc7a2", GLASS = "#fffaf0";
    enum Kind { Fill, Line, Marker, Text }
    struct Mark { public Kind kind; public V[] p; public Brush c; public double w; public bool closed; public string text; }
    readonly List<Mark> marks = new();
    readonly List<V> seen = new(); // what the scissors must go round
    V[] edge; double x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
    public double Low { get; private set; } public double High { get; private set; }

    // ---------- where the next line goes ----------
    double a = 1, b, c, d = 1, e, f; readonly Stack<(double, double, double, double, double, double)> kept = new();
    public void Save() => kept.Push((a, b, c, d, e, f));
    public void Restore() => (a, b, c, d, e, f) = kept.Pop();
    public void Move(double x, double y) { e += a * x + c * y; f += b * x + d * y; }
    public void Turn(double r) { double k = Math.Cos(r), n = Math.Sin(r), p = a, q = b; a = p * k + c * n; b = q * k + d * n; c = c * k - p * n; d = d * k - q * n; }
    public void Grow(double x, double y) { a *= x; b *= x; c *= y; d *= y; }
    V T(V p) => (a * p.x + c * p.y + e, b * p.x + d * p.y + f);
    V[] T(IEnumerable<V> p) => p.Select(T).ToArray();
    double Unit => Math.Sqrt(Math.Abs(a * d - b * c));

    long seed = 1;
    public void Seed(int n) => seed = n * 7919 + 1; // the same number: the same shaky hand, so nothing flickers when it is drawn again
    double Rnd() { seed = seed * 16807 % 2147483647; return seed / 2147483647.0; }
    double J(double n) => (Rnd() - 0.5) * 2 * n;

    // ---------- the pens ----------
    public static V[] P(params double[] n) { var p = new V[n.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = (n[i * 2], n[i * 2 + 1]); return p; }
    public static V[] Oval(double x, double y, double a, double b, int n = 12) => Enumerable.Range(0, n).Select(i => new V(x + Math.Cos(i * Math.PI * 2 / n) * a, y + Math.Sin(i * Math.PI * 2 / n) * b)).ToArray();
    public static V[] Box(double x, double y, double w, double h) => P(x, y, x + w, y, x + w, y + h, x, y + h);
    public static V[] Bow(double ax, double ay, double bx, double by, double cx, double cy) => Enumerable.Range(0, 11).Select(i => { double t = i / 10.0, u = 1 - t; return new V(u * u * ax + 2 * u * t * bx + t * t * cx, u * u * ay + 2 * u * t * by + t * t * cy); }).ToArray();
    public static V[] Smooth(V[] p, bool closed = false)
    {
        int n = p.Length; if (n == 2) return Enumerable.Range(0, 9).Select(i => new V(Mix(p[0].x, p[1].x, i / 8.0), Mix(p[0].y, p[1].y, i / 8.0))).ToArray();
        V G(int i) => closed ? p[(i + n) % n] : p[Math.Clamp(i, 0, n - 1)]; var o = new List<V>();
        for (int i = 0; i < (closed ? n : n - 1); i++)
        {
            V q = G(i - 1), r = G(i), s = G(i + 1), u = G(i + 2);
            for (int k = 0; k < 8; k++) { double t = k / 8.0; double F(double A, double B, double C, double D) => 0.5 * (2 * B + (C - A) * t + (2 * A - 5 * B + 4 * C - D) * t * t + (3 * B - A - 3 * C + D) * t * t * t); o.Add((F(q.x, r.x, s.x, u.x), F(q.y, r.y, s.y, u.y))); }
        }
        o.Add(closed ? o[0] : p[n - 1]); return o.ToArray();
    }

    // One pen line, a little shaky.
    public void Ink(V[] p, double w = 6.5, Brush color = default, bool raw = false, bool closed = false, bool tight = false, double shake = -1)
    {
        if (!raw) p = Smooth(p, closed);
        if (shake < 0) shake = closed && p.Max(q => q.x) - p.Min(q => q.x) < 70 ? 0.35 : 1.1;
        double f = Rnd() * 9, g = Rnd() * 9; var o = T(p.Select((q, i) => new V(q.x + Math.Sin(i * 0.5 + f) * shake, q.y + Math.Cos(i * 0.43 + g) * shake))); seen.AddRange(o);
        if (closed && !tight && o.Length > 4) o = o[1..^1];
        marks.Add(new Mark { kind = Kind.Line, p = o, c = color.on ? color : INK, w = w * Unit, closed = closed && tight });
    }
    public void Room(V[] p) => seen.AddRange(T(p)); // nothing is drawn here, but leave paper for it
    public void Mask(V[] p, Brush color = default) => marks.Add(new Mark { kind = Kind.Fill, p = T(p), c = color.on ? color : PAPER });
    // Felt marker: slanted strokes that miss a bit and go over the line a bit.
    public void Hatch(V[] p, Brush color, double s = 11, double spill = 5, double turn = -0.95, double alpha = 0.9)
    {
        double C = Math.Cos(turn), S = Math.Sin(turn); var r = p.Select(q => new V(q.x * C + q.y * S, -q.x * S + q.y * C)).ToArray(); double lo = r.Min(q => q.y), hi = r.Max(q => q.y);
        seen.AddRange(T(p)); var rows = new[] { new List<V>(), new List<V>() }; int n = 0; var X = new List<double>();
        for (double y = lo + s * 0.4; y < hi; y += s, n++)
        {
            X.Clear(); for (int i = 0; i < r.Length; i++) { V A = r[i], B = r[(i + 1) % r.Length]; if (A.y <= y != B.y <= y) X.Add(A.x + (y - A.y) / (B.y - A.y) * (B.x - A.x)); }
            X.Sort();
            for (int i = 0; i + 1 < X.Count; i += 2)
            {
                double l = X[i] - spill * (Rnd() * 1.3 - 0.3), z = X[i + 1] + spill * (Rnd() * 1.3 - 0.3), u = y + J(1.2), v = y + J(1.2), h = s * (0.8 + Rnd() * 0.26) / 2;
                foreach (var (x, k) in new[] { (l, u - h), (z, v - h), (z, v + h), (l, u + h) }) rows[n & 1].Add(T((x * C - k * S, x * S + k * C)));
            }
        }
        foreach (var row in rows) if (row.Count > 0) marks.Add(new Mark { kind = Kind.Marker, p = row.ToArray(), c = Character.With(color.a, alpha) }); // every other stroke at once: where neighbours touch it gets darker, like real marker
    }
    public void Part(V[] p, Brush color, double ink = 6.5, bool raw = false, double s = 11, double spill = 5) { var q = raw ? p : Smooth(p, true); Mask(q); if (color.on) Hatch(q, color, s, spill); if (ink > 0) Ink(raw ? p.Append(p[0]).ToArray() : p, ink, raw: raw, closed: !raw); }
    public void Rect(double x, double y, double w, double h, Brush color, double ink = 6, double s = 11, double spill = 5)
    {
        var b = Box(x, y, w, h); Mask(b); if (color.on) Hatch(b, color, s, spill);
        if (ink > 0) for (int i = 0; i < 4; i++) { V p = b[i], q = b[(i + 1) % 4]; Ink(P(p.x + J(1.5), p.y + J(1.5), q.x + J(1.5), q.y + J(1.5)), ink); }
    }
    public void Dot(double x, double y, double r, Brush color = default) { var p = Oval(x, y, r * (1 + J(0.08)), r * (1 + J(0.08)), 16); seen.AddRange(T(p)); Mask(p, color.on ? color : INK); }
    public void Text(Pen pen, string t, double x, double y, double size, Brush color = default, bool middle = true)
    {
        double w = pen.Wide(t, size), l = middle ? x - w / 2 : x; V o = T((l, y + size * 0.3)); seen.AddRange(T(Box(l, y - size * 0.45, w, size * 0.9)));
        marks.Add(new Mark { kind = Kind.Text, p = new[] { o }, c = color.on ? color : INK, w = size * Unit, text = t });
    }

    // ---------- scissors ----------
    // keep: the last cut of the same puppet. It grows at once, but shrinks only when there is much too much paper.
    public Cutout Snip(double margin = 24, int cuts = 13, bool square = false, double[] keep = null)
    {
        if (seen.Count == 0) seen.Add((0, 0));
        foreach (var p in seen) { x0 = Math.Min(x0, p.x); x1 = Math.Max(x1, p.x); y0 = Math.Min(y0, p.y); y1 = Math.Max(y1, p.y); }
        double cx = keep != null ? 0 : (x0 + x1) / 2, cy = keep != null ? 40 : (y0 + y1) / 2, step = Math.PI * 2 / cuts, off = Rnd() * 0.4;
        if (square) edge = P(x0 - margin + J(3), y0 - margin + J(3), x1 + margin + J(3), y0 - margin + J(3), x1 + margin + J(3), y1 + margin + J(3), x0 - margin + J(3), y1 + margin + J(3));
        else edge = Enumerable.Range(0, cuts).Select(i =>
        {
            double t = i * step + off, R = 20;
            foreach (var p in seen) { double dx = p.x - cx, dy = p.y - cy; if (Math.Abs(Math.IEEERemainder(Math.Atan2(dy, dx) - t, Math.PI * 2)) < step) R = Math.Max(R, Math.Sqrt(dx * dx + dy * dy)); }
            if (keep != null) { if (R > keep[i] || R < keep[i] - 45) keep[i] = R; R = keep[i]; }
            return new V(cx + Math.Cos(t) * (R + margin + J(5)), cy + Math.Sin(t) * (R + margin + J(5)));
        }).ToArray();
        Low = edge.Max(p => p.y); High = edge.Min(p => p.y); return this;
    }

    // ---------- on the picture ----------
    static void Path(Pen pen, IEnumerable<V> p) { pen.New(); foreach (var q in p) pen.L(q); pen.Z(); }
    public void Draw(Pen pen, double x, double y, double k = 1, double r = 0, double stick = 0, double thread = 0)
    {
        if (k < 0.02) return;
        pen.Save(); pen.Translate(x, y); pen.Rotate(r); pen.Scale(k, k);
        double cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, half = Math.Max(30, Math.Max(x1 - x0, y1 - y0) / 2);
        if (stick > 0)
        {
            for (int i = 0; i < 3; i++) { pen.Rect(-stick / 2 + 4 - i * 3, Low - 60, stick + 6 + i * 6, 1500); pen.Fill(new Color(0, 0, 0, 0.13f)); }
            pen.Rect(-stick / 2, Low - 60, stick, 1500); pen.Fill(pen.Linear((-stick / 2, 0), (stick / 2, 0), "#b98f5e", "#e0bd8b", "#a87c4c", 0.3));
            for (int i = 0; i < 5; i++) { double u = -stick / 2 + 5 + i * 37 % 34 * stick / 40; pen.M((u, Low - 60)).L((u + i % 3 - 1, Low + 1440)); pen.Stroke(new Color(0.42f, 0.28f, 0.15f, 0.25f), 1.3); }
        }
        if (thread > 0) { pen.M((cx, High + 14)); for (int i = 1; i <= thread / 14; i++) pen.L((cx + (i % 2 == 1 ? 4 : -4), High - i * 14)); pen.Stroke("#d9cdb8", 2.4); }
        for (int i = 0; i < 5; i++) { double g = 1 + (14 - i * 6) / half; Path(pen, edge.Select(p => new V(cx + (p.x - cx) * g + 8, cy + (p.y - cy) * g + 12))); pen.Fill(new Color(0, 0, 0, 0.12f)); } // a soft shadow
        Path(pen, edge); pen.Fill(PAPER); Color light = new(1, 0.98f, 0.92f);
        Path(pen, edge); pen.Fill(pen.Linear((x0, y0), (x1, y1), Character.With(light, 0.55), Character.With(light, 0), new Color(0.27f, 0.16f, 0.16f, 0.22f), 0.6));
        Path(pen, edge); pen.Stroke(new Color(1, 0.99f, 0.94f, 0.75f), 2.2);
        foreach (var m in marks)
        {
            if (m.kind == Kind.Text) { pen.Text(m.text, m.p[0].x, m.p[0].y, m.w, m.c.a); continue; }
            pen.New();
            if (m.kind == Kind.Marker) { for (int i = 0; i < m.p.Length; i += 4) pen.Move(m.p[i]).L(m.p[i + 1]).L(m.p[i + 2]).L(m.p[i + 3]).Z(); pen.Multiply = true; pen.Fill(m.c); pen.Multiply = false; continue; }
            foreach (var q in m.p) pen.L(q);
            if (m.kind == Kind.Fill) { pen.Z(); pen.Fill(m.c); } else { if (m.closed) pen.Z(); pen.Wobble = 0.16; pen.Stroke(m.c, m.w); pen.Wobble = 0; }
        }
        pen.Restore();
    }
}

public partial class Blocky
{
    public bool Paper; // this look instead of the blocky one
    const double K = 1 / 0.84; // the puppet is drawn smaller; with this his hands are where blocky's are
    static V[] P(params double[] n) => Cutout.P(n);
    readonly Dictionary<string, Cutout> sheets = new();
    readonly double[] cut = new double[13]; Cutout him; (Snap, string) himKey; double drawnAt = -1; Snap still;
    struct Snap { public double yaw, pitch, tilt, lean, bow; public (string kind, double x, double y, double a, double flip, double size, bool front, bool arm) l, r; public bool hood, horns, halo, headset, band, read, watch, desk, burns; public string mask; }
    Brush red;

    Cutout Piece(string key, int seed, Action<Cutout> draw, double margin = 14, int cuts = 9, bool square = false)
    {
        key += red.a.GetHashCode(); if (sheets.TryGetValue(key, out var c)) return c;
        if (sheets.Count > 150) sheets.Clear();
        c = new Cutout(); c.Seed(seed); draw(c); return sheets[key] = c.Snip(margin, cuts, square);
    }

    // ---------- him ----------
    void DrawPaper(double t)
    {
        red = accent; pen.Hand = true; pen.Ready(LETTERS + "!?.123 HAShZz</>goaway");
        double card = roll * 0.4 + lean * 0.1;
        pen.Save(); pen.Translate(-DoorSide * 22 * Out, -hop); // a card cannot lean round the door, so it comes out further
        if (Math.Abs(spin) > 1e-3) { pen.Translate(0, 68); pen.Rotate(spin); pen.Translate(0, -68); }
        if (Math.Abs(stretch - 1) > 1e-3) { pen.Translate(0, 372); pen.Scale(1 / Math.Sqrt(stretch), stretch); pen.Translate(0, -372); }
        V Tip(V p, double by) { double c = Math.Cos(by), s = Math.Sin(by), y = p.y - 260; return (p.x * c - y * s, p.x * s + y * c + 260); } // the card is held at its foot
        if (him == null || step > 0 && clock - drawnAt >= 0.1 || drawnAt > clock)
        {
            drawnAt = clock; double Q(double v, double by) => Math.Round(v / by) * by;
            (string, double, double, double, double, double, bool, bool) Hand_(Hold h, int d)
            {
                bool flat = hold > 0.5 || desk > 0.5 && h.y > 172 && h.kind == "fist"; V p = Tip((h.x + lean * 30, h.y), -card); // lies on the table or holds the picture: a piece of its own, see Paw
                bool rest = h.kind == "fist" && Math.Abs(h.x - d * 118) < 16 && h.y > 214;
                return (h.kind, Q(p.x * 0.84, 4), Q(p.y * 0.84, 4), Q(h.a, 0.08), h.flip, Q(h.size, 0.1), h.front && Math.Abs(p.x) < 118, !flat && !rest && (OnStage || d != DoorSide)); // the hand at the door is drawn with the door
            }
            still = new Snap { yaw = Q(yaw, 0.08), pitch = Q(pitch, 0.08), tilt = Q(roll * 0.6, 0.04), lean = Q(lean, 0.1), bow = Q(bow, 0.2), l = Hand_(left, -1), r = Hand_(right, 1), hood = hoodK > 0.5, horns = hornK > 0.5, halo = haloK > 0.5, headset = headK > 0.5, band = bandK > 0.5, read = readK > 0.5, watch = watchK > 0.5, desk = desk > 0.5, burns = Skulled, mask = maskK > 0.5 ? mask : null };
        }
        string lens(int d) { string e = eye == "wink" ? d > 0 ? "happy" : "dot" : eye == "squint" && d < 0 ? "happy" : eye == "odd" ? d > 0 ? "wide" : "flat" : eye == "dart" ? "wide" : eye == "love" ? "heart" : Skulled ? "void" : XRay ? "tiny" : eye; return (d < 0 ? blinkR : blinkL) > 0.7 && e is not ("happy" or "closed" or "arch" or "cool") ? "closed" : e; }
        string m = Lips(), el = lens(-1), er = lens(1); double R(double v, double by) => Math.Round(v / by) * by;
        double ex = eye == "dart" ? Math.Sin(clock * 5.2) > 0 ? 0.8 : -0.8 : R(gx, 0.25), ey = R(gy, 0.25), br = R(brow, 0.25), co = R(Math.Max(0, cock), 0.25), lift = R(up, 0.35); bool red_ = blush > 0.4, wan = pale > 0.4, tear = eye == "sad";
        var key = (still, $"{m} {el} {er} {ex} {ey} {br} {co} {lift} {red_} {wan} {tear} {R(eyeZ, 0.1)} {R(headZ, 0.05)} {red.a}");
        if (him == null || !key.Equals(himKey))
        {
            himKey = key; him = new Cutout(); Him(him, still, m, el, er, ex, ey, br, co, lift, red_, wan, tear, R(eyeZ, 0.1), R(headZ, 0.05)); him.Seed(5); him.Snip(24, 13, false, cut);
        }

        V Face(double x, double y, double z = 0) { x = (x + yaw * 24) * headZ; y = (y + pitch * 24 - 116) * headZ; double c = Math.Cos(roll * 0.6), s = Math.Sin(roll * 0.6); return Tip(((x * c - y * s + lean * 34) * K, (x * s + y * c + 116 + bow * 34) * K), card); }
        Eyes = Placed(Face(0, 0)); Eyes.y -= hop; Tilt = roll + spin;
        if (Swapped && !bare) { DrawLog(); DrawJutsu(t, Face); pen.Restore(); return; }
        FlamesBehind();
        pen.Save(); pen.Translate(0, 260); pen.Rotate(card); pen.Translate(0, -260); him.Draw(pen, 0, 0, K, 0, 44);
        if (still.band) { var s = still; pen.Translate(s.lean * 34 * K, (116 + s.bow * 34) * K); pen.Rotate(s.tilt); pen.Scale(K * headZ, K * headZ); pen.Translate(0, -64 - 116); pen.Scale(13, 13); Emblem(pen, Clan, Cutout.INK); }
        pen.Restore();
        if (!bare) Round(t);
        Sparks(); if (!bare) DrawJutsu(t, Face);
        if (!bare && thinkK < 0.3 && mark != null && markAge > 0) Placard(t);
        pen.Restore();
    }

    // Which mouth to draw: a word, or "open wide high round tongue".
    string Lips()
    {
        if (XRay) return "chatter"; if (mouth != null) return mouth;
        if (open > 0.08)
        {
            int H(double v, double by) => (int)(Math.Round(v / by) * by);
            if (round > 0.35) return $"o {H(6 + open * 13, 3)}";
            if (teeth > 0.55 && open < 0.35) return "bite";
            return $"open {H(15 + wide * 7 + Math.Max(0, smile) * 7, 3)} {H(7 + open * 22, 4)} {(tongue > 0.4 ? 1 : 0)}";
        }
        if (eye == "angry" && smile < -0.3) return "teeth";
        return smile > 0.75 || eye == "happy" && smile > 0.3 ? "open 25 16 0" : Math.Abs(smile) < 0.16 ? "line" : $"curve {Math.Round(Clamp(smile, -1.4, 1.4) * 4) / 4}";
    }

    void Him(Cutout c, Snap s, string m, string el, string er, double gx, double gy, double brow, double cock, double up, bool blush, bool pale, bool tear, double eyeZ, double headZ)
    {
        void Side(int d) { c.Ink(P(d * 46, 131, d * 64, 164, d * 72, 213), 7.5); c.Hatch(P(d * 44, 132, d * 64, 164, d * 72, 212, d * 50, 212, d * 44, 158), Cutout.JACKET, 17, 4); }
        void Arm((string kind, double x, double y, double a, double flip, double size, bool front, bool arm) h, int d)
        {
            c.Seed(d < 0 ? 21 : 22); bool close = Far((h.x, h.y), (d * 42, 140)) < 78; if (close) Side(d);
            V o = close ? (d * 66, 212) : (d * 42, 140); double dx = h.x - o.x, dy = h.y - o.y, l = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), nx = -dy / l, ny = dx / l, b = (close ? 9 : Math.Max(10, 52 - l * 0.25)) * (ny > 0 ? 1 : -1);
            var q = Cutout.Bow(o.x, o.y, o.x + dx * 0.5 + nx * b * 1.4, o.y + dy * 0.5 + ny * b * 1.4, h.x, h.y); V[] Edge(int w) => q.Select((p, i) => { V u = q[Math.Min(i + 1, 10)], v = q[Math.Max(i - 1, 0)]; double x = u.x - v.x, y = u.y - v.y, n = Math.Max(1e-6, Math.Sqrt(x * x + y * y)); return new V(p.x - y / n * w, p.y + x / n * w); }).ToArray();
            V[] e = Edge(13), f = Edge(-13), all = e.Concat(f.Reverse()).ToArray(); c.Mask(all); c.Hatch(all, Cutout.JACKET, 13, 4); c.Ink(e[1..], 7, raw: true); c.Ink(f[1..], 7, raw: true);
            PaperHand(c, h.kind, h.x, h.y, h.a, d * h.flip, h.size, d);
        }
        bool hearts = s.l.kind == "half" && s.r.kind == "half" && s.l.arm; bool L = s.l.arm && !hearts, R = s.r.arm && !hearts;
        c.Seed(1); if (!L && !(s.desk && !hearts)) Side(-1); if (!R && !(s.desk && !hearts)) Side(1);
        var B = P(-18, 116, -46, 128, -52, 214, 52, 214, 46, 128, 18, 116); c.Mask(B); c.Hatch(B, Cutout.JACKET, 17, 7);
        foreach (int d in new[] { -1, 1 }) { c.Ink(P(d * 17, 122, d * 44, 130), 7.5); c.Ink(P(d * 42, 156, d * 48, 214), 7.5); }
        c.Ink(P(-10, 124, -11, 164), 7.5, red); c.Ink(P(10, 124, 11, 158), 7.5, red);
        if (L && !s.l.front) Arm(s.l, -1); if (R && !s.r.front) Arm(s.r, 1);
        if (hearts) foreach (var (w, col) in new[] { (27.0, (Brush)Cutout.INK), (15, Cutout.HAND) }) foreach (int d in new[] { -1, 1 }) c.Ink(P(0, 186, d * 34, 154, d * 42, 128, d * 22, 116, 0, 132), w, col, shake: 0);

        // ----- head
        c.Save(); c.Move(s.lean * 34, 116 + s.bow * 34); c.Turn(s.tilt); c.Grow(headZ, headZ); c.Move(0, -116); c.Seed(3);
        if (s.halo) { foreach (var (a, b) in new[] { (0.25, 2.5), (2.8, 4.3), (4.65, 6.15) }) { var p = Enumerable.Range(0, (int)((b - a) / 0.12) + 1).Select(i => new V(Math.Cos(a + i * 0.12) * 92, -196 + Math.Sin(a + i * 0.12) * 22)).ToArray(); c.Ink(p, 17, raw: true); c.Ink(p, 8, "#fffbe8", true); } foreach (var (x, z) in new[] { (-118.0, -6.0), (118, -4), (-60, -40), (62, -40), (0, -46) }) c.Ink(P(x * 0.95, -196 + z, x * 1.12, -196 + z * 1.35), 4.5, red); }
        if (s.hood)
        {
            V[] o = Cutout.Smooth(P(-88, 108, -124, 40, -124, -50, -80, -126, 0, -152, 80, -126, 124, -50, 124, 40, 88, 108)), i = Cutout.Smooth(P(78, 96, 98, 36, 94, -40, 56, -94, 0, -110, -56, -94, -94, -40, -98, 36, -78, 96));
            c.Mask(o); c.Hatch(o.Concat(i).ToArray(), "#4c444f", 16, 5); c.Ink(o, 7.5, raw: true); c.Ink(i, 11, red, true);
        }
        else
        {
            var locks = HAIRS.Select(l => Cutout.Bow(l[0], l[1], l[2], l[3], l[4], l[5])).ToArray(); var all = locks.SelectMany(l => l).ToArray(); c.Mask(all); c.Hatch(all, Cutout.HAIR, 17, 7);
            foreach (int d in new[] { -1, 1 }) { var q = P(d * 72, 71, d * 104, 70, d * 127, 46, d * 122, 14, d * 112, 44, d * 104, 26, d * 96, 54, d * 86, 40); c.Mask(q); c.Hatch(q, red, 9, 2); }
            foreach (var g in new[] { (0, 1), (1, 1), (2, 1), (3, 2), (5, 2), (7, 1), (8, 1), (9, 1) }) c.Ink(locks.Skip(g.Item1).Take(g.Item2).SelectMany(l => l).ToArray()[1..^1], 7.5, raw: true);
        }
        c.Seed(4); var fringe = s.hood ? new[] { Cutout.Bow(-88, -4, -60, -66, 0, -44), Cutout.Bow(0, -44, 60, -66, 88, -4) } : new[] { Cutout.Bow(-87, -2, -76, -64, -22, -42), Cutout.Bow(-22, -42, 28, -20, 50, -58), Cutout.Bow(50, -58, 78, -46, 87, -2) };
        var front = fringe.SelectMany(p => p).ToArray(); var F = front.Concat(Cutout.Smooth(P(84, 14, 80, 66, 44, 110, 0, 121, -44, 110, -80, 66, -84, 14))).ToArray();
        if (s.hood) { var h = front.Concat(Cutout.Smooth(P(92, -36, 56, -90, 0, -106, -56, -90, -92, -36))).ToArray(); c.Mask(h); c.Hatch(h, Cutout.HAIR, 17, 2); }
        c.Mask(F); c.Hatch(F, pale ? "#b9bfe6" : Cutout.SKIN, 21, 0, alpha: 0.55); foreach (var p in fringe) c.Ink(p, 7, raw: true);

        // ----- face: slides a bit when he turns his head
        c.Save(); c.Move(s.yaw * 24, s.pitch * 24); c.Seed(6);
        var jaw = Cutout.Smooth(P(-84, 14, -80, 66, -44, 110, 0, 121, 44, 110, 80, 66, 84, 14)); var beard = jaw.Concat(Cutout.Smooth(P(84, 20, 62, 46, 34, 38, 0, 42, -34, 38, -62, 46, -84, 20))).ToArray();
        c.Mask(beard); c.Hatch(beard, Cutout.HAIR, 19, 4); c.Ink(jaw, 7.5, raw: true);
        if (s.mask != "ninja mask") { c.Seed(7); PaperMouth(c, m); }
        if (s.mask != null) { c.Seed(12); PaperMask(c, s.mask); }
        c.Seed(8); if (Math.Abs(brow) > 0.2 || cock > 0.2 || up > 0.2) foreach (int d in new[] { -1, 1 }) { double h = -37 - (d > 0 ? cock * 9 : 0) - up * 10 - (eyeZ - 1) * 24, k = Clamp(brow, -2.2, 2.2); c.Ink(P(d * 17, h + k * 7, d * 36, h - 3, d * 55, h - k * 6), 8); }
        foreach (int d in new[] { -1, 1 }) { c.Seed(d < 0 ? 9 : 10); PaperEye(c, d, d < 0 ? el : er, gx, gy, eyeZ); }
        c.Seed(11); c.Ink(P(-10, -4, 0, -8, 10, -4), 6.5);
        if (blush) foreach (int d in new[] { -1, 1 }) foreach (int i in new[] { 0, 1 }) c.Ink(P(d * 58 + i * 11 - 4, 38, d * 58 + i * 11 - 11, 50), 6, "#f0525e");
        if (tear) Tear(c, -52, 44, 10);
        c.Restore();
        if (s.band)
        {
            c.Seed(13); var q = P(-94, -52, -50, -84, 0, -90, 50, -84, 94, -52, 90, -26, 46, -48, 0, -54, -46, -48, -90, -26); c.Mask(q); c.Hatch(q, "#4a62a8", 9, 2); c.Ink(q, 6, closed: true, tight: true);
            c.Mask(Cutout.Box(-42, -84, 84, 38), "#d5dbe6"); c.Ink(P(-42, -84, 42, -84, 42, -46, -42, -46, -42, -84), 5.5, raw: true);
        }
        if (s.horns) { c.Seed(14); foreach (int d in new[] { -1, 1 }) { var p = P(d * 44, -104, d * 58, -142, d * 92, -168, d * 110, -206, d * 118, -160, d * 100, -122, d * 78, -94); c.Part(p, "#544a58", 0, s: 9, spill: 3); var q = P(d * 90, -165, d * 110, -206, d * 119, -160, d * 108, -146); c.Mask(q); c.Hatch(q, red, 7, 2); c.Ink(p, 6.5, closed: true); } }
        if (s.headset) { c.Seed(15); var q = Cutout.Smooth(P(-112, 2, -118, -70, -70, -136, 0, -156, 70, -136, 118, -70, 112, 2)); c.Ink(q, 21, raw: true); c.Ink(q, 9, "#a9a3b5", true); foreach (int d in new[] { -1, 1 }) c.Part(P(d * 92, -32, d * 122, -34, d * 132, 4, d * 122, 40, d * 92, 38), red, s: 9, spill: 3); c.Ink(P(-116, 40, -104, 82, -46, 84), 6); c.Dot(-42, 84, 9); }
        c.Restore();

        // ----- in front of him
        c.Seed(16);
        if (s.read) { foreach (int d in new[] { -1, 1 }) c.Part(P(0, 140, d * 58, 130, d * 58, 196, 0, 206), "#58b0a6", raw: true); PaperStar(c, 30, 166, 13); }
        if (s.watch)
        {
            foreach (var (x, y) in new[] { (-20.0, 134.0), (-2, 126), (17, 134), (8, 140), (-10, 142) }) c.Part(Cutout.Oval(x, y, 13, 12, 8), default, 4.5);
            var p = P(-32, 144, 32, 144, 24, 206, -24, 206); c.Mask(p); foreach (int i in new[] { 0, 2 }) c.Hatch(P(-32 + i * 17, 146, -16 + i * 17, 146, -11 + i * 13, 205, -24 + i * 13, 205), red, 8, 1, 1.5); c.Ink(p, 6, closed: true, tight: true);
        }
        if (L && s.l.front) Arm(s.l, -1); if (R && s.r.front) Arm(s.r, 1);
    }
    static readonly double[][] HAIRS = { new double[] { -70, 70, -142, 74, -114, 6 }, new double[] { -114, 6, -156, -74, -76, -96 }, new double[] { -76, -96, -74, -140, -26, -128 }, new double[] { -26, -128, -32, -150, -18, -170 }, new double[] { -18, -170, -8, -146, 6, -134 }, new double[] { 6, -134, 20, -144, 38, -160 }, new double[] { 38, -160, 38, -142, 46, -126 }, new double[] { 46, -126, 100, -132, 90, -84 }, new double[] { 90, -84, 152, -62, 114, 10 }, new double[] { 114, 10, 140, 76, 70, 70 } };

    void PaperEye(Cutout c, int d, string e, double gx, double gy, double z)
    {
        c.Save(); c.Move(d * 36 * (1 + (z - 1) * 0.6), 0); c.Grow(z, z);
        void Pupil(double x, double y, double r) { c.Dot(x, y, r); c.Dot(x + 2.5, y - 3, r * 0.28, Cutout.PAPER); }
        var rim = P(-24, -20, -14, -25, 15, -25, 25, -17, 25, 15, 16, 24, -15, 24, -25, 16); c.Mask(Cutout.Smooth(rim, true), e == "cool" ? "#3a323e" : Cutout.GLASS);
        if (e == "cool") { c.Hatch(Cutout.Box(-24, -24, 48, 48), "#2b2430", 8, 0); c.Ink(P(-12, 8, 4, -14), 4.5, Cutout.GLASS); }
        else if (e == "happy") c.Ink(P(d * 9, -10, -d * 9, 0, d * 9, 10), 6, raw: true, shake: 0.4);
        else if (e == "closed") c.Ink(Cutout.Bow(-14, 1, 0, 14, 14, 1), 6, raw: true);
        else if (e == "arch") c.Ink(Cutout.Bow(-14, 7, 0, -14, 14, 7), 6, raw: true);
        else if (e == "wide") { c.Ink(Cutout.Oval(0, 0, 15, 16), 4.5, closed: true, shake: 0.25); c.Dot(gx * 4, gy * 4, 4.5); }
        else if (e == "tiny") c.Dot(0, 0, 3.6);
        else if (e is "flat" or "sleepy") { bool low = e == "sleepy"; Pupil(gx * 9, (low ? 7 : 4) + gy * 5, 7); c.Mask(Cutout.Box(-20, -22, 40, low ? 26 : 20), Cutout.GLASS); c.Ink(P(-17, low ? 5 : -2, 17, low ? 3 : -2), 5.5); }
        else if (e == "heart") PaperHeart(c, 0, 1, 15);
        else if (e == "void") { c.Dot(0, 0, 14); c.Dot(0, 0, 6, red); }
        else if (e == "squint") { c.Ink(P(-14, -6, 14, -3), 5); Pupil(gx * 8, 4, 6); }
        else Pupil(gx * 10, gy * 9, e == "shy" ? 7 : 8);
        c.Ink(rim, 6.5, closed: true, tight: true);
        if (e == "cry") { var p = P(-9, 22, 9, 22, 8, 78, -8, 78); c.Mask(p, Cutout.GLASS); c.Hatch(p, Cutout.BLUE, 7, 2); c.Ink(P(-9, 24, -8, 78), 4); c.Ink(P(9, 24, 8, 78), 4); }
        c.Restore();
    }

    static void PaperMouth(Cutout c, string m)
    {
        var w = m.Split(' '); const double y = 58; double N(int i) => double.Parse(w[i]);
        double tall = w[0] == "open" ? Math.Max(18, N(2) + 8) : w[0] == "o" ? N(1) + 9 : w[0] is "line" or "smirk" ? 15 : 21; c.Mask(Cutout.Smooth(Cutout.Oval(0, y, w[0] == "open" ? Math.Max(30, N(1) + 9) : w[0] == "o" ? 28 : 36, tall), true)); // bare paper round the mouth: easy to read in the beard
        if (w[0] == "line") c.Ink(P(-17, y, 17, y - 1), 7);
        else if (w[0] == "smirk") c.Ink(Cutout.Bow(-18, y + 3, 10, y + 9, 24, y - 9), 7, raw: true);
        else if (w[0] == "curve") { double s = N(1); c.Ink(Cutout.Bow(-23, y - 7 * s, 0, y + 17 * s, 23, y - 7 * s), 7, raw: true); }
        else if (w[0] == "wavy") c.Ink(P(-25, y + 2, -15, y - 6, -5, y + 5, 5, y - 6, 15, y + 5, 25, y - 3), 6);
        else if (w[0] == "o") c.Dot(0, y, N(1));
        else if (w[0] is "teeth" or "chatter" or "bite")
        {
            var p = Cutout.Box(-25, y - 12, 50, 24); c.Mask(p, Cutout.GLASS); c.Ink(p, 6, closed: true, tight: true, raw: true);
            if (m == "chatter") c.Ink(P(-24, y, -14, y - 5, -5, y + 5, 5, y - 5, 14, y + 5, 24, y), 4, raw: true); else c.Ink(P(-24, y, 24, y), 4);
            foreach (int x in new[] { -12, 0, 12 }) c.Ink(P(x, y - 10, x, y + 10), 3.5);
        }
        else
        {
            double a = N(1), h = N(2); var p = Cutout.Smooth(P(-a, y - h * 0.55, 0, y - h * 0.42, a, y - h * 0.6, a * 0.7, y + h * 0.5, 0, y + h, -a * 0.7, y + h * 0.5), true); c.Mask(p, Cutout.INK);
            if (h > 11 || w[3] == "1") c.Mask(Cutout.Smooth(Cutout.Oval(2, y + h * (w[3] == "1" ? 0.2 : 0.62), a * 0.42, h * 0.26), true), "#e0303a");
            c.Mask(P(-a * 0.72, y - h * 0.48, a * 0.72, y - h * 0.5, a * 0.6, y - h * 0.16, -a * 0.6, y - h * 0.16), Cutout.GLASS); c.Ink(p, 6, raw: true);
        }
    }

    static void PaperMask(Cutout c, string mask)
    {
        if (mask == "ninja mask") { var p = Cutout.Smooth(P(-84, 24, -40, 32, 0, 24, 40, 32, 84, 24, 80, 68, 44, 111, 0, 122, -44, 111, -80, 68), true); c.Mask(p); c.Hatch(p, "#4a62a8", 13, 1); c.Ink(p, 7, raw: true); c.Ink(P(-60, 56, 0, 64, 60, 56), 4.5); c.Ink(P(-50, 82, 0, 90, 50, 82), 4.5); return; }
        bool fox = mask != "oni mask"; Brush paint = "#e0303a", white = mask == "black cat mask" ? "#3a323e" : "#fffaf0"; // a half mask from the glasses up, so you still see him talk
        foreach (int d in new[] { -1, 1 })
            if (mask == "anbu mask") break;
            else if (fox) { var p = P(d * 34, -58, d * 66, -150, d * 96, -44); c.Mask(p, white); c.Ink(p, 7, closed: true, tight: true, raw: true); var q = P(d * 52, -66, d * 67, -118, d * 82, -60); c.Mask(q, white); c.Hatch(q, paint, 7, 1); }
            else { var p = P(d * 30, -56, d * 48, -84, d * 58, -132, d * 72, -84, d * 72, -52); c.Mask(p, "#f2dfb4"); c.Ink(p, 6.5, closed: true, tight: true, raw: true); }
        var f = Cutout.Smooth(P(-88, -16, -66, -56, 0, -64, 66, -56, 88, -16, 78, 26, 34, 32, 0, 44, -34, 32, -78, 26), true); c.Mask(f, white); if (!fox) c.Hatch(f, paint, 12, 1); c.Ink(f, 7, raw: true);
        foreach (int d in new[] { -1, 1 }) for (int i = 0; i < 2; i++) c.Ink(P(d * 66, 14 + i * 9 - 8, d * 84, 10 + i * 9 - 8), 4.5, fox ? paint : Cutout.INK);
        if (fox) c.Dot(0, 34, 6); else foreach (int d in new[] { -1, 1 }) { var p = P(d * 22, 28, d * 36, 28, d * 30, 48); c.Mask(p, "#fffaf0"); c.Ink(p, 4.5, closed: true, tight: true, raw: true); }
        c.Ink(P(-6, -52, 0, -34, 6, -52), 6, paint);
    }

    static readonly Dictionary<string, double[][]> FINGERS = new()
    {
        ["open"] = new[] { new double[] { -9, -8, -19, -32 }, new double[] { 1, -10, 2, -40 }, new double[] { 10, -8, 20, -30 }, new double[] { 12, 2, 30, -6 } }, ["point"] = new[] { new double[] { -2, -10, -2, -44 } },
        ["peace"] = new[] { new double[] { -6, -12, -14, -42 }, new double[] { 5, -12, 12, -42 } }, ["two"] = new[] { new double[] { -5, -12, -5, -44 }, new double[] { 5, -12, 5, -44 } }, ["three"] = new[] { new double[] { -9, -10, -19, -38 }, new double[] { 0, -13, 0, -44 }, new double[] { 9, -10, 18, -38 } },
        ["thumb"] = new[] { new double[] { -4, -10, -6, -36 } },
    };
    void PaperHand(Cutout c, string kind, double x, double y, double turn, double flip, double size, int d)
    {
        double z = size * 1.08, rim = 12 / z; c.Save(); c.Move(x, y); c.Turn(turn); c.Grow(z * (flip < 0 ? -1 : 1), z);
        if (kind == "kunai") { var p = P(0, -80, 12, -38, 0, -20, -12, -38); c.Mask(p, "#c3cad9"); c.Ink(p, 5, closed: true, tight: true, raw: true); c.Ink(P(0, -20, 0, 34), 8, "#5b2f3a"); }
        if (kind == "pencil") { c.Ink(P(-16, 24, 34, -44), 14); c.Ink(P(-15, 23, 28, -36), 6, Cutout.GOLD); }
        if (kind == "corn") foreach (int i in new[] { -8, 8 }) c.Part(Cutout.Oval(i, -30, 11, 10, 8), default, 4.5);
        if (kind == "stars") { var p = Enumerable.Range(0, 8).Select(i => new V(Math.Sin(i * Math.PI / 4) * (i % 2 == 0 ? 34 : 11), -44 - Math.Cos(i * Math.PI / 4) * (i % 2 == 0 ? 34 : 11))).ToArray(); c.Mask(p, "#8c94aa"); c.Ink(p, 5, closed: true, tight: true, raw: true); }
        var f = FINGERS.TryGetValue(kind, out var found) ? found : new double[0][];
        foreach (var (w, col, r) in new[] { (8 + rim, (Brush)Cutout.INK, 15.5 + rim / 2), (8, Cutout.HAND, 15.5) }) { foreach (var q in f) c.Ink(P(q[0], q[1], q[2], q[3]), w, col, true, shake: 0); c.Mask(Cutout.Oval(0, 0, r, r * 0.95, 24), col); }
        c.Room(Cutout.Oval(0, 0, 22, 22)); c.Restore();
        if (kind == "mug") PaperCup(c, x + d * 26, y - 8);
        if (kind == "phone") c.Rect(x - 22, y - 66, 38, 64, "#5a5a68", s: 12, spill: 1);
    }
    void PaperCup(Cutout c, double x, double y)
    {
        c.Ink(P(x - 20, y - 14, x - 36, y - 8, x - 32, y + 10, x - 18, y + 10), 5.5); c.Part(P(x - 20, y - 24, x + 20, y - 24, x + 18, y + 24, x - 18, y + 24), default); c.Hatch(Cutout.Box(x - 19, y - 8, 38, 18), red, 8, 2);
        foreach (int i in new[] { -8, 6 }) c.Ink(P(x + i, y - 36, x + i + 6, y - 46, x + i, y - 56, x + i + 5, y - 66), 4);
    }
    static void Tear(Cutout c, double x, double y, double r) { var p = Cutout.Smooth(P(x, y - r * 1.6, x + r, y + r * 0.2, x, y + r, x - r, y + r * 0.2), true); c.Mask(p); c.Hatch(p, Cutout.BLUE, 5, 1); c.Ink(p, 4, raw: true); }
    void PaperHeart(Cutout c, double x, double y, double r) { var p = Cutout.Smooth(P(x, y + r, x - r, y - r * 0.1, x - r * 0.55, y - r * 0.85, x, y - r * 0.35, x + r * 0.55, y - r * 0.85, x + r, y - r * 0.1), true); c.Mask(p); c.Hatch(p, red, 6, 2); c.Ink(p, 4.5, raw: true); }
    static void PaperStar(Cutout c, double x, double y, double r) { var p = Star(x, y, r); c.Mask(p); c.Hatch(p, Cutout.GOLD, 6, 1); c.Ink(p, 4, closed: true, tight: true, raw: true); }

    // ---------- signs on threads ----------
    void Placard(double t)
    {
        double k = Clamp(markAge / 0.16); k = markZ * k * k * (3 - 2 * k) * K * 0.92; string m = mark == "glint" ? "spark" : mark == "..." ? "..." + Math.Min(3, 1 + (int)(markAge % 2 / 0.45)) : mark;
        var s = Piece("sign " + m, 31, c =>
        {
            if (m == "spark") foreach (var (x, y, r) in new[] { (0, 0, 34), (42, 34, 16) }) { var p = Enumerable.Range(0, 8).Select(i => new V(x + Math.Sin(i * Math.PI / 4) * r * (i % 2 == 0 ? 1 : 0.3), y - Math.Cos(i * Math.PI / 4) * r * (i % 2 == 0 ? 1 : 0.3))).ToArray(); c.Mask(p); c.Hatch(p, Cutout.GOLD, 8, 2); c.Ink(p, 5, closed: true, tight: true, raw: true); }
            else if (m == "heart") PaperHeart(c, 0, 0, 34);
            else if (m == "anger") foreach (var (a, b) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }) c.Ink(P(a * 30, b * 9, a * 10, b * 10, a * 9, b * 30), 9, red);
            else if (m == "bulb") { c.Part(P(-24, -10, 0, -36, 24, -10, 11, 18, -11, 18), Cutout.GOLD); c.Rect(-10, 20, 20, 14, default, 4.5); foreach (double a in new[] { -2.6, -2.1, -1.57, -1, -0.5 }) c.Ink(P(Math.Cos(a) * 48, -10 + Math.Sin(a) * 48, Math.Cos(a) * 62, -10 + Math.Sin(a) * 62), 5); }
            else if (m == "sweat") Tear(c, 0, 0, 20);
            else if (m == "drops") { Tear(c, -20, 6, 14); Tear(c, 18, -10, 14); }
            else if (m == "gloom") for (int i = 0; i < 5; i++) c.Ink(P(i * 13 - 26, -34, i * 13 - 26, 12 + i % 2 * 20), 5, "#5a62a8");
            else if (m == "z") { c.Text(pen, "Z", -24, 18, 34); c.Text(pen, "Z", 2, -4, 46); c.Text(pen, "Z", 34, -32, 60); }
            else if (m.StartsWith("...")) { c.Room(P(-30, 0, 30, 0)); for (int i = 0; i < m[3] - '0'; i++) c.Dot(i * 24 - 24, 0, 7); }
            else c.Text(pen, m == "ha" ? "HA HA" : m == "shh" ? "Shhh" : m, 0, 0, m is "ha" or "shh" ? 50 : 86, m == "!" ? red : default);
        }, 18);
        s.Draw(pen, Math.Min(184, halfW - (m is "ha" or "shh" or "z" ? 100 : 62) * markZ), -158, k, 0.1 + Math.Sin(t * 2.1) * 0.05, thread: 420);
    }

    // ---------- things round him, each a card of its own ----------
    void Round(double t)
    {
        double Sway(int i) => Math.Sin(t * 1.3 + i * 2) * 0.03;
        if (gloomK > 0.02)
        {
            for (int i = 0; i < 6; i++) { double q = (t * 0.45 + i * 0.37) % 1; pen.Save(); pen.Alpha = 1; Piece("drop", 41, c => Tear(c, 0, 0, 18), 10, 7).Draw(pen, new[] { -196, 190, -150, 152, -205, 204 }[i], -170 + q * 420, K * 0.62 * Clamp(gloomK) * Clamp(q * 6) * Clamp((1 - q) * 6)); pen.Restore(); }
            Piece("cloud", 42, c => c.Part(P(-92, 20, -108, -8, -74, -34, -40, -30, -14, -60, 32, -50, 46, -28, 84, -32, 106, 0, 90, 22), "#8d97b8", 7, s: 12), 14, 12).Draw(pen, Math.Sin(t * 0.7) * 8, -240 - (1 - gloomK) * 200, K * 0.9, Sway(1), thread: 500);
        }
        if (drawK > 0.02)
        {
            double k = Clamp(drawK, 0, 1.1), x = easel * EASEL_X, y = hop + EASEL_Y;
            Piece("easel", 43, c => { c.Ink(P(-60, 108, -78, 330), 11); c.Ink(P(60, 108, 78, 330), 11); c.Rect(-92, -100, 184, 198, default); c.Rect(-104, 94, 208, 16, Cutout.WOOD, s: 8); }, 12, square: true).Draw(pen, x, y, k, 0.01);
            var sheet = Sheet; double wash = Clamp(held / 1.2); pen.Save(); pen.Translate(x, y); pen.Rotate(0.01); pen.Scale(k, k);
            if (wash > 0 && sheet.color != null && hold <= 0.02) { pen.Alpha = wash; pen.Image(sheet.color, -sheet.w / 2, -1 - sheet.h / 2, sheet.w, sheet.h); pen.Alpha = 1; }
            if (wash > 0 && sheet.fills != null) for (int i = 0; i < sheet.lines.Length; i++) if (sheet.fills[i] is { } c) { pen.M(sheet.lines[i][0]); foreach (var p in sheet.lines[i].Skip(1)) pen.L(p); pen.Z(); pen.Fill(Character.With(c, wash)); }
            Sketch(pen, sheet.lines, sketch, sheet.width); pen.Restore();
            foreach (var h in new[] { left, right }) if (h.kind == "pencil") Paw(h); // his hand goes over the sheet
        }
        if (codeK > 0.02)
        {
            double k = Clamp(codeK, 0, 1.05), x = easel * 250, y = hop - 14; Piece("screen", 44, c => c.Rect(-84, -80, 168, 160, "#4f4c66", s: 11), 12, square: true).Draw(pen, x, y, k, 0.02 + Sway(2) * 0.5, thread: 500);
            pen.Save(); pen.Translate(x, y); pen.Rotate(0.02 + Sway(2) * 0.5); pen.Scale(k, k); double left_ = typed, line = -50;
            foreach (string l in PROGRAMS[program]) { if (left_ <= 0) break; string s = l.Substring(0, (int)Math.Min(l.Length, left_)); left_ -= l.Length; pen.Text(s.TrimStart(), -74 + (l.Length - l.TrimStart().Length) * 9, line, 23, ((Brush)(l.StartsWith("//") ? "#b9e6b0" : "#fffaf0")).a); line += 25; }
            pen.Restore();
        }
        if (desk > 0.01)
        {
            double y = hop + (1 - desk) * 420;
            if (codeK > 0.02) Piece("laptop", 45, c => { c.Part(P(-62, 86, 62, 86, 68, 162, -68, 162), "#8f8aa4", raw: true, s: 12); c.Text(pen, "</>", 0, 124, 42, Cutout.GLASS); }, 11, square: true).Draw(pen, 0, hop + (1 - Math.Min(desk, codeK)) * 420 + 34, K, -0.015);
            Piece("desk", 46, c => { c.Rect(-190, 0, 380, 24, Cutout.WOOD, s: 10); c.Rect(-172, 26, 20, 150, Cutout.WOOD, s: 10); c.Rect(152, 26, 20, 150, Cutout.WOOD, s: 10); }, 13, square: true).Draw(pen, 0, y + 226, K, 0.01);
            if (codeK < 0.5) { Piece("keys", 47, c => { c.Rect(-66, -12, 132, 24, "#5a5a68", 5, s: 8, spill: 2); for (int i = -4; i < 5; i++) c.Ink(P(i * 13 - 4, 0, i * 13 + 4, 0), 4, Cutout.PAPER); }, 8, square: true).Draw(pen, 0, y + 216, K, -0.01); Piece("books", 48, c => { c.Rect(-30, 2, 56, 15, red, s: 7); c.Rect(-26, -14, 48, 15, Cutout.BLUE, s: 7); }, 9).Draw(pen, -168, y + 196, K); }
            if (left.kind != "mug" && right.kind != "mug") Piece("cup", 49, c => PaperCup(c, 0, 8), 9).Draw(pen, 172, y + 186, K);
            if (hold <= 0.5) foreach (var h in new[] { left, right }) if (h.y > 172 && h.kind == "fist") Paw(h);
        }
        if (hold > 0.02 && board != null)
        {
            double w = boardW / 2, z = boardH / 2, r = roll * 0.25; int q = (int)w * 1000 + (int)z; V at = (lean * 40, 230 + (1 - hold) * 70);
            Piece("board " + q, 50, c => c.Ink(P(-w, -z, w, -z, w, z, -w, z, -w, -z), 6, raw: true), 14, square: true).Draw(pen, at.x, at.y, hold, r);
            pen.Save(); pen.Translate(at.x, at.y); pen.Rotate(r); pen.Scale(hold, hold); pen.Image(board, -w, -z, boardW, boardH); pen.Restore();
            foreach (var h in new[] { left, right }) Paw(h);
        }
        if (musicK > 0.02) for (int i = 0; i < 3; i++)
        {
            double q = (t * 0.25 + i / 3.0) % 1; int d = codeK > 0.3 ? -easel : i % 2 == 0 ? -1 : 1;
            Piece("note " + i % 2, 51 + i % 2, c =>
            {
                if (i % 2 == 0) { c.Part(Cutout.Oval(-10, 26, 15, 11), red, 5, s: 6); c.Ink(P(4, 24, 4, -34), 6); c.Ink(P(4, -34, 26, -20, 22, -2), 6); }
                else { foreach (int a in new[] { -26, 20 }) c.Part(Cutout.Oval(a, 28, 14, 10), red, 5, s: 6); c.Ink(P(-14, 26, -14, -28), 6); c.Ink(P(32, 26, 32, -34), 6); c.Ink(P(-14, -28, 32, -34), 11); }
            }, 15, 8).Draw(pen, d * (186 + Math.Sin(t * 2 + i) * 6), 40 - q * 230, K * 0.62 * Clamp(musicK) * Clamp(q * 5) * Clamp((1 - q) * 5), Math.Sin(t * 2 + i) * 0.2);
        }
        if (thinkK > 0.02)
        {
            double end = THOUGHTS.Length * EVERY, pop = Clamp((thought - end - STORM) / 0.18);
            for (int i = 0; i < THOUGHTS.Length; i++)
            {
                double born = thought - i * EVERY; if (born <= 0 || pop >= 1) continue;
                var (x, y, text) = THOUGHTS[i]; double k = Clamp(born / 0.25), wild = Storm ? 4 : 0;
                Piece("thought " + i, 60 + i, c => { var l = text.Split('\n'); double w = l.Max(s => pen.Wide(s, 26)) / 2 + 16; c.Ink(Cutout.Oval(0, 0, w, 15 + l.Length * 13, 16), 5.5, closed: true); for (int n = 0; n < l.Length; n++) c.Text(pen, l[n], 0, (n - (l.Length - 1) / 2.0) * 25, 26); }, 10, 10).Draw(pen, x + Math.Sin(t * 50 + i) * wild, y + Math.Cos(t * 57 + i) * wild, k * (1 + Math.Sin(k * Math.PI) * 0.18) * Clamp(thinkK) * (1 - pop), (i % 2 == 0 ? -0.05 : 0.06) + Sway(i), thread: 500);
            }
        }
    }
    void Paw(Hold h) => Piece($"paw {h.kind}", 53, c => PaperHand(c, h.kind, 0, 0, 0, 1, 1, 1), 7, 8).Draw(pen, h.x + lean * 30, h.y, K * 0.95 * h.size, h.kind == "pencil" ? 0 : h.a * 0.4);

    // ---------- battery and door ----------
    void PaperBattery(double side)
    {
        red = accent; pen.Hand = true; pen.Ready(LETTERS); int full = (int)Math.Ceiling(Energy * 5 - 0.001); if (full == 1 && clock % 0.8 > 0.5) full = 0;
        Piece("battery " + full, 70, c => { c.Rect(-56, -26, 104, 52, default); c.Rect(50, -10, 11, 20, default, 5); Brush k = Energy > 0.5 ? "#6cb04a" : Energy < 0.2 ? "#e0303a" : Cutout.GOLD; for (int i = 0; i < full; i++) c.Rect(-49 + i * 19, -19, 15, 38, k, 0, 7, 1); c.Text(pen, "social", 0, 45, 26); }, 13).Draw(pen, side * 180, -196, K * 0.8 * Clamp(batteryK, 0, 1.1), 0.05 + Math.Sin(clock * 1.2) * 0.03, thread: 500);
    }
    void PaperDoorBack() { red = accent; Piece("frame", 71, c => { c.Rect(-26, -314, 480, 690, default, 7); c.Rect(0, -288, 400, 664, "#5d5468", s: 16); }, 10, square: true).Draw(pen, 0, 0); }
    void PaperDoorFront(double o, double rattle)
    {
        red = accent; pen.Hand = true; pen.Ready("goaway "); o = Math.Round(o * 12) / 12; double x = o * 138, r = DOOR_W; bool hands = outK > 0.35;
        V D(double u, double v) => (Mix(x, r, u), Mix(Mix(-286, 372, v) + (v - 0.45) * 52 * o, Mix(-286, 372, v), u)); V[] Board(double u0, double v0, double u1, double v1) => new[] { D(u0, v0), D(u1, v0), D(u1, v1), D(u0, v1) };
        Piece($"door {o} {hands}", 72, c =>
        {
            var p = Board(0, 0, 1, 1); c.Mask(p); c.Hatch(p, "#c4585c", 15); c.Ink(p, 7, closed: true, tight: true, raw: true);
            foreach (var (a, b) in new[] { (0.07, 0.44), (0.55, 0.93) }) c.Ink(Board(0.16, a, 0.86, b), 5, closed: true, tight: true, raw: true);
            V k = D(0.08, 0.5); c.Part(Cutout.Oval(k.x, k.y, 12, 12), Cutout.GOLD, 5, s: 6);
            if (o < 0.1) { V s = D(0.5, 0.16); c.Mask(Cutout.Box(s.x - 84, s.y - 34, 168, 68)); c.Ink(P(s.x - 84, s.y - 34, s.x + 84, s.y - 34, s.x + 84, s.y + 34, s.x - 84, s.y + 34, s.x - 84, s.y - 34), 5, raw: true); if (DoorSide > 0) c.Text(pen, "go away", s.x, s.y, 40, red); } // on the left side the door is a mirror picture: no words
            if (hands) foreach (var (w, col) in new[] { (19.0, (Brush)Cutout.INK), (9, Cutout.HAND) }) for (int i = 0; i < 4; i++) c.Ink(P(x - 12, 92 + i * 17, x + 20, 92 + i * 17), w, col, true, shake: 0);
        }, 8, square: true).Draw(pen, rattle, 0);
    }
}
