// Ninja things: hand signs, jutsu, throwing stars, masks, a headband, and the village signs from Naruto (redrawn as lines, fan art).
// Every jutsu is a pose (see POSES in Blocky.cs): quick hand signs first, then the technique.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

public partial class Blocky
{
    public static readonly string[] NINJA = { "hand signs", "kunai", "shuriken", "fireball", "lightning hand", "wind ball", "water wave", "clones", "log swap", "earth wall", "shadow bind", "ice spikes" }; // Ctrl + Shift + 1 to 9, the rest: buttons
    public static readonly string[] MASKS = { "ninja mask", "fox mask", "oni mask", "anbu mask", "black cat mask" };
    public static readonly string[] CLANS = { "leaf", "sand", "mist", "cloud", "stone", "sound" };
    public string Mask, Clan = "leaf"; public bool Headband; double maskK, bandK; string mask;
    const double CAST = 1.15; // the hand signs take this long
    string playing = ""; int castDir = 1; // the side a jutsu goes to
    bool Now_(string name) => playing == name && age < pose.sec;
    bool JutsuOn => age < pose.sec && Array.IndexOf(NINJA, playing) >= 2; // needs room at the sides
    bool Swapped => Now_("log swap") && age is > CAST and < 2.7;

    static (Arm L, Arm R) Sign(double q) => ((int)(q / 0.19) % 6) switch
    {
        0 => (A(-12, 178, "two", 0.06, true), A(12, 178, "two", -0.06, true)),
        1 => (A(-22, 186, "fist", 0.6, true), A(20, 176, "fist", -0.6, true)),
        2 => (A(-30, 178, "point", 0.5, true), A(30, 178, "point", -0.5, true)),
        3 => (A(-18, 188, "three", 0.35, true), A(14, 168, "two", -0.1, true)),
        4 => (A(-34, 170, "two", 1.45, true), A(16, 178, "two", 0, true)), // crossed
        _ => (A(-17, 180, "open", 0.22, true), A(17, 180, "open", -0.22, true)),
    };
    static (Arm, Arm) After(double q, Arm l, Arm r) => q < CAST ? Sign(q) : (l, r);
    static (char key, string name, Pose pose)[] JUTSU => new (char key, string name, Pose pose)[] // not a field: POSES needs it before the fields of this file are set
    {
        ('㈠', "hand signs", new Pose { eye = "flat", mouth = "line", brow = 0.5, zoom = 1.2, sec = 2.4, Hands = Sign }),
        ('㈡', "kunai", new Pose { eye = "angry", brow = 0.6, yaw = 0.3, lean = -0.15, roll = -0.06, zoom = 1.15, sec = 3, R = A(112, 150, "kunai", -0.75, true), L = A(-104, 190, "fist", 0.4, true) }),
        ('㈢', "shuriken", new Pose { eye = "angry", brow = 0.6, zoom = 1, sec = 2.4, Hands = q => q < 0.5 ? (A(-30, 190, "fist", 0.4, true), A(-46, 118, "stars", -0.7, true)) : (A(-110, 200, "fist", 0.2, true), A(190, 120, "open", 1.2, true)) }),
        ('㈣', "fireball", new Pose { eye = "angry", brow = 0.5, zoom = 1, sec = 4, Hands = q => After(q, null, A(66, 104, "two", -0.7, true)) }),
        ('㈤', "lightning hand", new Pose { eye = "angry", mark = "anger", brow = 0.9, zoom = 1.05, sec = 4, Hands = q => After(q, q < 2.7 ? A(96, 196, "fist", 0.9, true) : null, q < 2.7 ? A(166, 176, "open", 1.1, true) : new Arm { x = 190, y = 128, kind = "open", angle = 1.35, front = true, size = 1.35 }) }),
        ('㈥', "wind ball", new Pose { eye = "flat", brow = 0.5, smile = 0.3, zoom = 1.05, sec = 4, Hands = q => After(q, q < 2.6 ? A(92 + Math.Cos(q * 16) * 26, 84 + Math.Sin(q * 16) * 14, "open", 0.9, true) : null, q < 2.6 ? A(148, 168, "open", 0.35, true) : new Arm { x = 184, y = 140, kind = "open", angle = 1.2, front = true, size = 1.3 }) }),
        ('㈦', "water wave", new Pose { eye = "flat", brow = 0.6, zoom = 1, sec = 4.6, Hands = q => After(q, A(-166, 46, "open", -0.35, true), A(166, 46, "open", 0.35, true)) }),
        ('㈧', "clones", new Pose { eye = "flat", smile = 0.5, brow = 0.4, zoom = 1, sec = 5.2, Hands = q => q < 0.6 ? Sign(q) : (A(-34, 170, "two", 1.45, true), A(16, 178, "two", 0, true)) }),
        ('㈨', "log swap", new Pose { eye = "wink", smile = 0.8, zoom = 1, sec = 4.2, Hands = q => q < CAST ? Sign(q) : (null, q > 2.7 ? A(158, 40, "peace", 0.18, true) : null) }),
        ('㊀', "earth wall", new Pose { eye = "angry", brow = 0.7, zoom = 1, sec = 4.6, Hands = q => q < CAST ? Sign(q) : q < 1.4 ? (A(-116, 286, "fist", 0.2, true), A(116, 286, "fist", -0.2, true)) : (A(-150, 120, "fist", -0.2, true), A(150, 120, "fist", 0.2, true)) }),
        ('㊁', "shadow bind", new Pose { eye = "flat", smile = 0.4, brow = 0.7, zoom = 1, sec = 5, Hands = q => After(q, A(-24, 180, "fist", 0.6, true), q < 2.7 ? A(18, 172, "two", -0.1, true) : A(120, 150, "fist", 0.4, true)) }),
        ('㊂', "ice spikes", new Pose { eye = "angry", brow = 0.6, zoom = 1, sec = 4.4, Hands = q => After(q, A(-116, 200, "fist", 0.4, true), q < 1.4 ? A(112, 292, "open", 2.4, true) : A(150, 214, "open", 1.3, true)) }),
    };

