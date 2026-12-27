// Anime looks. Scenes: five backgrounds that stay (more of Scenes.cs). Moments: five short ones on top of any background.
// Lines are redrawn about 12 times a second, like hand animation.
using System;
using UnityEngine;

public static partial class Scenes
{
    public static V Him = (960, 400); public static double Unit = 1.6; // his head and his size, in the units of Scenes.cs

    static double Rnd(int i, int k) { double x = Math.Sin(i * 127.1 + k * 311.7) * 43758.5453; return x - Math.Floor(x); }
    // A streak with two sharp ends, thickest at a quarter. a = angle it points to.
    static void Streak(double x, double y, double len, double w, double a, Brush c)
    {
        double s = Math.Sin(a), k = Math.Cos(a); V P(double u, double v) => (x + u * k - v * s, y + u * s + v * k);
        pen.M(P(0, 0)).L(P(len * 0.25, -w / 2)).L(P(len, 0)).L(P(len * 0.25, w / 2)).Z(); pen.Fill(c);
    }
    static void Star(double x, double y, double r, Brush c) { pen.New(); for (int i = 0; i < 8; i++) { double q = i % 2 == 0 ? r : r * 0.17, a = i * Math.PI / 4; pen.L((x + Math.Cos(a) * q, y + Math.Sin(a) * q)); } pen.Z(); pen.Fill(c); }
    static Color White(double a) => new(1, 1, 1, (float)a);

    static void SpeedLines()
    {
        Box(0, 0, wide, 1080, pen.Fade(0, 1080, Lit(0.36), Lit(0.86), Lit(0.36)));
        for (int i = 0; i < 95; i++)
        {
            double d = Rnd(i, 1), y = Rnd(i, 2) * 1080, len = 320 + d * 1000, span = wide + 2 * len, x = wide + len - (t * (1500 + d * 2900) + Rnd(i, 3) * span) % span;
            Streak(x, y, len, 4 + d * 15, 0, i % 4 == 0 ? Character.With(Lit(0.2), 0.7f) : White(0.16 + d * 0.5));
        }
    }

    static void PowerUp()
    {
        double u = Unit, k = u / 1.64, cx = Him.x, foot = Him.y + 372 * u, y0 = Him.y + 100 * u;
        Box(0, 0, wide, 1080, Lit(0.12)); pen.New(); for (int i = 0; i < 24; i++) { double a = i * Math.PI / 12 + t * 0.1; pen.Move((cx, y0)).L((cx + Math.Cos(a) * 2400, y0 + Math.Sin(a) * 2400)).L((cx + Math.Cos(a + 0.11) * 2400, y0 + Math.Sin(a + 0.11) * 2400)); } pen.Fill(Lit(0.24));
        pen.Glow((cx, y0), 640 * k, new Color(1, 0.29f, 0.29f), 0.5);
        Blaze(cx, foot, k, 620, FAR, ("#7d1c1c", 1, 0), ("#a62f1c", 0.78, 0.1)); Drops(cx, foot, k);
        Blaze(cx, foot + 10 * k, k, 480, NEAR, ("#e2381f", 1, 0), ("#f6742a", 0.8, 0.1), ("#fdb03c", 0.56, 0.24), ("#ffe37d", 0.3, 0.42));
    }
    static readonly (double high, double hook)[] FAR = { (260, -0.5), (420, 0.6), (560, -0.5), (700, 0.5), (760, -0.4), (560, 0.6), (400, -0.6), (240, 0.5) }, NEAR = { (220, -0.6), (380, 0.7), (330, -0.6), (520, 0.5), (430, -0.6), (330, 0.6), (210, -0.5) };

