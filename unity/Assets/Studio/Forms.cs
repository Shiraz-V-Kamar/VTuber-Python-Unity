// What his strongest moods do to him. inferno: a burning skull for a head. zapped: electricity, and you see his bones.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

public partial class Blocky
{
    static readonly Brush[] FIRE = { "#e8261c", "#ff6a1a", "#ffb52e", "#fff0b0" };
    double burnK, flameK, zapK, zapAge, flare; bool Skulled => burnK > 0.5;
    public void Flare() => flare = 2.4; // flames for a moment, in any mood

    void UpdateForms(double dt, string moodName)
    {
        flare = Math.Max(0, flare - dt);
        burnK = Math.Max(0, Spring("burn", moodName == "inferno" ? 1 : 0, 120, 15)); zapK = Math.Max(0, Spring("zap", moodName == "zapped" ? 1 : 0, 400, 40));
        flameK = Math.Max(0, Spring("flame", moodName == "inferno" ? 1 : moodName == "rage" || flare > 0 ? 0.62 : 0, 90, 14));
        zapAge = moodName == "zapped" ? zapAge + dt : 0;
    }
    // Bones and skin take turns twice a second. Never faster than 3 times: quick flashes can harm some viewers.
    bool XRay => zapK > 0.5 && zapAge % 0.48 < 0.3;

    void FlamesBehind()
    {
        if (flameK < 0.02) return;
        double k = Clamp(flameK, 0, 1.2); pen.Glow((0, 160), 460 * k, new Color(1, 0.4f, 0.08f), 0.5 * k);
        pen.Flames((0, FLOOR + 10), 56, 5, 11 * k, clock);
        Embers(k);
    }
    void Embers(double k)
    {
        for (int i = 0; i < 16; i++) { double q = (clock * (0.35 + Any(i) * 0.3) + Any(i, 1)) % 1, x = (Any(i, 2) - 0.5) * 520 + Math.Sin(clock * 3 + i) * 18, y = 330 - q * 700, r = (4 + Any(i, 3) * 7) * (1 - q) * Math.Min(1, k); pen.M((x, y - r * 2)).L((x + r, y)).L((x, y + r * 1.3)).L((x - r, y)).Z(); pen.Fill(FIRE[1 + i % 2]); }
    }

    // His head is a skull wrapped in one tall mane of fire.
    void BurningHead(Func<double, double, double, double, V, V> H, Func<double, double, double, V> F)
    {
        double k = Clamp(burnK, 0, 1.1); V o = H(0, -22, 0, 0, default); double drift = -yaw * 70 - lean * 60 + roll * 60;
        pen.Glow((o.x, o.y - 60), 400, new Color(1, 0.45f, 0.08f), 0.8 * k);
        Fill(new[] { H(-26, 96, 0, 0, default), H(26, 96, 0, 0, default), H(24, 150, 0, 0, default), H(-24, 150, 0, 0, default) }, "#a8652c", 5); for (int i = 0; i < 3; i++) Fill(new[] { H(-30, 112 + i * 14, 0, 0, default), H(30, 112 + i * 14, 0, 0, default), H(26, 121 + i * 14, 0, 0, default), H(-26, 121 + i * 14, 0, 0, default) }, "#e9c98d", 4); // neck bones
        pen.Mane(o, 108 * (0.6 + 0.4 * k), 3.5 * k, clock, drift);
        Blaze(F);
        pen.Flames(H(0, -104, 20, 0, default), 27, 3.1, 4.4 * k, clock * 1.15 + 9, drift * 0.3); // some of it in front, over his forehead
    }