    // What a jutsu does to the head: turned to its side, a deep breath, then blowing.
    (double yaw, double pitch, double blow) Casting()
    {
        if (age >= pose.sec) return default;
        if (Now_("fireball")) return age < CAST ? default : age < 1.6 ? (castDir * 0.25, -0.22, 0) : age < 3.5 ? (castDir * 0.62, 0.04, 1) : (castDir * 0.2, 0, 0);
        if ((Now_("lightning hand") || Now_("wind ball")) && age > CAST) return (castDir * 0.45, 0.04, 0);
        if (age > CAST && (Now_("ice spikes") || Now_("shadow bind"))) return (castDir * 0.4, 0.04, 0);
        return Now_("shuriken") ? (castDir * 0.5, 0, 0) : Now_("water wave") && age > CAST ? (0, -0.12, 0) : default;
    }
    (Arm L, Arm R) PoseHands(Pose p)
    {
        if (p.Hands == null) return (p.L, p.R);
        var (l, r) = p.Hands(age); if (castDir > 0) return (l, r);
        static Arm M(Arm a) => a == null ? null : new Arm { x = -a.x, y = a.y, angle = -a.angle, kind = a.kind, front = a.front, flip = a.flip, size = a.size };
        return (M(r), M(l));
    }

    // ---------- behind him: clones and the back of the wave ----------
    public void DrawBehind(Pen pen, Color rgb, double half) // half: half the picture, in his units
    {
        this.pen = pen; halfW = half; MoreBehind();
        if (Now_("water wave")) Water(half, false);
        if (!Now_("clones") || age < CAST) return;
        double gone = pose.sec - 0.25; double q = age - CAST; bool narrow = half < 400; // tall: room for two
        foreach (var (x, y, z) in narrow ? new[] { (-205.0, -26.0, 0.78), (205, -26, 0.78) } : new[] { (-460.0, -34.0, 0.76), (460, -34, 0.76), (-250, -14, 0.88), (250, -14, 0.88) })
        {
            pen.Save(); pen.Translate(x, y + 372 * (1 - z)); pen.Scale(z, z);
            if (q > 0.12 && age < gone) DrawAgain(pen, rgb);
            Puff(0, 110, 210, q); Puff(0, 110, 210, age - gone + 0.12);
            pen.Restore();
        }
    }

