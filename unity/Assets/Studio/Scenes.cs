// Places behind the character. Flat shapes like blocky himself, middle tones so his dark hair and jacket stand out.
// Units: the picture is 1080 high, "wide" across (1920 wide video, 608 tall video). He stands in the middle, his shoes at about 880 to 1000.
// Your own: write a method, add its name to NAMES and to the switch in Draw, and to Resources/AI Guide.md.
using System;
using UnityEngine;

public static partial class Scenes // the anime ones are in Anime.cs
{
    public static readonly string[] NAMES = { "room", "bedroom", "studio", "puppet stage", "speed lines", "power up", "dark aura", "sparkle dream", "sun rays", "comic dots", "waves", "red moon", "thunder" };
    const double FLOOR = 770;

    static Pen pen; static double wide, mid, t, turn; static bool tall; static Color accent;

    public const double NAP = 18; public static double Nap = -1; // the cat on his bed: seconds since it came, below 0 = not there

    // off: pixels to the side, while it slides in
    public static void Draw(Pen to, string name, int w, int h, Color rgb, double time, double yaw, double off)
    {
        if (name == "room") { Blocky.Room(to, w, h, rgb, time, yaw, off); return; }
        double k = h / 1080.0; pen = to; wide = w / k; mid = wide / 2; tall = wide < 1080; t = time; turn = -yaw * 26; accent = rgb;
        pen.SetTransform(k, off, 0);
        if (name is "bedroom" or "studio" or "puppet stage") turn = 0; // real rooms stand still when he turns his head
        switch (name) { case "bedroom": Bedroom(); break; case "studio": Studio(); break; case "puppet stage": PuppetStage(); break; case "speed lines": SpeedLines(); break; case "power up": PowerUp(); break; case "dark aura": DarkAura(); break; case "sparkle dream": SparkleDream(); break; case "sun rays": SunRays(); break; case "comic dots": ComicDots(); break; case "waves": Waves(); break; case "red moon": RedMoon(); break; case "thunder": Thunder(); break; }
    }