    void Blaze(Func<double, double, double, V> F)
    {
        Brush bone = "#ffe9b8", mid = "#eab56c", shade = "#b5692f", hole = "#260806"; double J = Math.Max(0, open - 0.15) * 40, j = 4 + J; // below 0.15: teeth closed
        V[] P(double z, params double[] n) => Pts(n).Select(q => F(q.x, q.y, z)).ToArray();
        Fill(P(0, -60, 50, 60, 50, 54, 116 + j, -54, 116 + j), hole, 6);
        Fill(P(2, -80, 34, -62, 42, -52, 88 + j, 52, 88 + j, 62, 42, 80, 34, 70, 100 + j, 36, 136 + j, -36, 136 + j, -70, 100 + j), shade, 9); Fill(P(2, -74, 46, -62, 50, -50, 92 + j, 34, 94 + j, 26, 132 + j, -34, 132 + j, -66, 98 + j), mid, 8); Fill(P(3, -46, 104 + j, 14, 106 + j, 6, 129 + j, -32, 129 + j), bone, 6); // jaw and chin
        Fill(P(4, -100, -66, -90, -118, -54, -150, 0, -160, 54, -150, 90, -118, 100, -66, 94, -22, 104, 6, 94, 38, 62, 52, 54, 80, -54, 80, -62, 52, -94, 38, -104, 6, -94, -22), mid, 14); // skull with cheekbones
        Fill(P(5, -92, -66, -83, -112, -50, -142, 0, -151, 34, -147, 58, -112, 62, -62, 30, -34, 14, 30, -14, 30, -30, -34, -76, -50), bone, 16); // the lit forehead
        Fill(P(5, 62, -144, 90, -118, 100, -66, 94, -22, 104, 6, 94, 38, 62, 52, 54, 80, 34, 80, 56, 44, 84, 14, 76, -60), shade, 9);
        Fill(P(6, -98, 8, -66, 24, -38, 34, -46, 46, -66, 46, -90, 34), bone, 6); // left cheekbone
        Fill(P(7, -34, -146, -26, -118, -38, -104, -24, -80, -31, -106, -18, -118, -27, -146), shade, 1); Fill(P(7, 46, -128, 36, -108, 47, -94, 41, -108, 52, -126), hole, 1); // cracks
        foreach (int d in new[] { -1, 1 })
        {
            Fill(P(8, d * 12, 2, d * 18, -26, d * 50, -46, d * 90, -60, d * 95, -30, d * 86, 14, d * 58, 30, d * 24, 24), shade, 9);
            Fill(P(9, d * 15, 0, d * 22, -18, d * 52, -34, d * 86, -48, d * 89, -24, d * 80, 10, d * 56, 25, d * 27, 20), hole, 9); // angry sockets
            V e = F(d * 52 + gx * 10, -6 + gy * 7, 10); double beat = 1 + 0.12 * Math.Sin(clock * 11 + d);
            pen.Glow(e, 50 * beat, new Color(1, 0.28f, 0.04f), 1); pen.Ellipse(e, 13 * beat, 11 * beat); pen.Fill("#ff5a12"); pen.Ellipse(e, 8 * beat, 7 * beat); pen.Fill("#ffd34a"); pen.Arc(e, 3.4); pen.Fill("#fffbe0"); // embers for eyes
            Fill(P(11, d * 8, 4, d * 12, -30, d * 46, -56, d * 92, -74, d * 96, -60, d * 52, -38, d * 22, -18), d < 0 ? bone : mid, 5); // brow bone hangs over them
            Fill(P(8, d * 58, 42, d * 84, 34, d * 74, 58, d * 62, 76), hole, 5); // hollow cheek
            Fill(P(10, d * 3, 20, d * 14, 40, d * 7, 48, d * 2, 42), hole, 2); // nose
        }
        // long teeth, straight in the bone: the lower half moves down when he talks
        double Seam(double u) => 82 - 10 * u * u; double Top(double u) => 64 - 5.5 * u * u; double Bot(double u) => 101 - 14 * u * u + J;
        void Band(Func<double, double> a, Func<double, double> b, double from, double to, Brush c) { var p = new V[26]; for (int i = 0; i < 13; i++) { double u = from + (to - from) * i / 12; p[i] = F(u * 58, a(u), 6); p[25 - i] = F(u * 58, b(u), 6); } Fill(p, c, 1); }
        Band(u => Seam(u) + J, _ => 104 + j, -1.05, 1.05, mid); Fill(P(6, 37, 74 + J, 61, 71 + J, 62, 104 + j, 33, 104 + j), shade, 1);
        Band(u => Seam(u) - 1.2, u => Seam(u) + J + 1.6, -1, 1, hole);
        double[] cut = { -0.88, -0.69, -0.47, -0.24, 0, 0.24, 0.47, 0.69, 0.88 };
        for (int i = 0; i < 8; i++)
        {
            double a = cut[i], b = cut[i + 1]; bool dark = i > 5; Brush c = dark ? mid : "#fff6dd", c2 = dark ? "#c98a48" : "#f2d9a6";
            double x0 = a * 57, x1 = b * 57, t = (x1 - x0) * 0.1; Fill(P(7, x0 + t, Top(a), x1 - t, Top(b), x1, Seam(b) - 1, x0, Seam(a) - 1), c, 1.5); Fill(P(7, x1 - t * 2.8, Top(b) + 1, x1 - t, Top(b) + 1, x1, Seam(b) - 1.5, x1 - t * 2, Seam(b) - 1.5), c2, 0.5);
            a *= 0.93; b *= 0.93; x0 = a * 57; x1 = b * 57; Fill(P(7, x0, Seam(a) + J + 1.5, x1, Seam(b) + J + 1.5, x1 - t, Bot(b), x0 + t, Bot(a)), c, 1.5); Fill(P(7, x1 - t * 2.2, Seam(b) + J + 2, x1, Seam(b) + J + 2, x1 - t, Bot(b) - 1, x1 - t * 2.8, Bot(b) - 1), c2, 0.5);
        }
        foreach (double u in cut) // dark gaps, thin at the roots
        {
            double x = u * 57; Fill(P(8, x, Top(u) - 7, x + 1.2, Top(u) + 5, x + 0.8, Seam(u), x - 0.8, Seam(u), x - 1.2, Top(u) + 5), hole, 0.3);
            x *= 0.93; Fill(P(8, x, Bot(u) + 6, x + 1.1, Bot(u) - 5, x + 0.8, Seam(u) + J, x - 0.8, Seam(u) + J, x - 1.1, Bot(u) - 5), hole, 0.3);
        }
    }