    // A cloud of smoke; q = seconds since it went off.
    void Puff(double x, double y, double size, double q)
    {
        if (q <= 0 || q > 0.75) return;
        double k = Math.Sqrt(q / 0.75), left = Math.Min(1, (0.75 - q) * 3);
        foreach (bool dark in new[] { true, false }) for (int i = 0; i < 11; i++) { double an = i * 2.4, r = size * (i == 0 ? 0 : 0.35 + 0.65 * k) * (0.6 + i * 37 % 40 / 100.0), b = size * (0.52 - 0.2 * k) * left; pen.Arc((x + Math.Cos(an) * r, y + Math.Sin(an) * r * 0.95 - k * 30 + (dark ? 12 : 0)), b); pen.Fill(dark ? "#b8adcc" : "#faf5ff"); }
    }

    // ---------- in front of him ----------
    void DrawJutsu(double t, Func<double, double, double, V> F)
    {
        double q = age - CAST; if (age >= pose.sec) return;
        MoreInFront(); var hand = castDir > 0 ? right : left; V at = (hand.x + lean * 30, hand.y);
        if (Now_("fireball") && age > 1.6) Fire(F(0, 74, 10), age - 1.6);
        if (Now_("hand signs") || pose.Hands != null && age < CAST && playing != "shuriken") { double k = 0.5 + 0.5 * Math.Sin(age / 0.19 * Math.PI * 2); pen.Glow((0, 160), 120, new Color(0.45f, 0.85f, 1), 0.25 + 0.3 * k); }
        if (Now_("lightning hand") && q > 0.15)
        {
            double k = Math.Min(1, q / 0.5) * (age > 2.7 ? 1.5 : 1) * Clamp((pose.sec - age) / 0.3); int step = (int)Math.Floor(clock * 15); V o = (at.x + castDir * 30, at.y - 8);
            pen.Add = true; pen.Glow(o, 230 * k, new Color(0.25f, 0.65f, 1), 0.9); pen.Glow(o, 90 * k, Color.white, 0.9); pen.Add = false;
            for (int i = 0; i < 11; i++) { double v = Math.Sin(i * 57.3 + step * 31.7) * 24634.6, r = v - Math.Floor(v), a = i * 0.571 + r * 0.6, l = (70 + r * 150) * k; Zap(o, (o.x + Math.Cos(a) * l, o.y + Math.Sin(a) * l), i + step * 20, 20 * k, 5 * k); }
        }
        if (Now_("wind ball") && q > 0.1)
        {
            double r = Math.Min(1, q / 1.1) * (age > 2.6 ? 92 : 56) * Clamp((pose.sec - age) / 0.25); V o = age > 2.6 ? (at.x + castDir * 62, at.y - 10) : (at.x + castDir * 14, at.y - 42 - r);
            pen.Glow(o, r * 2.5, new Color(0.35f, 0.8f, 1), 0.7); pen.Arc(o, r); pen.Fill("#3aa9ee"); pen.Arc(o, r * 0.8); pen.Fill("#6fd0ff");
            for (int i = 0; i < 6; i++) { double turn = t * (7 + i) + i * 1.05, rx = r * (0.94 - i * 0.07); pen.New(); for (int j = 0; j <= 12; j++) { double a = j / 12.0 * 2.5, x = Math.Cos(a) * rx, y = Math.Sin(a) * rx * (0.35 + i % 3 * 0.22); pen.L((o.x + x * Math.Cos(turn) - y * Math.Sin(turn), o.y + x * Math.Sin(turn) + y * Math.Cos(turn))); } pen.Stroke(new Color(1, 1, 1, 0.85f), 3 + i % 2 * 2); }
            pen.Arc(o, r * 0.24); pen.Fill("#ffffff");
        }
        if (Now_("shuriken") && age > 0.55) for (int i = 0; i < 3; i++)
        {
            double f = age - 0.55 - i * 0.13; if (f <= 0) continue; double x = castDir * (150 + f * 1500), y = 90 + (i - 1) * 46 * (1 + f * 2) - f * 30, r = 34 + f * 46;
            pen.M((x - castDir * 40, y - 7)).L((x - castDir * (90 + f * 420), y)).L((x - castDir * 40, y + 7)).Z(); pen.Fill(new Color(1, 1, 1, 0.55f)); Shuriken(x, y, r, clock * 26 + i);
        }
        if (Now_("water wave")) Water(1400, true);
        
        if (Now_("log swap")) { Puff(0, 70, 300, q); Puff(0, 70, 300, age - 2.58); }
    }