    // Fire on the ground, drawn as tongues with hooked tips. half: half its width. Each layer: color, how high the tips reach, how far it sinks in.
    static void Blaze(double x, double y, double k, double half, (double high, double hook)[] tongues, params (string color, double high, double sunk)[] layers)
    {
        int n = tongues.Length; V[] low = new V[n + 1]; for (int i = 0; i <= n; i++) { double a = -1 + 2.0 * i / n; low[i] = (a * half + (i > 0 && i < n ? Math.Sin(t * 1.7 + i * 2.3) * 12 : 0), -(1 - a * a) * half * 0.34 + (i % 2) * 12 * (i < n ? 1 : 0)); }
        pen.Save(); pen.Translate(x, y); pen.Scale(k, k);
        foreach (var (color, high, sunk) in layers)
        {
            V In(V p) => (p.x * (1 - sunk), p.y * (1 - sunk) + 30 * sunk); pen.M(In(low[0]));
            for (int i = 0; i < n; i++) // up to the tip and down into the next gap
            {
                var (h, c) = tongues[i]; h *= 1 + 0.17 * Math.Sin(t * 3.1 + i * 2.1) + 0.1 * Math.Sin(t * 5.3 + i * 4.4); c *= 1 + 0.45 * Math.Sin(t * 2.3 + i * 1.7);
                V a = In(low[i]), b = In(low[i + 1]); double mx = (a.x + b.x) / 2, my = (a.y + b.y) / 2, tx = (-1 + (2.0 * i + 1) / n) * half + c * 46 + Math.Sin(t * 2 + i * 1.3) * 14, ty = low[i].y - h; tx = mx + (tx - mx) * high; ty = my + (ty - my) * high;
                double w = Math.Max(1, Math.Sqrt((b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y))), l = Math.Max(1, Math.Sqrt((tx - mx) * (tx - mx) + (ty - my) * (ty - my))), ux = (tx - mx) / l, uy = (ty - my) / l, ex = (b.x - a.x) / w, ey = (b.y - a.y) / w, dx = ux + ex * c, dy = uy + ey * c, m = Math.Sqrt(dx * dx + dy * dy); dx /= m; dy /= m;
                pen.C((a.x - ex * w * 0.18 + ux * l * 0.38, a.y - ey * w * 0.18 + uy * l * 0.38), (tx - dx * l * 0.5 - ex * w * 0.1, ty - dy * l * 0.5 - ey * w * 0.1), (tx, ty)).C((tx - dx * l * 0.42 + ex * w * 0.12, ty - dy * l * 0.42 + ey * w * 0.12), (b.x + ex * w * 0.02 + ux * l * 0.42, b.y + ey * w * 0.02 + uy * l * 0.42), b);
            }
            pen.C((half * 0.7 * (1 - sunk * 0.3), 58 - sunk * 14), (-half * 0.7 * (1 - sunk * 0.3), 58 - sunk * 14), In(low[0])).Z(); pen.Fill(color);
        }
        pen.Restore();
    }
    static void Drops(double x, double y, double k) // loose bits of fire float up
    {
        for (int i = 0; i < 12; i++)
        {
            double q = (t * (0.2 + Rnd(i, 1) * 0.16) + Rnd(i, 2)) % 1, side = i % 2 == 0 ? 1 : -1, cx = x + side * (250 + Rnd(i, 3) * 420) * k + Math.Sin(t * 2.4 + i) * 16, cy = y - (120 + q * 820) * k, r = (10 + Rnd(i, 4) * 9) * k * Math.Sin(q * Math.PI); if (r < 1) continue;
            foreach (var (z, c) in new[] { (1.0, "#f6742a"), (0.52, "#fdb03c") }) { double s = r * z, b = cy + r * (1 - z) * 0.6; pen.M((cx + side * s * 0.6, b - s * 2.7)).C((cx + side * s * 0.4, b - s * 1.3), (cx + side * s * 1.2, b - s * 0.7), (cx + side * s, b + s * 0.2)).C((cx + side * s * 0.8, b + s * 1.2), (cx - side * s * 0.8, b + s * 1.2), (cx - side * s, b + s * 0.2)).C((cx - side * s * 1.1, b - s * 0.9), (cx - side * s * 0.1, b - s * 1.1), (cx + side * s * 0.6, b - s * 2.7)).Z(); pen.Fill(c); }
        }
    }