    // A biker's leather jacket with spikes and a chain, over his own.
    void Leather(Func<double, double, V> B, bool spikes = true)
    {
        const string LEATHER = "#17161d", SHINE_ = "#3d3b4a", STEEL = "#c9cedb", STEEL_D = "#7a8093"; V[] P(double d, params double[] n) => Pts(n).Select(q => B(q.x * d, q.y)).ToArray();
        void Spike(V a, double x, double y, double w) { double l = Math.Sqrt(x * x + y * y), nx = -y / l * w, ny = x / l * w; Fill(new V[] { (a.x + nx, a.y + ny), (a.x + x, a.y + y), (a.x - nx, a.y - ny) }, STEEL, 1); Fill(new V[] { a, (a.x + x, a.y + y), (a.x - nx, a.y - ny) }, STEEL_D, 1); }
        Fill(Bs(JACKET), LEATHER, 12); Fill(P(1, -12, 130, 12, 130, 10, 256, -10, 256), "#0c0b10", 2);
        IEnumerable<V> Bs(V[] p) => p.Select(q => B(q.x, q.y));
        for (int i = 0; i < 9; i++) Fill(P(1, -4, 150 + i * 11.5, 4, 150 + i * 11.5, 4, 156 + i * 11.5, -4, 156 + i * 11.5), i % 2 == 0 ? STEEL : STEEL_D, 1); // zip
        foreach (int d in new[] { -1, 1 })
        {
            Fill(P(d, 14, 118, 66, 112, 84, 142, 50, 172, 16, 204), SHINE_, 5); Fill(P(d, 20, 126, 60, 120, 74, 142, 46, 164, 20, 190), "#24222d", 4); // lapel
            foreach (var (x, y) in new[] { (30.0, 178.0), (62, 126) }) { pen.Arc(B(d * x, y), 4); pen.Fill(STEEL); }
            Fill(P(d, 40, 206, 82, 198, 82, 204, 40, 212), STEEL_D, 1); // pocket zip
            if (spikes) for (int i = 0; i < 4; i++) Spike(B(d * (50 + i * 16), 116 + i * i * 2.4), d * (6 + i * 9), -34 + i * 5, 8); // shoulders
        }
        Fill(P(1, -99, 240, 99, 240, 99, 260, -99, 260), "#0c0b10", 4); for (int i = -5; i <= 5; i++) if (i != 0) { pen.Arc(B(i * 17, 250), 4); pen.Fill(STEEL); } Fill(P(1, -14, 237, 14, 237, 14, 263, -14, 263), STEEL, 5); Fill(P(1, -7, 243, 7, 243, 7, 257, -7, 257), "#0c0b10", 3); // belt
        for (int i = 0; i <= 13; i++) // chain, shoulder to hip
        {
            double q = i / 13.0; V a = B(-86 + q * 176, 138 + q * 98 + Math.Sin(q * Math.PI) * 16); double turn = 0.5 + Math.Cos(q * Math.PI) * 0.25;
            if (i % 2 == 0) { pen.Ellipse(a, 11, 7, turn); pen.Stroke("#4b5063", 8); pen.Ellipse(a, 11, 7, turn); pen.Stroke(STEEL, 4.5); } else { double c = Math.Cos(turn) * 9, s = Math.Sin(turn) * 9; pen.M((a.x - c, a.y - s)).L((a.x + c, a.y + s)); pen.Stroke("#4b5063", 9); pen.M((a.x - c, a.y - s)).L((a.x + c, a.y + s)); pen.Stroke(STEEL, 5); }
        }
    }