    void Shuriken(double x, double y, double r, double turn)
    {
        V P(double a, double k) => (x + Math.Cos(turn + a) * r * k, y + Math.Sin(turn + a) * r * k);
        for (int i = 0; i < 4; i++) { double a = i * Math.PI / 2; Fill(new[] { P(a - 0.78, 0.36), P(a, 1), P(a + 0.78, 0.36), P(0, 0) }, "#454a5c", 1); Fill(new[] { P(a, 1), P(a + 0.78, 0.36), P(0, 0) }, "#8c94aa", 1); }
        pen.Arc((x, y), r * 0.17); pen.Fill(WHITE); pen.Arc((x, y), r * 0.11); pen.Fill(INK);
    }

    void Fire(V from, double q) // a stream that grows into a wall of fire
    {
        const double RUN = 1.15; const int N = 26; pen.Glow((from.x + castDir * 330, from.y), 420 * Math.Min(1, q), new Color(1, 0.45f, 0.1f), 0.55 * Clamp((2.3 - q) / 0.4));
        for (int k = 0; k < 4; k++)
        {
            pen.New();
            for (int i = 0; i < N; i++)
            {
                double p = (q / RUN + (double)i / N) % 1, born = q - p * RUN; if (born is < 0 or > 1.55) continue;
                if (k == 3 && p > 0.4) continue; double x = from.x + castDir * (14 + p * 760), y = from.y + Math.Sin(i * 2.4) * p * 88 - p * p * 60, r = (13 + Math.Pow(p, 0.75) * 165) * (1 - k * (k == 3 ? 0.17 : 0.23)) * (k == 3 ? 1.1 - p * 2.4 : 1), turn = clock * 5 + i;
                for (int j = 0; j < 14; j++) { double a = j * Math.PI / 7, z = r * (j % 2 == 0 ? 1.12 : 0.84); V e = (x + Math.Cos(a + Math.Sin(turn) * 0.4) * z - castDir * k * 5, y + Math.Sin(a + Math.Sin(turn) * 0.4) * z * 0.92); if (j == 0) pen.Move(e); else pen.L(e); }
                pen.Z();
            }
            pen.Fill(FIRE[k]);
        }
    }