    static void DarkAura()
    {
        pen.Radial((Him.x, Him.y + 60), 150, 1050, "#a884e6", "#51348c", "#150c2a");
        int n = tall ? 17 : 38;
        for (int i = 0; i < n; i++) // they creep up, some light, some dark
        {
            double x0 = (i + 0.5) / n * wide, reach = 430 + 560 * (0.5 + 0.5 * Math.Sin(t * 0.55 + i * 2.4)) * (0.5 + Rnd(i, 1) * 0.5), w = 9 + Rnd(i, 2) * 17;
            V At(int j, int side) { double q = j / 22.0, y = 1090 - reach * q; return (x0 + Math.Sin(y * 0.0135 + t * 1.9 + i * 1.3) * (12 + 24 * q) + side * w * (1 - q), y); }
            pen.New(); for (int j = 0; j <= 22; j++) pen.L(At(j, -1)); for (int j = 21; j >= 0; j--) pen.L(At(j, 1)); pen.Z();
            pen.Fill(i % 3 == 1 ? new Color(0.76f, 0.6f, 1, 0.5f) : new Color(0.07f, 0.03f, 0.15f, 0.85f));
        }
        for (int i = 0; i < 14; i++) { double q = (t * 0.07 + Rnd(i, 3)) % 1; pen.Glow((Rnd(i, 4) * wide, 1150 - q * 900), 190, new Color(0.05f, 0.02f, 0.12f), 0.75 * (1 - q)); } // dark smoke
        Edge(new Color(0.04f, 0.01f, 0.1f), 0.75f);
    }

    static void SparkleDream()
    {
        Box(0, 0, wide, 1080, pen.Fade(0, 1080, "#c9b2f7", "#ffc4e0", "#ffe3c2")); pen.Glow((Him.x, Him.y), 700, Color.white, 0.6);
        string[] tints = { "#ffffff", "#ff9ecb", "#fff0a8", "#b9e4ff" };
        for (int i = 0; i < (tall ? 16 : 32); i++) // out-of-focus lights
        {
            double r = 36 + Rnd(i, 1) * 105, span = 1080 + 2 * r, y = 1080 + r - (t * (14 + Rnd(i, 2) * 26) + Rnd(i, 3) * span) % span, x = Rnd(i, 4) * wide + Math.Sin(t * 0.5 + i) * 22; var c = ((Brush)tints[i % 4]).a;
            Dot(x, y, r, Character.With(c, 0.3f)); pen.Arc((x, y), r); pen.Stroke(Character.With(c, 0.6f), 4);
        }
        for (int i = 0; i < (tall ? 18 : 38); i++) // each one lights up at a new place
        {
            double life = t / (1.3 + Rnd(i, 5) * 1.4) + Rnd(i, 6), q = life % 1; int seed = i + 40 * ((int)life % 97);
            double x = Rnd(seed, 7) * wide, y = Rnd(seed, 8) * 1080, r = (18 + Rnd(seed, 9) * 48) * Math.Sin(q * Math.PI); pen.Glow((x, y), r * 1.6, Color.white, 0.55); Star(x, y, r, i % 4 == 0 ? "#fff3b0" : "#ffffff");
        }
    }

    static void SunRays()
    {
        Box(0, 0, wide, 1080, Lit(0.62)); double x = Him.x, y = Him.y + 60 * Unit; const int N = 16;
        pen.New(); for (int i = 0; i < N; i++) { double a = i * Math.PI * 2 / N + t * 0.13; pen.Move((x, y)).L((x + Math.Cos(a) * 2600, y + Math.Sin(a) * 2600)).L((x + Math.Cos(a + Math.PI / N) * 2600, y + Math.Sin(a + Math.PI / N) * 2600)); } pen.Fill(Color.Lerp(Lit(1), Color.white, 0.12f));
        foreach (var (r, c) in new (double, Color)[] { (345, Lit(0.42)), (318, new Color(1, 0.96f, 0.86f)), (292, Color.Lerp(Lit(1), new Color(1, 0.8f, 0.35f), 0.6f)) }) { pen.Arc((x, y), r * Unit * (1 + Math.Sin(t * 2.2) * 0.012)); pen.Fill(c); }
        Edge(Lit(0.1), 0.35f);
    }