    void Skull(Func<double, double, double, double, V, V> H, Func<double, double, double, V> F, Brush bone, Brush shade, Brush hole) // the X-ray one
    {
        V[] P(double z, params double[] n) => Pts(n).Select(q => F(q.x, q.y, z)).ToArray();
        double j = 6 + open * 34 + Math.Abs(Math.Sin(clock * 30)) * 7;
        Fill(P(0, -62, 62, 62, 62, 60, 112 + j, -60, 112 + j), hole, 6); // inside of the mouth
        Fill(P(2, -78, 40, -62, 44, -52, 92 + j, 52, 92 + j, 62, 44, 78, 40, 74, 104 + j, 48, 130 + j, -48, 130 + j, -74, 104 + j), shade, 8); Fill(P(2, -74, 60, -62, 60, -52, 92 + j, 44, 92 + j, 42, 128 + j, -46, 128 + j, -70, 102 + j), bone, 7); // jaw
        Fill(P(4, -104, -64, -86, -126, -42, -150, 42, -150, 86, -126, 104, -64, 106, 4, 92, 42, 62, 54, 56, 80, -56, 80, -62, 54, -92, 42, -106, 4), bone, 13);
        Fill(P(4, 58, -142, 86, -126, 104, -64, 106, 4, 92, 42, 62, 54, 56, 80, 30, 80, 52, 40, 80, 14, 82, -60), shade, 8);
        Fill(P(5, -58, -138, -40, -112, -52, -96, -36, -78, -44, -98, -30, -112), shade, 1); // a crack
        foreach (int d in new[] { -1, 1 })
        {
            Fill(P(9, d * 48 - 33, -22, d * 48 - 20, -38, d * 48 + 22, -36, d * 48 + 34, -18, d * 48 + 30, 18, d * 48 + 10, 31, d * 48 - 22, 27, d * 48 - 34, 8), hole, 10);
            V e = F(d * 48 + gx * 9, -2 + gy * 8, 10);
            pen.Arc(e, 9 + Math.Sin(clock * 38) * 1.5); pen.Fill("#ffffff");
            pen.New(); foreach (var q in RIM) pen.L(F(d * (49 + q.x), -2 + q.y, 14)); pen.Z(); pen.Stroke("#9ff0ff", 7); // his glasses stay on
        }
        Fill(P(17, -15, -10, 15, -10, 13, -1, -13, -1), "#9ff0ff", 2);
        Fill(P(10, 0, 20, 13, 42, 3, 39, 0, 44, -3, 39, -13, 42), hole, 2);
        for (int i = 0; i < 6; i++) { double x = -47 + i * 15.8; Fill(P(7, x, 66, x + 14, 66, x + 13, 84, x + 1, 84), "#fffaf0", 3); if (i is > 0 and < 5) Fill(P(5, x + 1, 90 + j, x + 13, 90 + j, x + 14, 105 + j, x, 105 + j), "#fffaf0", 3); }
        for (int i = 1; i < 6; i++) { double x = -47.8 + i * 15.8; Fill(P(7, x - 1, 60, x + 1, 60, x + 1, 82, x - 1, 82), hole, 0.1); }
    }

