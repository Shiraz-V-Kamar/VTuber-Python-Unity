// Places behind the character. Flat shapes like blocky himself, middle tones so his dark hair and jacket stand out.
// Units: the picture is 1080 high, "wide" across (1920 wide video, 608 tall video). He stands in the middle, his shoes at about 880 to 1000.
// Your own: write a method, add its name to NAMES and to the switch in Draw, and to Resources/AI Guide.md.
using System;
using UnityEngine;

public static class Scenes
{
    public static readonly string[] NAMES = { "room", "bedroom", "street", "studio" };
    const double FLOOR = 770;

    static Pen pen; static double wide, mid, t, turn; static bool tall; static Color accent;

    // off: pixels to the side, while it slides in
    public static void Draw(Pen to, string name, int w, int h, Color rgb, double time, double yaw, double off)
    {
        if (name == "room") { Blocky.Room(to, w, h, rgb, time, yaw, off); return; }
        double k = h / 1080.0; pen = to; wide = w / k; mid = wide / 2; tall = wide < 1080; t = time; turn = -yaw * 26; accent = rgb;
        pen.SetTransform(k, off, 0);
        if (name == "bedroom") Bedroom(); else if (name == "street") Street(); else Studio();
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

    // ---------- his room at night: window, books, a screen with code ----------
    static void Bedroom()
    {
        Box(0, 0, wide, FLOOR, "#6a64a0");
        for (int i = 0; i * 120 < wide; i++) if (i % 2 == 0) Box(i * 120, 0, 120, FLOOR, "#66609a");
        Floor("#7a5566", "#6b4959"); Box(0, FLOOR - 16, wide, 18, "#4d4880");
        pen.Ellipse((mid, tall ? 900 : 960), tall ? 270 : 470, 62); pen.Fill(Lit(0.62)); pen.Ellipse((mid, tall ? 900 : 960), tall ? 235 : 420, 48); pen.Fill(Lit(0.74));

        // window with a moon
        double s = tall ? 0.72 : 1, x = (tall ? 36 : 190) + turn * 0.5, y = tall ? 60 : 130, w = 300 * s, h = 330 * s;
        Round(x - 14, y - 14, w + 28, h + 28, "#ded3e8"); Box(x, y, w, h, pen.Fade(y, y + h, "#1d2350", "#4a4a94"));
        Dot(x + w * 0.68, y + h * 0.28, 38 * s, "#fff3cf"); Dot(x + w * 0.62, y + h * 0.25, 32 * s, "#2b3064");
        for (int i = 0; i < 9; i++) { double a = 0.5 + 0.5 * Math.Sin(t * (1 + i % 3 * 0.6) + i * 2); Dot(x + w * (0.08 + i * 37 % 84 / 100.0), y + h * (0.1 + i * 53 % 74 / 100.0), (1.6 + a * 2) * s, "#fff7dc"); }
        Box(x + w / 2 - 5, y, 10, h, "#ded3e8"); Box(x, y + h * 0.55, w, 10, "#ded3e8"); Round(x - 26, y + h + 10, w + 52, 20, "#c5b8d6", 5);

        // shelf with books and a plant
        double q = tall ? 0.72 : 1, u = tall ? wide - 262 : wide - 540, v = tall ? 150 : 250; u += turn * 0.7;
        string[] books = { "#e4576b", "#f0b45c", "#58b6a6", "#ece2f2", "#8f7de0", "#e98a4f", "#5aa0dd", "#d95f97" };
        Round(u, v, 330 * q, 16 * q, "#e0b48a", 4);
        double at = u + 14 * q; for (int i = 0; i < 8; i++) { double bw = (20 + i * 7 % 12) * q, bh = (78 + i * 31 % 40) * q; Round(at, v - bh, bw, bh, books[i], 3); Box(at, v - bh * 0.8, bw, 5 * q, new Color(0, 0, 0, 0.18f)); at += bw + 3 * q; }
        Shape("#d8734f", 5, u + 262 * q, v - 44 * q, u + 312 * q, v - 44 * q, u + 304 * q, v, u + 270 * q, v);
        for (int i = -2; i <= 2; i++) { double b = Math.Sin(t * 0.9 + i) * 3; Shape("#4fae7b", 9, u + 287 * q, v - 40 * q, u + (287 + i * 22 - 10 + b) * q, v - (84 - Math.Abs(i) * 10) * q, u + (287 + i * 26 + b) * q, v - (112 - Math.Abs(i) * 16) * q, u + (287 + i * 22 + 10 + b) * q, v - (80 - Math.Abs(i) * 10) * q); }

        if (!tall) // desk with a screen on the right, bed on the left
        {
            double d = wide - 500 + turn; pen.Glow((d + 190, 520), 330, new Color(0.5f, 0.83f, 1), 0.28);
            Round(d + 60, 420, 270, 172, "#232038", 10); Round(d + 72, 432, 246, 148, "#2e4a78", 6);
            for (int i = 0; i < 6; i++) { double on = Math.Min(1, Math.Max(0, t * 0.7 % 8 - i)); Round(d + 88 + (i is 1 or 2 or 3 ? 22 : 0), 448 + i * 21, (60 + i * 47 % 110) * on + 1, 9, i % 3 == 0 ? "#ff8f9f" : i % 3 == 1 ? "#8fe0ff" : "#8df0ac", 3); }
            Box(d + 182, 592, 26, 28, "#232038"); Round(d, 618, 420, 26, "#e0b48a", 6); Box(d + 24, 644, 24, 180, "#b98a66"); Box(d + 372, 644, 24, 180, "#b98a66");
            double b = -60 + turn; Round(b, 560, 34, 270, "#8a5f52", 8); Round(b, 690, 470, 130, "#8a5f52", 12); Round(b + 24, 632, 450, 110, "#ded3e8", 30); Round(b + 190, 622, 290, 150, Lit(0.8), 26); Round(b + 40, 604, 140, 62, "#fff5f2", 24);
        }

        // string of lights
        double Hang(double p) => 34 + Math.Sin(p * Math.PI * (tall ? 2 : 5)) * Math.Sin(p * Math.PI * (tall ? 2 : 5)) * 40;
        for (int i = 0; i < 40; i++) { double a = i / 40.0, c = (i + 1) / 40.0; pen.M((a * wide, Hang(a))).L((c * wide, Hang(c))); pen.Stroke("#3b3768", 4); }
        int bulbs = tall ? 8 : 21; for (int i = 0; i < bulbs; i++) { double p = (i + 0.5) / bulbs, on = 0.65 + 0.35 * Math.Sin(t * 2 + i * 1.7); var c = ((Brush)(i % 3 == 0 ? "#ffd98a" : i % 3 == 1 ? "#ff9fb0" : "#9fe3ff")).a; pen.Glow((p * wide, Hang(p) + 12), 44, c, 0.35 * on); Dot(p * wide, Hang(p) + 12, 8, c); }
        Edge(new Color(0.08f, 0.05f, 0.18f), 0.5f);
    }

    // ---------- the city in the evening ----------
    static void Street()
    {
        Box(0, 0, wide, FLOOR, pen.Fade(0, FLOOR, "#4a4a9c", "#a765a8", "#ff9f7d"));
        double mx = tall ? wide * 0.78 : wide * 0.76, my = tall ? 110 : 170; pen.Glow((mx, my), 210, new Color(1, 0.93f, 0.8f), 0.35); Dot(mx, my, 56, "#fff0cf"); Dot(mx - 16, my - 10, 11, "#f3dcb4"); Dot(mx + 18, my + 16, 8, "#f3dcb4");
        for (int i = 0; i < 4; i++) { double cw = 190 + i * 40 % 90, cx = (i * 560 + t * (7 + i * 2)) % (wide + 2 * cw) - cw, cy = 90 + i * 83 % 210; Round(cx, cy, cw, 24, new Color(1, 0.86f, 0.9f, 0.4f), 12); Round(cx + 38, cy - 17, cw * 0.5, 26, new Color(1, 0.86f, 0.9f, 0.4f), 12); }

        Houses(0.35, 118, 330, 190, "#9d6cae", "#ffd9a0", 3); // far
        Houses(0.8, 176, 190, 260, "#6d5496", "#ffd27a", 7); // near

        Box(0, FLOOR - 30, wide, 1110 - FLOOR, "#8d7fae"); Box(0, FLOOR - 30, wide, 9, "#b3a5cf"); // pavement
        for (int i = -10; i <= 10; i++) { pen.M((mid + i * 150, FLOOR - 20)).L((mid + i * 260, 1080)); pen.Stroke("#7f729f", 4); }
        foreach (double y in new[] { 806.0, 884, 992 }) Box(0, y, wide, 4, "#7f729f");

        foreach (int d in new[] { -1, 1 }) // lamps
        {
            if (tall && d > 0) continue;
            double x = (tall ? 62 : mid + d * 610) + turn * 1.2, on = Math.Sin(t * 17) > 0.97 ? 0.6 : 1;
            pen.Glow((x, 316), 270, new Color(1, 0.83f, 0.5f), 0.42 * on); Box(x - 7, 330, 14, 500, "#3a3058"); Round(x - 22, 806, 44, 34, "#3a3058", 6);
            Shape("#3a3058", 4, x - 36, 296, x, 262, x + 36, 296); Shape("#ffe9ae", 4, x - 27, 298, x + 27, 298, x + 18, 344, x - 18, 344); Round(x - 24, 340, 48, 11, "#3a3058", 4);
        }
        if (!tall) { double b = 90 + turn * 1.3; Round(b, 690, 270, 22, Lit(0.75)); Round(b, 640, 270, 34, Lit(0.75)); Box(b + 26, 640, 14, 160, "#3a3058"); Box(b + 230, 640, 14, 160, "#3a3058"); } // bench
        Edge(new Color(0.13f, 0.05f, 0.2f), 0.42f);
    }

    static void Houses(double depth, double each, double top, double more, Brush wall, Brush light, int seed)
    {
        double shift = turn * depth;
        for (int i = -1; i * each < wide + each; i++)
        {
            int n = Math.Abs(i * 37 + seed * 11); double x = i * each + shift, y = top + n * 29 % (int)more, w = each - 3;
            Box(x, y, w + 4, FLOOR - y, wall);
            if (n % 3 == 0) { Box(x + w * 0.62, y - 44, 12, 46, wall); Box(x + w * 0.62 - 9, y - 48, 30, 9, wall); } else if (n % 3 == 1) Shape(wall, 2, x, y + 2, x + w / 2, y - 42, x + w, y + 2);
            double step = each / 4;
            for (int r = 0; y + 30 + r * 46 < FLOOR - 60; r++) for (int c = 0; c < 3; c++)
            {
                int m = n * 13 + r * 7 + c * 5; bool on = m % 5 < 2; if (m % 23 == 0) on = Math.Sin(t * 0.7 + m) > 0; // somebody is still up
                Box(x + step * (c + 0.62), y + 30 + r * 46, step * 0.55, 24, on ? light : new Color(0.16f, 0.1f, 0.3f, 0.35f));
            }
        }
    }

    // ---------- a bright artist's and video studio ----------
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
        Edge(new Color(0.35f, 0.13f, 0.08f), 0.38f);
    }

    static void Frame(double x, double y, double w, double h, Brush c) { Round(x - 11, y - 11, w + 22, h + 22, "#76493a", 5); Box(x, y, w, h, c); }
}