    static void ComicDots()
    {
        Box(0, 0, wide, 1080, pen.Linear((0, 0), (wide, 1080), "#ffd84f", "#ffc02e", "#ff9a3a", 0.5));
        const double G = 46; double go = t * 16 % (2 * G); pen.New();
        for (int r = -3; r < 1080 / G + 3; r++) for (int c = -3; c * G < wide + 3 * G; c++) // small near him, big at the edges
        {
            if (((r + c) & 1) != 0) continue; double x = c * G + go, y = r * G + go, far = Math.Sqrt((x - Him.x) * (x - Him.x) + (y - Him.y - 80) * (y - Him.y - 80)) / 900, z = G * 0.72 * Math.Max(0, Math.Min(1.1, far * 1.25 - 0.22)); if (z < 2) continue;
            pen.Move((x + z, y)); for (int i = 1; i < 14; i++) pen.L((x + Math.Cos(i * Math.PI / 7) * z, y + Math.Sin(i * Math.PI / 7) * z)); pen.Z();
        }
        pen.Fill(Lit(0.95));
    }

    static void Waves() // the old Japanese pattern: rows of round waves
    {
        Box(0, 0, wide, 1080, "#16294f"); const double R = 104; int row = 0;
        for (double y = -R * 0.2 - (t * 14 % R); y < 1080 + R * 1.2; y += R / 2, row++)
        {
            int n = row + (int)(t * 14 / R) * 2; double x0 = (n % 2 == 0 ? 0 : R) - 2 * R + Math.Sin(t * 0.8 + n * 0.5) * 9;
            foreach (var (k, c) in new (double, Brush)[] { (1, "#f1ead8"), (0.93, "#2a5a9a"), (0.72, "#f1ead8"), (0.65, "#3a78bd"), (0.42, "#f1ead8"), (0.35, "#1f447c") })
            {
                pen.New(); for (double x = x0; x < wide + 2 * R; x += 2 * R) { pen.Move((x + R * k, y + R)); for (int i = 1; i < 36; i++) pen.L((x + Math.Cos(i * Math.PI / 18) * R * k, y + R + Math.Sin(i * Math.PI / 18) * R * k)); pen.Z(); }
                pen.Fill(c);
            }
        }
        pen.Radial((Him.x, Him.y + 40), 260, 1000, new Color(0.8f, 0.9f, 1, 0.3f), new Color(0.1f, 0.2f, 0.4f, 0.1f), new Color(0.03f, 0.06f, 0.18f, 0.6f));
    }