    void Water(double half, bool near)
    {
        double q = age - CAST; if (q <= 0) return;
        double rise = Clamp(q / 0.7) * Clamp((pose.sec - age) / 0.5); rise = rise * rise * (3 - 2 * rise);
        foreach (int layer in near ? new[] { 2 } : new[] { 0, 1 })
        {
            double foot = 700, top = layer == 0 ? -40 : layer == 1 ? 90 : 268, y0 = Mix(foot, top, rise), each = layer == 2 ? 250 : 330, run = q * (260 + layer * 90) * castDir + layer * 130;
            Brush c = layer == 0 ? "#1f5fb8" : layer == 1 ? "#2f86d8" : "#4fb0ee"; double size = layer == 2 ? 0.62 : 1;
            for (double x = -half - each * 2 + ((run % each) + each) % each; x < half + each * 2; x += each) // crests that curl over
            {
                pen.Save(); pen.Translate(x, y0); pen.Scale(castDir * size, size);
                void Crest() => pen.M((-330, 900)).L((-330, 60)).C((-210, 60), (-150, -92), (10, -96)).C((92, -98), (146, -40), (128, 26)).C((104, -20), (62, -26), (40, 8)).C((20, 44), (60, 78), (260, 74)).L((330, 900)).Z();
                pen.Ellipse((112, 34), 96, 72); pen.Fill(layer == 0 ? "#174a94" : layer == 1 ? "#1f66b0" : "#3390d0"); // the dark inside of the curl
                Crest(); pen.Fill(c);
                pen.M((-250, 44)).C((-170, 20), (-120, -70), (10, -76)).C((70, -78), (106, -50), (116, -22)); pen.Stroke("#f4fbff", 17);
                for (int i = 0; i < 6; i++) { double a = i * 0.5; pen.Arc((60 + Math.Cos(a) * 74, -26 - Math.Sin(a) * 66 + Math.Sin(clock * 9 + i) * 5), 15 - i % 3 * 4); pen.Fill("#f4fbff"); }
                pen.M((-190, 110)).C((-120, 60), (-60, 10), (-6, -20)); pen.Stroke(layer == 2 ? "#a5dcfb" : "#6fb9ee", 9);
                pen.Restore();
            }
        }
    }

    void DrawLog()
    {
        double q = age - CAST, tilt = q < 0.35 ? 0 : 0.16 * Math.Sin((q - 0.35) * 11) * Math.Exp(-(q - 0.35) * 3); // it wobbles, then stands
        pen.Save(); pen.Translate(0, 372); pen.Rotate(tilt); pen.Translate(0, -372);
        Fill(Pts(-78, 40, 78, 40, 74, 370, -74, 370), "#8a5a3c", 12); Fill(Pts(26, 40, 78, 40, 74, 370, 34, 370), "#6d4430", 8);
        for (int i = 0; i < 6; i++) { double x = -58 + i * 22, y = 90 + i * 67 % 130; Fill(Pts(x, y, x + 5, y, x + 5, y + 70, x, y + 70), "#5c3826", 2); }
        pen.Ellipse((0, 42), 78, 30); pen.Fill("#e2b887"); pen.Ellipse((0, 42), 55, 20); pen.Stroke("#b98555", 5); pen.Ellipse((0, 42), 28, 10); pen.Stroke("#b98555", 5);
        Fill(Pts(74, 150, 118, 116, 132, 132, 78, 186), "#6d4430", 5); Fill(Pts(116, 118, 150, 96, 160, 122, 132, 136), "#5fae6b", 9);
        Fill(Pts(-40, 210, 40, 206, 40, 262, -40, 266), WHITE, 2); pen.Save(); pen.Translate(0, 236); pen.Scale(22, 22); Emblem(pen, Clan, INK); pen.Restore(); // a paper seal
        pen.Restore();
    }

    // ---------- worn ----------
    void UpdateWorn() { bandK = Math.Max(0, Spring("band", Headband ? 1 : 0, 200, 18)); if (Mask != null) mask = Mask; maskK = Math.Max(0, Spring("mask", Mask != null ? 1 : 0, 220, 20)); }