    // The X-ray picture: a dark body with a bright edge, and all his bones.
    void Bones(Func<double, double, double, double, V, V> H, Func<double, double, double, V> F, Func<double, double, V> B, double sq)
    {
        const string BODY = "#10154a", EDGE = "#7feaff", BONE = "#f4fbff"; int step = (int)Math.Floor(clock * 14);
        double Rnd(int i) { double v = Math.Sin(i * 91.7 + step * 47.3) * 43758.5453; return v - Math.Floor(v); }
        V[] hair = Enumerable.Range(0, 34).Select(i => { double a = Math.PI * (1.22 - i / 33.0 * 1.44), r = i % 2 == 0 ? 142 : 196 + Rnd(i) * 52; return H(Math.Cos(a) * r, -40 - Math.Sin(a) * r, 0, 0, default); }).Append(H(0, 128, 0, 0, default)).ToArray(); // it stands on end
        var arms = new[] { (left, -1), (right, 1) }.Select(q => Joints(q.Item1, q.Item2, sq, B)).ToArray();
        foreach (bool edge in new[] { true, false })
        {
            Brush c = edge ? EDGE : BODY; double grow = edge ? 14 : 0;
            void Part(IEnumerable<V> p) { var all = p.ToArray(); Path(all, 8); if (edge) pen.Stroke(c, grow); else pen.Fill(c); }
            Part(hair); Part(HOOD.Select(q => B(q.x, q.y))); Part(JACKET.Select(q => B(q.x, q.y)));
            foreach (int d in new[] { -1, 1 }) { Part(LEG.Select(q => B(q.x * d, q.y))); Part(Flip(SHOE, d)); Part(EAR.Select(q => H(q.x * d, q.y, -6, 0, default))); }
            foreach (var (s, m, w, h) in arms) { pen.M(s).L(m).L(w).L(h); pen.Stroke(c, 58 + grow); }
        }
        void Bone(V a, V b, double w) { double dx = b.x - a.x, dy = b.y - a.y, l = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)), nx = -dy / l * w * 0.55, ny = dx / l * w * 0.55; pen.M(a).L(b); pen.Stroke(BONE, w); foreach (var p in new[] { a, b }) foreach (int d in new[] { -1, 1 }) { pen.Arc((p.x + nx * d, p.y + ny * d), w * 0.72); pen.Fill(BONE); } }
        for (int i = 0; i < 7; i++) Fill(new[] { B(-9, 122 + i * 18), B(9, 122 + i * 18), B(7, 135 + i * 18), B(-7, 135 + i * 18) }, BONE, 3); // spine
        foreach (int d in new[] { -1, 1 })
        {
            Bone(B(d * 14, 130), B(d * 72, 140), 8);
            for (int i = 0; i < 4; i++) { double y = 150 + i * 19, w = 64 - i * 6; pen.M(B(d * 10, y)).C(B(d * w * 0.8, y - 9), B(d * w * 1.2, y + 8), B(d * w * 0.55, y + 22)); pen.Stroke(BONE, 8); }
            Fill(new[] { B(d * 4, 240), B(d * 40, 232), B(d * 56, 246), B(d * 36, 268), B(d * 18, 262) }, BONE, 7);
            Bone(B(d * 46, 268), B(d * 46, 302), 10); Bone(B(d * 46, 316), B(d * 45, 340), 9); Fill(Flip(Pts(34, 350, 64, 350, 94, 360, 94, 367, 34, 367), d), BONE, 5);
        }
        foreach (var ((s, m, w, _), h) in arms.Zip(new[] { left, right }, (a, h) => (a, h)))
        {
            Bone(s, m, 10); Bone((m.x * 0.8 + w.x * 0.2, m.y * 0.8 + w.y * 0.2), w, 9); var o = (V)(h.x + lean * 30, h.y + (1 - sq) * 60); double c = Math.Cos(h.a), n = Math.Sin(h.a);
            V Q(double x, double y) => (o.x + x * c - y * n, o.y + x * n + y * c); Fill(new[] { Q(-15, -8), Q(15, -8), Q(11, 18), Q(-11, 18) }, BONE, 5);
            for (int i = 0; i < 4; i++) { double a = (i - 1.5) * 0.24, len = h.kind is "open" or "three" ? 56 : 30; pen.M(Q((i - 1.5) * 10, -12)).L(Q((i - 1.5) * 10 + Math.Sin(a) * len, -12 - Math.Cos(a) * len)); pen.Stroke(BONE, 7); }
        }
        Skull(H, F, BONE, "#b5cdea", BODY);
    }

    void Sparks() // jagged arcs around him
    {
        if (zapK < 0.1) return;
        int step = (int)Math.Floor(clock * 14); double Rnd(int i) { double v = Math.Sin(i * 57.3 + step * 31.7) * 24634.6345; return v - Math.Floor(v); }
        pen.Glow((0, 60), 380, new Color(0.35f, 0.8f, 1), 0.3 * zapK);
        for (int i = 0; i < 7; i++) { double a = Rnd(i) * Math.PI * 2, r = 0.85 + Rnd(i + 20) * 0.4; Zap((Math.Cos(a) * 150 * r, 80 + Math.Sin(a) * 290 * r), (Math.Cos(a + 0.7) * 190 * r, 80 + Math.Sin(a + 0.7) * 320 * r), i * 7 + step * 50, 26, 6); }
    }

    // One bolt from a to b.
    void Zap(V a, V b, int seed, double jag, double width)
    {
        const int N = 7; pen.New();
        for (int i = 0; i <= N; i++) { double q = (double)i / N, v = Math.Sin(seed * 12.9898 + i * 78.233) * 43758.5453, o = i is 0 or N ? 0 : (v - Math.Floor(v) - 0.5) * 2 * jag, dx = b.x - a.x, dy = b.y - a.y, l = Math.Max(1, Math.Sqrt(dx * dx + dy * dy)); pen.L((a.x + dx * q - dy / l * o, a.y + dy * q + dx / l * o)); }
        pen.Stroke(new Color(0.3f, 0.75f, 1, 0.55f), width * 2.4); pen.Stroke("#f2fdff", width);
    }
}