    static void RedMoon() // a night for ninjas
    {
        Box(0, 0, wide, 1080, pen.Fade(0, 1080, "#1a1238", "#5c1f4e", "#c24a4a")); double x = Him.x + turn * 0.3, y = Him.y - 20, r = tall ? 330 : 400;
        for (int i = 0; i < 40; i++) Dot(Rnd(i, 1) * wide, Rnd(i, 2) * 520, 1.5 + 1.5 * (0.5 + 0.5 * Math.Sin(t * 2 + i)), "#ffe9d8");
        pen.Glow((x, y), r * 1.9, new Color(1, 0.35f, 0.3f), 0.7); Dot(x, y, r, "#ff6a55"); Dot(x, y, r * 0.93, "#ff8268"); foreach (var (a, b, c) in new[] { (-0.5, -0.45, 0.13), (0.56, -0.5, 0.1), (0.66, 0.1, 0.16), (-0.7, 0.2, 0.1) }) Dot(x + a * r, y + b * r, c * r, "#f56c58");
        for (int i = 0; i < 5; i++) { double w = 420 + i * 70, cx = (Rnd(i, 3) * 2400 + t * (12 + i * 5)) % (wide + 2 * w) - w, cy = 110 + i * 120; Round(cx, cy, w, 20, new Color(0.2f, 0.08f, 0.26f, 0.6f), 10); Round(cx + 90, cy - 15, w * 0.45, 22, new Color(0.2f, 0.08f, 0.26f, 0.6f), 10); }
        for (int i = -1; i * 330 < wide + 330; i++) // curved roofs, far and near
        {
            double a = i * 330 + 60 + turn * 0.5, h = 690 + (i * i * 37 + 40) % 90; Box(a + 60, h, 190, 400, "#2a1236"); Shape("#2a1236", 6, a, h + 8, a + 60, h - 26, a + 110, h - 74, a + 200, h - 74, a + 250, h - 26, a + 310, h + 8, a + 250, h + 18, a + 60, h + 18);
            for (int k = 0; k < 2; k++) Box(a + 96 + k * 76, h + 52, 34, 44, (i + k) % 3 == 0 ? "#ffcf7a" : "#3b1c48");
        }
        double ground = Math.Min(860, Him.y + 350 * Unit); Box(0, ground, wide, 1080 - ground, "#43204f"); Box(0, ground, wide, 7, "#6b3565"); /* never under his feet */ foreach (int d in new[] { -1, 1 }) for (int i = 0; i < (tall ? 2 : 4); i++) // bamboo
        {
            double bx = (d < 0 ? 0 : wide) - d * (26 + i * 74) + turn * (1.6 - i * 0.2), lean = d * (10 + i * 7) + Math.Sin(t * 0.7 + i) * 9, w = 25 - i * 3;
            for (int k = 0; k < 8; k++) { double y1 = 1090 - k * 150, y0 = y1 - 143, s = lean * k * 0.35, e = lean * (k + 1) * 0.35; Shape("#12081d", 4, bx + s - w / 2, y1, bx + s + w / 2, y1, bx + e + w / 2, y0, bx + e - w / 2, y0); if ((k + i) % 2 == 1) for (int l = 0; l < 3; l++) { double q = -d * (0.35 + l * 0.42), lx = bx + e, sway = Math.Sin(t * 1.4 + k + l) * 5; Shape("#12081d", 3, lx, y0, lx + Math.Cos(0.3 + l * 0.3) * 60 * -d + sway, y0 + 6 + l * 16, lx + Math.Cos(0.3 + l * 0.3) * 116 * -d + sway, y0 + 34 + l * 34, lx + Math.Cos(0.3 + l * 0.3) * 54 * -d, y0 + 22 + l * 20); } }
        }
        for (int i = 0; i < 16; i++) { double q = (t * (0.05 + Rnd(i, 5) * 0.05) + Rnd(i, 6)) % 1, px = (Rnd(i, 7) * wide + q * 500) % wide, py = -20 + q * 1120, a = t * 2 + i; pen.Ellipse((px + Math.Sin(a) * 26, py), 11, 5 + 3 * Math.Abs(Math.Sin(a)), a * 0.6); pen.Fill("#ffc2c8"); }
        Edge(new Color(0.06f, 0.02f, 0.12f), 0.45f);
    }