    void BandTails(Func<double, double, double, double, V, V> H, V swing) // the knot's two ends, behind the head
    {
        if (bandK < 0.05) return;
        foreach (int i in new[] { 0, 1 })
        {
            V P(double q, double w) { double wave = Math.Sin(clock * 3.2 + q * 4 + i) * 13 * q; return H(118 + q * (92 - i * 26), -72 + q * (58 + i * 44) + wave + w, -20, q * 0.8, swing); }
            Fill(new[] { P(0, -12), P(0.5, -13), P(1, -15), P(0.92, 0), P(1, 14), P(0.5, 12), P(0, 10) }, Costume.EndsWith("black") ? (i == 0 ? "#121214" : "#232327") : i == 0 ? "#202b52" : "#2c3b6e", 3);
        }
    }
    void DrawBand(Func<double, double, double, double, V, V> H)
    {
        if (bandK < 0.02) return;
        double up = (1 - bandK) * -120; V[] P(double z, params double[] n) => Pts(n).Select(q => H(q.x, q.y + up, z * (1 - q.x / 150 * (q.x / 150)), 0, default)).ToArray();
        Fill(P(44, -146, -88, -90, -100, 0, -104, 90, -100, 146, -88, 144, -54, 90, -64, 0, -68, -90, -64, -144, -54), Costume.EndsWith("black") ? "#232327" : "#2c3b6e", 6); Fill(P(44, 62, -103, 90, -100, 146, -88, 144, -54, 90, -64, 62, -66), Costume.EndsWith("black") ? "#151517" : "#202b52", 5);
        Fill(P(50, -62, -108, 62, -108, 66, -102, 66, -66, 62, -60, -62, -60, -66, -66, -66, -102), "#6d7690", 5); Fill(P(52, -60, -105, 60, -105, 62, -69, -62, -67), "#c9d1e2", 4); Fill(P(53, -50, -104, -24, -104, -40, -68, -60, -68), "#eef3fb", 2);
        foreach (int d in new[] { -1, 1 }) { pen.Arc(H(d * 54, -86 + up, 46, 0, default), 3.6); pen.Fill("#6d7690"); }
        V o = H(0, -86 + up, 52, 0, default); pen.Save(); pen.Translate(o.x, o.y); pen.Rotate(roll); pen.Scale(16, 16); Emblem(pen, Clan, "#2a3046"); pen.Restore();
    }