    static void Box(double x, double y, double w, double h, Brush c) { pen.Rect(x, y, w, h); pen.Fill(c); }
    static void Shape(Brush c, double r, params double[] n) { var p = new V[n.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = (n[i * 2], n[i * 2 + 1]); pen.Soft(p, r); pen.Fill(c); }
    static void Round(double x, double y, double w, double h, Brush c, double r = 8) => Shape(c, r, x, y, x + w, y, x + w, y + h, x, y + h);
    static void Dot(double x, double y, double r, Brush c) { pen.Arc((x, y), r); pen.Fill(c); }
    static void Floor(Brush c, Brush line) // boards that run towards the viewer
    {
        Box(0, FLOOR, wide, 1080 - FLOOR, c);
        for (int i = -12; i <= 12; i++) { pen.M((mid + i * 95, FLOOR)).L((mid + i * 190, 1080)); pen.Stroke(line, 3); }
    }
    static void Edge(Color dark, float strong) => pen.Radial((mid, 540), 380, 1200, Character.With(dark, 0), Character.With(dark, strong * 0.2f), Character.With(dark, strong)); // darker to the corners
    static Color Lit(double k) => new(accent.r * (float)k, accent.g * (float)k, accent.b * (float)k);

    // ---------- a small cardboard stage, out of focus: for the paper puppet ----------
    static void PuppetStage()
    {
        double Rnd(int i) { double v = Math.Sin(i * 127.1 + 4.2) * 43758.5453; return v - Math.Floor(v); }
        Box(0, 0, wide, 1080, "#14070b"); pen.Radial((mid, 440), 30, Math.Max(wide, 1080) * 0.72, Lit(0.72), Lit(0.34), Lit(0.07));
        for (int l = 0; l < 2; l++)
        {
            for (int soft = 0; soft < 6; soft++) // drawn a few times, a bit larger each time: a soft edge
            {
                double g = 15 - soft * 6; int n = l * 60; pen.M((-80, 1100));
                for (double x = -80; x < wide + 120;) { double y = (l == 1 ? 770 : 600) - Rnd(n) * 150 * (1 + Math.Abs(x - mid) / wide * 2.2) - g, w = 60 + Rnd(n + 200) * 110; pen.L((x - g, y)).L((x + w + g, y + Rnd(n + 400) * 16)); x += w; n++; }
                pen.L((wide + 160, 1100)).Z(); pen.Fill(Character.With(Lit(l == 1 ? 0.1 : 0.22), soft == 5 ? 1 : 0.3));
            }
            for (int i = 0; i < 24; i++) pen.Glow((Rnd(i + 600 + l * 50) * wide, (l == 1 ? 760 : 560) + Rnd(i + 800 + l * 50) * 230), 17, Color.Lerp(accent, new Color(1, 0.7f, 0.36f), 0.35f + l * 0.4f), (0.25 + Rnd(i + 900) * 0.4) * (0.85 + 0.15 * Math.Sin(t * (0.6 + Rnd(i)) + i)));
        }
        for (int i = 0; i < 20; i++) { double x = Rnd(i + 1000) * wide + Math.Sin(t * 0.16 + i) * 14, y = Rnd(i + 1100) * 860 + Math.Cos(t * 0.13 + i * 2) * 12; Dot(x, y, 16 + Rnd(i + 1200) * 52, Character.With(Color.Lerp(accent, new Color(1, 0.6f, 0.4f), (float)Rnd(i + 1300)), 0.05 + Rnd(i + 1400) * 0.1)); }
        Edge(new Color(0.03f, 0, 0.01f), 0.62f);
    }

    // ---------- his room at night: window, posters, a corner desk with his PC, a mattress on the floor ----------
    static void Bedroom()
    {
        const string BLACK = "#1c1a24", DARK = "#2a2733", GREY = "#4b4757"; Brush red = Lit(0.78), deep = Lit(0.5);
        Box(0, 0, wide, FLOOR, pen.Fade(0, FLOOR, "#5b5567", "#6f6678")); Box(0, FLOOR - 200, wide, 200, "#4a4455"); Box(0, FLOOR - 206, wide, 7, "#3a3544"); // wall, darker below
        for (double p = 80; p < wide; p += 160) Box(p, FLOOR - 199, 4, 183, "#3f3a4a");
        Floor("#4a3c46", "#3d3039"); Box(0, FLOOR - 16, wide, 18, "#322d3b");
        pen.Ellipse((mid, tall ? 900 : 960), tall ? 270 : 440, 58); pen.Fill(deep); pen.Ellipse((mid, tall ? 900 : 960), tall ? 250 : 412, 48); pen.Fill(DARK); pen.Ellipse((mid, tall ? 900 : 960), tall ? 232 : 384, 40); pen.Fill("#35313f");

        // window with a moon
        double s = tall ? 0.72 : 1, x = (tall ? 36 : 180) + turn * 0.5, y = tall ? 60 : 110, w = 300 * s, h = 330 * s; pen.Glow((x + w / 2, y + h / 2), 330 * s, new Color(0.6f, 0.65f, 0.95f), 0.22);
        Round(x - 14, y - 14, w + 28, h + 28, BLACK); Box(x, y, w, h, pen.Fade(y, y + h, "#141a38", "#39406e"));
        Dot(x + w * 0.68, y + h * 0.28, 38 * s, "#f3ead6"); Dot(x + w * 0.62, y + h * 0.25, 32 * s, "#1b2144");
        for (int i = 0; i < 9; i++) { double a = 0.5 + 0.5 * Math.Sin(t * (1 + i % 3 * 0.6) + i * 2); Dot(x + w * (0.08 + i * 37 % 84 / 100.0), y + h * (0.1 + i * 53 % 74 / 100.0), (1.6 + a * 2) * s, "#fff7dc"); }
        Box(x + w / 2 - 5, y, 10, h, BLACK); Box(x, y + h * 0.55, w, 10, BLACK); Round(x - 26, y + h + 10, w + 52, 20, DARK, 5);

        // shelf with books
        double z = tall ? 0.72 : 1, u = (tall ? wide - 262 : wide - 430) + turn * 0.7, v = tall ? 150 : 210; string[] books = { "#d6d0da", BLACK, "#a3283a", GREY, "#d43a4c", BLACK, "#8b8496", "#a3283a", DARK };
        Round(u, v, 330 * z, 16 * z, BLACK, 4); double at = u + 14 * z;
        for (int i = 0; i < 9; i++) { double bw = (20 + i * 7 % 12) * z, bh = (78 + i * 31 % 40) * z; Round(at, v - bh, bw, bh, books[i], 3); Box(at, v - bh * 0.8, bw, 5 * z, i % 2 == 0 ? new Color(0, 0, 0, 0.25f) : new Color(1, 1, 1, 0.25f)); at += bw + 3 * z; }
        Dot(u + 288 * z, v - 24 * z, 24 * z, red); Dot(u + 281 * z, v - 31 * z, 6 * z, new Color(1, 1, 1, 0.5f)); // a red ball

        if (!tall)
        {
            // two posters
            double p = wide - 660 + turn * 0.6; Round(p, 90, 160, 220, BLACK, 4); Box(p + 9, 99, 142, 202, "#d8d0d2"); Dot(p + 80, 178, 48, red); Shape(BLACK, 2, p + 9, 301, p + 9, 250, p + 50, 206, p + 84, 246, p + 112, 220, p + 151, 262, p + 151, 301);
            double b2 = wide - 420 + turn * 0.6; // the small one hides behind the screens a little
            Round(b2, 262, 110, 110, BLACK, 4); Box(b2 + 8, 270, 94, 94, deep); Shape("#f0e6e6", 3, b2 + 60, 280, b2 + 34, 322, b2 + 52, 322, b2 + 44, 354, b2 + 76, 310, b2 + 57, 310);

            // mattress on the floor: black sheets, red blanket
            double m = 36 + turn; pen.Ellipse((m + 250, 912), 330, 24); pen.Fill(new Color(0, 0, 0, 0.3f));
            Shape("#8d8794", 12, m - 120, 832, m + 540, 832, m + 540, 908, m - 120, 908); Shape("#25222d", 14, m - 120, 780, m + 482, 780, m + 542, 850, m + 542, 884, m - 120, 884); Shape("#312d3a", 14, m - 120, 776, m + 478, 776, m + 538, 846, m - 120, 846);
            Shape("#17151c", 24, m + 20, 730, m + 168, 722, m + 186, 790, m + 26, 802); Shape("#2a2631", 20, m + 32, 736, m + 156, 730, m + 168, 772, m + 40, 782); // pillow
            Shape(deep, 20, m + 214, 762, m + 480, 756, m + 562, 848, m + 562, 898, m + 470, 906, m + 380, 894, m + 300, 908, m + 232, 896); Shape(red, 22, m + 206, 754, m + 330, 744, m + 478, 752, m + 554, 842, m + 440, 856, m + 330, 846, m + 226, 858); // blanket
            Shape(Lit(0.92), 9, m + 204, 756, m + 252, 748, m + 276, 850, m + 226, 858); foreach (double f in new[] { 320.0, 398, 462 }) { pen.M((m + f, 762)).C((m + f + 26, 790), (m + f + 8, 816), (m + f + 44, 842)); pen.Stroke(deep, 6); }

            if (Nap >= 0) Cat.Visit(pen, Nap, NAP, -110 + turn, 400 + turn, 818, 0.42, true);

            // L-shaped desk: along the wall, then towards the viewer
            double d = wide - 610 + turn, on = 0.85 + 0.15 * Math.Sin(t * 1.4); pen.Glow((d + 260, 470), 420, new Color(1, 0.3f, 0.35f), 0.3 * on); pen.Glow((d + 230, 500), 300, new Color(0.55f, 0.75f, 1), 0.22);
            Box(d + 14, 640, 16, 176, BLACK); Box(d + 26, 640, 420, 60, "#26232e");
            Shape(BLACK, 5, d + 384, 636, wide + 60, 636, wide + 60, 1010, d + 300, 1010, d + 300, 884); Shape("#25222d", 3, d + 312, 896, d + 440, 896, d + 440, 1004, d + 312, 1004); foreach (double f in new[] { 932.0, 968 }) Box(d + 312, f, 128, 5, BLACK); // the near part, with drawers
            Shape("#5a5364", 5, d, 612, wide + 60, 612, wide + 60, 868, d + 292, 868, d + 392, 652, d - 14, 652); Shape("#433d4c", 3, d - 14, 652, d + 392, 652, d + 386, 668, d - 14, 668); Shape("#433d4c", 3, d + 292, 868, wide + 60, 868, wide + 60, 888, d + 292, 888); // top and its edge
            // screens
            void Screen(double l, double o, double a, double c) { Round(l - 10, o - 10, a + 20, c + 20, BLACK, 8); Box(l, o, a, c, "#141a2c"); }
            Box(d + 158, 560, 24, 58, BLACK); Round(d + 110, 610, 120, 12, BLACK, 5); Screen(d + 30, 396, 280, 160); Box(d + 378, 560, 22, 50, BLACK); Round(d + 340, 606, 98, 12, BLACK, 5); Screen(d + 334, 372, 116, 196);
            void Code(double l, double o, double high, double most, double speed, int seed) // lines roll up slowly and fade at the edges
            {
                double gone = t * speed / 19; int first = (int)gone;
                for (int i = 0; i * 19 < high; i++) { int n = first + i; double y = (i - gone + first) * 19, a = Math.Min(1, Math.Min(y, high - 8 - y) / 14), x = Rnd(n, seed + 1) * 0.3 * most; if (a <= 0) continue; Color ink = ((Brush)(n % 3 == 0 ? "#ff6b7c" : n % 3 == 1 ? "#d8d2e0" : "#8fb4ff")).a; Round(l + x, o + y, (most - x) * (0.3 + Rnd(n, seed) * 0.7), 8, Character.With(ink, (float)a), 3); }
            }
            Code(d + 44, 400, 156, 240, 7, 3); Code(d + 344, 376, 190, 96, 5, 8);
            // keyboard, mouse, cup
            Shape(BLACK, 5, d + 84, 624, d + 262, 624, d + 254, 646, d + 74, 646); for (int r = 0; r < 2; r++) for (int i = 0; i < 12; i++) Box(d + 90 - r * 4 + i * 13.6, 628 + r * 8, 10, 5, (i + r * 5) % 7 == 0 ? red : "#5c5768"); pen.Ellipse((d + 292, 636), 13, 8); pen.Fill(BLACK);
            // the PC on the near part: glass side, red fans
            double c0 = wide - 172 + turn; Shape(BLACK, 8, c0, 560, c0 + 190, 560, c0 + 190, 836, c0, 836); Shape("#2f1a24", 5, c0 + 14, 576, c0 + 150, 576, c0 + 150, 822, c0 + 14, 822); pen.Glow((c0 + 82, 700), 150, accent, 0.55 * on);
            for (int i = 0; i < 2; i++) { V o = (c0 + 82, 640 + i * 118); pen.Arc(o, 46); pen.Stroke(accent, 8); for (int j = 0; j < 6; j++) { double a = t * 1.6 + j * Math.PI / 3; pen.M(o).L((o.x + Math.Cos(a) * 36, o.y + Math.Sin(a) * 36)); pen.Stroke("#4e2734", 9); } pen.Arc(o, 11); pen.Fill(BLACK); }
            // headphones on a stand, and a cup
            double q = d + 392; Box(q - 5, 640, 10, 118, BLACK); Round(q - 34, 754, 68, 12, BLACK, 5); pen.M((q - 34, 696)).C((q - 38, 622), (q + 38, 622), (q + 34, 696)); pen.Stroke(DARK, 12); foreach (int e in new[] { -1, 1 }) Round(q + e * 34 - 12, 684, 24, 44, red, 9);
            Round(d + 326, 800, 44, 46, "#e9e2e6", 7); Box(d + 326, 816, 44, 12, red); pen.M((d + 326, 810)).C((d + 304, 808), (d + 304, 838), (d + 326, 836)); pen.Stroke("#e9e2e6", 7);
        }
        Edge(new Color(0.05f, 0.03f, 0.08f), 0.55f);
    }

    // ---------- an artist's and video studio ----------
    static void Studio()
    {
        Box(0, 0, wide, FLOOR, "#e9b98f"); Box(0, 520, wide, FLOOR - 520, "#dda57a"); Box(0, 514, wide, 9, "#f7d5b3");
        Floor("#b77d5d", "#a66e50"); Box(0, FLOOR - 16, wide, 18, "#c98d66");
        pen.Ellipse((mid, tall ? 900 : 960), tall ? 270 : 480, 62); pen.Fill("#4d8f96"); pen.Ellipse((mid, tall ? 900 : 960), tall ? 235 : 430, 48); pen.Fill("#5fa6ab");

        // big window with sky and hills
        double x = (tall ? wide - 250 : wide - 640) + turn * 0.5, y = tall ? 50 : 90, w = tall ? 214 : 400, h = tall ? 230 : 350;
        Round(x - 14, y - 14, w + 28, h + 28, "#fff3e3"); Box(x, y, w, h, pen.Fade(y, y + h, "#8fd0ee", "#dff3f5"));
        double cl = t * 9 % (w - 96); Round(x + cl, y + 52, 92, 24, "#ffffff", 12); Round(x + 18 + cl, y + 36, 50, 28, "#ffffff", 13);
        Shape("#8cc99a", 3, x, y + h, x, y + h * 0.78, x + w * 0.3, y + h * 0.66, x + w * 0.62, y + h * 0.82, x + w, y + h * 0.7, x + w, y + h); Box(x + w / 2 - 6, y, 12, h, "#fff3e3"); Box(x, y + h * 0.48, w, 10, "#fff3e3");

        // paintings
        double p = (tall ? 34 : 250) + turn * 0.5, s = tall ? 0.7 : 1, py = tall ? 60 : 110;
        Frame(p, py, 190 * s, 240 * s, "#31456e"); Dot(p + 95 * s, py + 90 * s, 44 * s, Lit(1)); Shape("#5fa6ab", 2, p, py + 240 * s, p + 62 * s, py + 130 * s, p + 112 * s, py + 190 * s, p + 146 * s, py + 150 * s, p + 190 * s, py + 240 * s);
        if (!tall)
        {
            Frame(p + 240, 150, 150, 150, "#fbe7c8"); Shape("#e4576b", 6, p + 262, 278, p + 290, 178, p + 330, 262); Dot(p + 346, 200, 22, "#f0b45c"); Shape("#31456e", 4, p + 318, 284, p + 370, 284, p + 370, 236);

            // light on a stand, and a camera
            double l = 250 + turn * 1.2, glow = 0.33 + Math.Sin(t * 1.3) * 0.02; pen.Glow((l + 40, 470), 330, new Color(1, 0.96f, 0.85f), glow);
            pen.M((l, 520)).L((l, 800)); pen.Stroke("#3d3846", 10); pen.M((l - 60, 850)).L((l, 770)).L((l + 60, 850)); pen.Stroke("#3d3846", 9);
            Shape("#3d3846", 8, l - 60, 400, l + 74, 372, l + 74, 572, l - 60, 544); Shape("#fffbe9", 6, l - 40, 414, l + 60, 392, l + 60, 552, l - 40, 530);
            // shelf with paint pots and a plant
            double d = wide - 420 + turn * 1.1; Round(d, 610, 360, 22, "#8a5a44", 5); Box(d + 18, 632, 20, 190, "#76493a"); Box(d + 322, 632, 20, 190, "#76493a"); Round(d + 20, 730, 320, 16, "#8a5a44", 4);
            string[] pots = { "#e4576b", "#f0b45c", "#58b6a6", "#8f7de0" }; for (int i = 0; i < 4; i++) { Round(d + 26 + i * 52, 562, 42, 50, "#f7efe6", 6); Box(d + 26 + i * 52, 574, 42, 20, pots[i]); }
            for (int i = 0; i < 3; i++) { pen.M((d + 152 + i * 9, 564)).L((d + 142 + i * 18, 506)); pen.Stroke("#e0b48a", 6); Dot(d + 142 + i * 18, 504, 7, pots[i]); }
            Shape("#d8734f", 6, d + 258, 548, d + 330, 548, d + 318, 612, d + 270, 612);
            for (int i = -2; i <= 2; i++) { double b = Math.Sin(t * 0.8 + i) * 4; Shape("#4b9a6c", 12, d + 294, 552, d + 294 + i * 30 - 14 + b, 490 + Math.Abs(i) * 14, d + 294 + i * 40 + b, 440 + Math.Abs(i) * 24, d + 294 + i * 30 + 14 + b, 494 + Math.Abs(i) * 14); }
        }
        Box(0, 0, wide, 1080, new Color(0.17f, 0.07f, 0.13f, 0.34f)); Edge(new Color(0.2f, 0.07f, 0.08f), 0.5f); // evening light: dimmed
    }

    static void Frame(double x, double y, double w, double h, Brush c) { Round(x - 11, y - 11, w + 22, h + 22, "#76493a", 5); Box(x, y, w, h, c); }
}