    static void Thunder()
    {
        Box(0, 0, wide, 1080, pen.Fade(0, 1080, "#141a46", "#3a4a9c", "#7f86cf")); pen.Glow((Him.x, Him.y + 80), 640, new Color(0.62f, 0.82f, 1), 0.5);
        for (int k = 0; k < 3; k++) for (int i = 0; i < 11; i++) { double r = 120 + Rnd(i, k) * 90, x = (Rnd(i, k + 4) * (wide + 500) + t * (16 + k * 12)) % (wide + 500) - 250; Dot(x, 10 + k * 62 - r * 0.1, r, k == 0 ? "#2f3a80" : k == 1 ? "#232c68" : "#1a2152"); }
        for (int i = 0; i < 4; i++) // one bolt after the other, each fades slowly: no flicker
        {
            double life = t / 1.9 + i * 0.25, q = life % 1; int seed = i + 10 * ((int)life % 50); double on = Math.Min(1, q * 14) * Math.Max(0, 1 - q * 1.5); if (on <= 0) continue;
            double x = (Rnd(seed, 1) < 0.5 ? 0.03 + Rnd(seed, 2) * 0.27 : 0.7 + Rnd(seed, 2) * 0.27) * wide, y = -30; var p = new System.Collections.Generic.List<V> { (x, y) }; pen.Glow((x, 420), 330, new Color(0.7f, 0.86f, 1), on * 0.5);
            for (int j = 0; j < 9; j++) { x += (Rnd(seed, 20 + j) - 0.5) * 150; y += 70 + Rnd(seed, 40 + j) * 60; p.Add((x, y)); }
            void Bolt(V[] all, double w) { pen.New(); for (int j = 0; j < all.Length; j++) { double z = w * (1 - j / (double)all.Length); pen.L((all[j].x - z, all[j].y)); } for (int j = all.Length - 1; j >= 0; j--) { double z = w * (1 - j / (double)all.Length); pen.L((all[j].x + z, all[j].y)); } pen.Z(); pen.Fill(new Color(1, 0.98f, 0.75f, (float)on)); }
            Bolt(p.ToArray(), 15); V m = p[4]; Bolt(new V[] { m, (m.x + 70, m.y + 60), (m.x + 90, m.y + 140), (m.x + 160, m.y + 210) }, 8);
        }
        for (int i = 0; i < 60; i++) { double d = Rnd(i, 60), len = 50 + d * 70, y = (t * (1100 + d * 700) + Rnd(i, 61) * 1300) % 1300 - 150, x = Rnd(i, 62) * (wide + 200) - y * 0.12; pen.M((x, y)).L((x - len * 0.12, y + len)); pen.Stroke(new Color(0.8f, 0.88f, 1, 0.4f), 2.5); }
        Box(0, 930, wide, 150, new Color(0.08f, 0.1f, 0.28f, 0.75f)); Edge(new Color(0.03f, 0.04f, 0.16f), 0.5f);
    }
}

// name -> how long it takes
public static class Moments
{
    public static readonly (string name, double sec)[] ALL = { ("focus lines", 1.7), ("impact", 0.2), ("cut in", 1.9), ("eye glint", 1.5), ("shout", 1.6), ("cat", Cat.SEC) }; // Alt + 1 to 6
    public static readonly string[] SHOUTS = { "shout bam", "shout doom", "shout what", "shout no" }; // to pick from; any short word works
    public static string Word(string what) => what.StartsWith("shout ") && what.Substring(6).Trim() is { Length: > 0 and <= 12 } w ? w.ToUpperInvariant() : null;
    public static readonly string[] SEALS = Array.ConvertAll(Blocky.CLANS, c => "clan " + c); public const double SEAL = 2.2;
    public static bool Known(string what) => Array.IndexOf(SEALS, what) >= 0 || what != "shout" && Array.Exists(ALL, m => m.name == what) || Word(what) != null;

    static double Rnd(double i, double k) { double x = Math.Sin(i * 91.7 + k * 47.3) * 43758.5453; return x - Math.Floor(x); }
    static double Clamp(double x) => Math.Max(0, Math.Min(1, x));
    static double Env(double t, double sec, double first, double last) => Math.Min(Clamp(t / first), Clamp((sec - t) / last)); // in and out
    static readonly Color DARK = new(0.06f, 0.03f, 0.08f);

    // All in picture pixels. face: his eyes; u: pixels in one of his units.
    public static void FocusLines(Pen pen, int w, int h, V face, double u, double t)
    {
        double on = Env(t, ALL[0].sec, 0.12, 0.18), step = Math.Floor(t * 12), far = w + h, rx = Math.Min(300 * u, w * 0.4), ry = 320 * u; if (on <= 0) return;
        foreach (bool ink in new[] { true, false })
        {
            pen.New();
            for (int i = ink ? 0 : 1; i < 104; i += ink ? 1 : 4)
            {
                double j = Rnd(i, step), a = (i + j * 0.8) / 104 * Math.PI * 2, near = (ink ? 0.95 + j * 0.45 : 1.1 + j * 0.5) + (1 - on) * 4, b = 0.004 + Rnd(i, step + 9) * (ink ? 0.034 : 0.013), c = Math.Cos(a), s = Math.Sin(a);
                pen.Move((face.x + c * rx * near, face.y + s * ry * near)).L((face.x + Math.Cos(a - b) * far, face.y + Math.Sin(a - b) * far)).L((face.x + Math.Cos(a + b) * far, face.y + Math.Sin(a + b) * far));
            }
            pen.Fill(ink ? DARK : Color.white);
        }
    }