    void DrawMask(Func<double, double, double, V> F, Func<double, double, double, double, V, V> H, bool ears) // ears and horns come through the hair
    {
        if (maskK < 0.03 || ears && (mask is "ninja mask" or "anbu mask")) return; // no ears on these
        double drop = (1 - maskK) * (mask == "ninja mask" ? 60 : -160), jd = open * 12; V[] P(double z, params double[] n) => Pts(n).Select(q => F(q.x, q.y + drop, z)).ToArray();
        pen.Save(); pen.Alpha = Clamp(maskK * 1.6);
        if (mask == "ninja mask")
        {
            Fill(P(8, -110, 6, -70, 18, -26, 12, 0, 2, 26, 12, 70, 18, 110, 6, 104, 84 + jd * 0.6, 64, 124 + jd, 18, 136 + jd, -18, 136 + jd, -64, 124 + jd, -104, 84 + jd * 0.6), "#26335f", 9);
            Fill(P(8, 40, 15, 70, 18, 110, 6, 104, 84 + jd * 0.6, 64, 124 + jd, 30, 132 + jd, 62, 74), "#1b2548", 6);
            foreach (double y in new[] { 44.0, 70, 96 }) Fill(P(10, -92 + (y - 44) * 0.4, y, -30, y + 13, 22, y + 11, -30, y + 19), "#1b2548", 2);
        }
        else
        {
            bool night = mask == "black cat mask", cat = night || mask == "anbu mask", fox = cat || mask == "fox mask"; Brush face = night ? "#26262a" : fox ? "#fbf4ea" : "#c9202c", side = night ? "#18181b" : fox ? "#ddd0c6" : "#8d1420", paint = fox ? "#d8283a" : "#ffd166";
            if (ears) {
            if (cat) foreach (int d in new[] { -1, 1 }) { V[] E(params double[] n) => Pts(n).Select(q => H(d * q.x, q.y + drop, 30, 0, default)).ToArray(); Fill(E(24, -112, 40, -150, 104, -196, 134, -132, 130, -84), d > 0 ? side : face, 10); Fill(E(56, -122, 64, -146, 100, -172, 116, -130, 112, -104), paint, 6); }
            else if (fox) foreach (int d in new[] { -1, 1 }) { V[] E(params double[] n) => Pts(n).Select(q => H(d * q.x, q.y + drop, 30, 0, default)).ToArray(); Fill(E(30, -126, 78, -236, 126, -92), d > 0 ? side : face, 6); Fill(E(56, -128, 80, -200, 106, -104), paint, 4); }
            else foreach (int d in new[] { -1, 1 }) { V[] E(params double[] n) => Pts(n).Select(q => H(d * q.x, q.y + drop, 34, 0, default)).ToArray(); Fill(E(40, -96, 78, -112, 112, -150, 116, -204, 134, -150, 118, -96, 84, -68), "#f2dfb4", 5); Fill(E(112, -150, 116, -204, 134, -150, 118, -96, 104, -84), "#cfae74", 4); }
            pen.Restore(); return; }
            Fill(P(16, -108, -70, -60, -102, 0, -108, 60, -102, 108, -70, 108, 0, 88, 56, fox ? 34 : 70, fox ? 104 : 118, fox ? 0 : 20, fox ? 122 : 128, fox ? 0 : -20, fox ? 122 : 128, fox ? -34 : -70, fox ? 104 : 118, -88, 56, -108, 0), face, 12);
            Fill(P(16, 62, -101, 108, -70, 108, 0, 88, 56, fox ? 34 : 70, fox ? 104 : 118, fox ? 6 : 26, fox ? 119 : 126, 44, 60, 74, 10), side, 8);
            foreach (int d in new[] { -1, 1 })
            {
                if (night) Fill(P(19, d * 9, 9, d * 38, -28, d * 93, -42, d * 86, 2, d * 45, 22), paint, 5);
                Fill(P(20, d * 16, 4, d * 40, -20, d * 84, -34, d * 78, -4, d * 44, 14), INK, 5); V e = F(d * 50 + gx * 8, -9 + gy * 5 + drop, 21); double lid = d < 0 ? blinkR : blinkL; if (lid < 0.7) { pen.Ellipse(e, 9, 8 * (1 - lid)); pen.Fill(fox ? "#ffd23f" : "#fff3c4"); }
                Fill(P(21, d * 20, -34, d * 50, -54, d * 92, -62, d * 56, -42), paint, 3);
                if (fox) for (int i = 0; i < 3; i++) Fill(P(20, d * 52, 34 + i * 13, d * (92 - i * 7), 26 + i * 17, d * 54, 40 + i * 13), paint, 2);
                else { Fill(P(21, d * 30, 84, d * 44, 84, d * 38, 52), "#fff6df", 2); Fill(P(20, d * 62, 22, d * 92, 14, d * 82, 40), side, 4); }
            }
            if (fox) { Fill(P(24, -12, 72, 12, 72, 0, 88), INK, 4); if (!cat) Fill(P(22, 0, -98, 13, -76, 0, -54, -13, -76), paint, 2); else foreach (double x in new[] { -22.0, 0, 22 }) Fill(P(22, x - 5, -98, x + 5, -98, x * 0.8, x == 0 ? -58 : -68), paint, 1); }
            else { Fill(P(20, -56, 78, 56, 78, 46, 102, -46, 102), INK, 6); for (int i = 0; i < 5; i++) Fill(P(21, -36 + i * 15, 80, -23 + i * 15, 80, -24 + i * 15, 93, -35 + i * 15, 93), "#fff6df", 2); foreach (int d in new[] { -1, 1 }) Fill(P(23, d * 34, 98, d * 50, 98, d * 45, 62), "#fff6df", 2); Fill(P(25, -16, 28, 0, 12, 16, 28, 10, 40, -10, 40), side, 5); }
        }
        pen.Restore();
    }