    public static int Impact(double t) => t < 0.09 ? 2 : t < ALL[1].sec ? 1 : 0; // drawing 1: black and white swapped, drawing 2: black and white

    // The strip of the cut-in: corners and how far it has slid.
    public static (V[] at, double slide, double y) Strip(int w, int h, double t)
    {
        double y = h * 0.6, z = h * (w > h ? 0.15 : 0.085), tilt = Math.Min(w, h) * 0.055, came = 1 - Math.Pow(1 - Clamp(t / 0.22), 3), gone = Math.Pow(Clamp((t - ALL[2].sec + 0.22) / 0.22), 3);
        return (new V[] { (-60, y - z + tilt), (w + 60, y - z - tilt), (w + 60, y + z - tilt), (-60, y + z + tilt) }, (came - 1 + gone) * (w + 130), y);
    }
    public static void Behind(Pen pen, int w, int h, Color rgb, double t) // behind the eyes
    {
        Color c = new(rgb.r * 0.62f, rgb.g * 0.62f, rgb.b * 0.62f); pen.Rect(0, 0, w, h); pen.Fill(c);
        for (int i = 0; i < 70; i++) { double y = h * (0.4 + Rnd(i, 1) * 0.4), len = w * (0.2 + Rnd(i, 2) * 0.5), span = w + 2 * len, x = w + len - (t * w * (1.6 + Rnd(i, 3) * 2) + Rnd(i, 4) * span) % span, z = h * (0.002 + Rnd(i, 5) * 0.006); pen.M((x, y)).L((x + len * 0.25, y - z)).L((x + len, y)).L((x + len * 0.25, y + z)).Z(); pen.Fill(i % 3 == 0 ? Character.With(DARK, 0.6f) : new Color(1, 1, 1, 0.35f)); }
    }
    public static void CutIn(Pen pen, int w, int h, Texture close, double t)
    {
        var (p, dx, _) = Strip(w, h, t); V M(V q) => (q.x + dx, q.y); double line = Math.Min(w, h) * 0.013;
        pen.Cutout(close, M(p[0]), M(p[1]), M(p[2]), M(p[3]), (dx, 0));
        foreach (int i in new[] { 0, 3 }) { V a = M(p[i]), b = M(p[i == 0 ? 1 : 2]); double o = i == 0 ? -1 : 1; pen.M((a.x, a.y + o * line * 1.3)).L((b.x, b.y + o * line * 1.3)); pen.Stroke(DARK, line * 1.4); pen.M(a).L(b); pen.Stroke(Color.white, line); }
    }

    public static void Glint(Pen pen, int w, int h, V face, double tilt, double u, double t, bool dark)
    {
        double on = Env(t, ALL[3].sec, 0.15, 0.3), q = Clamp((t - 0.2) / 0.45), end = Clamp(1 - Math.Abs(t - 0.78) / 0.3);
        if (dark) { pen.Rect(0, 0, w, h); pen.Fill(new Color(0.02f, 0.01f, 0.06f, (float)(0.72 * on))); }
        pen.Save(); pen.Translate(face.x, face.y); pen.Rotate(tilt); pen.Scale(u, u);
        void Line(double x, double len, double z, Brush c) { pen.M((x - len, 0)).L((x, -z)).L((x + len, 0)).L((x, z)).Z(); pen.Fill(c); }
        if (q > 0 && q < 1) { double x = -150 + q * 200, k = Math.Sin(q * Math.PI); pen.Add = true; pen.Glow((x, 0), 130, new Color(0.7f, 0.88f, 1), k); pen.Add = false; Line(x, 260 * k, 7 * k, Color.white); }
        if (end > 0) { pen.Translate(56, -10); pen.Add = true; pen.Glow((0, 0), 170 * end, new Color(0.7f, 0.88f, 1), 0.9 * end); pen.Add = false; Line(0, 230 * end, 7 * end, Color.white); pen.Rotate(Math.PI / 2); Line(0, 130 * end, 7 * end, Color.white); pen.Rotate(Math.PI / 4); Line(0, 46 * end, 5, Color.white); pen.Rotate(Math.PI / 2); Line(0, 46 * end, 5, Color.white); }
        pen.Restore();
    }

    // A clan emblem stamped behind him, at the same place as a shout.
    public static void Seal(Pen pen, int w, int h, string clan, double hisX, double u, Color rgb, double t)
    {
        double on = Env(t, SEAL, 0.12, 0.2); if (on <= 0) return;
        bool over = h > w, left = hisX > w * 0.55; double body = 165 * u, room = over ? w : left ? hisX - body : w - hisX - body, r = Math.Min(h * (over ? 0.075 : 0.25), room * 0.42), cx = over ? w / 2.0 : left ? room / 2 : w - room / 2, cy = h * (over ? 0.085 : 0.36);
        pen.Save(); pen.Translate(cx, cy); double z = r * on * (1 + 0.6 * Math.Max(0, 1 - t / 0.16)); pen.Scale(z, z);
        pen.New(); for (int i = 0; i < 72; i++) { double a = i * Math.PI / 36, b = 1 + 0.035 * Math.Sin(i * 2.7) + 0.03 * Math.Sin(i * 7.1); pen.L((Math.Cos(a) * b, Math.Sin(a) * b)); } pen.Z(); pen.Fill(DARK);
        pen.Arc((0, 0), 0.9); pen.Fill("#fff6e6"); pen.Arc((0, 0), 0.83); pen.Fill(Blocky.DISC.TryGetValue(clan, out var disc) ? disc : rgb); pen.Scale(0.56, 0.56); Blocky.Emblem(pen, clan, "#fff6e6"); pen.Restore();
    }

    // A big word behind him: beside him in a wide picture, over his head in a tall one.
    public static void Shout(Pen pen, int w, int h, string word, double hisX, double u, Color rgb, double t)
    {
        double sec = ALL[4].sec, on = Env(t, sec, 0.1, 0.12); if (on <= 0) return;
        bool over = h > w, left = hisX > w * 0.55; double body = 165 * u, room = over ? w * 0.86 : left ? hisX - body : w - hisX - body;
        double cx = over ? w / 2.0 : left ? room / 2 : w - room / 2, cy = h * (over ? 0.08 : 0.36); pen.Loud = true;
        double size = Math.Min(h * (over ? 0.095 : 0.4), room * 0.64 / pen.Wide(word, 1)), wide = pen.Wide(word, size), step = Math.Floor(t * 10), pop = on * (1 + 0.35 * Math.Max(0, 1 - t / 0.2));
        pen.Save(); pen.Translate(cx, cy); pen.Rotate(left ? 0.1 : -0.1); pen.Scale(pop, pop);
        foreach (var (grow, c) in new (double, Color)[] { (1.1, DARK), (1, rgb) }) // a jagged burst
        {
            pen.New(); const int N = 40;
            for (int i = 0; i < N; i++) { double a = i * Math.PI * 2 / N, r = grow * (i % 2 == 0 ? 1.12 + Rnd(i, step) * 0.22 : 0.9); pen.L((Math.Cos(a) * (wide * 0.58 + size * 0.1) * r, Math.Sin(a) * size * 0.62 * r)); }
            pen.Z(); pen.Fill(c);
        }
        double x = -wide / 2, edge = size * 0.045;
        for (int i = 0; i < word.Length; i++)
        {
            string one = word[i].ToString(); double lw = pen.Wide(one, size), dy = (Rnd(i, step) - 0.5) * size * 0.05 + (i % 2 == 0 ? -1 : 1) * size * 0.025;
            for (int k = 0; k < 12; k++) pen.Text(one, x + Math.Cos(k * Math.PI / 6) * edge, size * 0.4 + dy + Math.Sin(k * Math.PI / 6) * edge, size, DARK);
            pen.Text(one, x, size * 0.4 + dy, size, Color.white); x += lw;
        }
        pen.Restore();
    }
}