    // The signs of six villages from Naruto, about 1 unit in each direction.
    public static readonly Dictionary<string, Color> DISC = new() { ["leaf"] = Hex(0x2f7d4f), ["sand"] = Hex(0xb98a45), ["mist"] = Hex(0x3f7fa8), ["cloud"] = Hex(0xc79a1e), ["stone"] = Hex(0x7d5a43), ["sound"] = Hex(0x6b4a9c) };
    static Color Hex(int c) => new((c >> 16) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f);
    public static void Emblem(Pen pen, string clan, Brush ink)
    {
        const double W = 0.15; void Line(double w, params double[] n) { pen.New(); for (int i = 0; i < n.Length; i += 2) pen.L((n[i], n[i + 1])); pen.Stroke(ink, w); }
        void Turn(double x, double y, double from, params double[] r) { for (int i = 0; i <= (r.Length - 1) * 12; i++) { int k = Math.Min(i / 12, r.Length - 2); double q = i / 12.0 - k, a = from - i * Math.PI / 24, z = r[k] + (r[k + 1] - r[k]) * q; pen.L((x + Math.Cos(a) * z, y + Math.Sin(a) * z)); } } // a spiral: one radius each quarter turn
        if (clan == "sand") { pen.M((-0.5, -1)).L((0.5, -1)).L((0.5, -0.76)).L((-0.5, -0.76)).Z(); pen.Stroke(ink, W); pen.M((-0.5, -0.52)).L((0.5, -0.52)).C((0.52, -0.1), (0.2, -0.05), (0.2, 0.16)).C((0.2, 0.36), (0.52, 0.4), (0.5, 1)).L((-0.5, 1)).C((-0.52, 0.4), (-0.2, 0.36), (-0.2, 0.16)).C((-0.2, -0.05), (-0.52, -0.1), (-0.5, -0.52)).Z(); pen.Stroke(ink, W); }
        else if (clan == "mist") foreach (var (x, y) in new[] { (-0.2, -0.52), (0.64, -0.52), (-0.64, 0.52), (0.2, 0.52) }) { pen.M((x + 0.34, y - 0.42)).C((x - 0.12, y - 0.36), (x + 0.12, y + 0.36), (x - 0.34, y + 0.42)); pen.Stroke(ink, W); }
        else if (clan == "cloud")
        {
            pen.M((-0.8, -0.56)).L((-0.6, -0.56)).C((-0.32, -0.56), (-0.32, -0.12), (-0.6, -0.12)).L((-0.8, -0.12)).C((-1.08, -0.12), (-1.08, -0.56), (-0.8, -0.56)).Z(); pen.Stroke(ink, 0.13);
            pen.M((0.06, -0.56)).L((0.8, -0.56)).C((1.1, -0.56), (1.1, -0.08), (0.8, -0.08)).L((0.58, -0.08)).C((0.44, -0.08), (0.44, 0.12), (0.58, 0.12)).C((0.88, 0.12), (0.88, 0.6), (0.58, 0.6)).L((-0.4, 0.6)).C((-0.7, 0.6), (-0.7, 0.12), (-0.4, 0.12)).L((-0.02, 0.12)).C((0.12, 0.12), (0.12, -0.08), (0, -0.08)).C((-0.24, -0.1), (-0.24, -0.56), (0.06, -0.56)).Z(); pen.Stroke(ink, 0.13);
        }
        else if (clan == "stone") { Line(W, -0.12, 0.66, -1, 0.66, -0.76, -0.05, -0.84, -0.62, 0.3, -0.66, 0.42, -0.24); pen.M((-0.12, 0.66)).L((0, -0.05)).L((0.42, -0.24)).L((0.84, -0.05)).L((1, 0.66)).Z(); pen.Stroke(ink, W); }
        else if (clan == "sound") { pen.Ellipse((-0.24, 0.68), 0.38, 0.27, -0.35); pen.Fill(ink); Line(W, 0.08, 0.6, 0.08, -0.95); pen.M((0.02, -1)).L((0.14, -1)).C((0.2, -0.5), (0.8, -0.4), (0.46, 0.3)).C((0.56, -0.2), (0.24, -0.3), (0.02, -0.4)).Z(); pen.Fill(ink); }
        else // leaf
        {
            pen.New(); pen.L((0.98, -0.88)); pen.L((0.7, -0.58)); pen.L((0.55, -0.6)); pen.L((0.4, -0.67)); Turn(0.2, 0.1, -Math.PI / 2, 0.8, 0.73, 0.7, 0.66, 0.44, 0.36, 0.32, 0.22, 0.1); pen.Stroke(ink, 0.13);
            Line(0.13, -0.3, -0.42, -0.98, 0.8, 0.22, 0.8);
        }
    }
}
