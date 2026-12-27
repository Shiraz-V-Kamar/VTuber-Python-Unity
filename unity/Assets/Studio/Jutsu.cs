// Three more jutsu: earth wall, shadow bind, ice spikes. Their poses are in JUTSU in Ninja.cs. Drawn facing right; Scale(castDir, 1) turns them.
using System;
using UnityEngine;
using static Mapping;

public partial class Blocky
{
    const double FLOOR = 372; double halfW = 600; // half the picture, in his units
    bool Narrow => halfW < 400;

    void MoreBehind()
    {
        double q = age - CAST; if (q <= 0 || age >= pose.sec) return;
        if (Now_("earth wall")) Wall(q);
        if (Now_("shadow bind")) Bind(q, true); // the shadow on the ground, under his shoes
    }

    void MoreInFront()
    {
        double q = age - CAST; if (q <= 0) return;
        if (Now_("earth wall")) Rubble(q);
        if (Now_("ice spikes")) { Ice(q, castDir); if (Narrow) Ice(q - 0.15, -castDir); } // tall: little room, so on both sides
        if (Now_("shadow bind")) Bind(q, false);
    }

    static double Ease3(double q) { q = Clamp(q); return 1 - Math.Pow(1 - q, 3); }
    static double Any(int i, int k = 0) { double v = Math.Sin(i * 91.7 + k * 47.3) * 43758.5453; return v - Math.Floor(v); }

    void Dust(double x, double q, double size) // rolls away along the ground
    {
        double left = Clamp(1 - q / 0.8); if (left <= 0) return;
        for (int i = 0; i < 12; i++) { int d = i % 2 == 0 ? 1 : -1; pen.Arc((x + d * (20 + Any(i) * size) * Ease3(q / 0.6), FLOOR - Any(i, 1) * 34 * Ease3(q)), (18 + Any(i, 2) * 26) * left); pen.Fill(i % 3 == 0 ? "#cdb79c" : "#e6d5bd"); }
    }

    void Wall(double q)
    {
        const double EACH = 122; int n = (int)(Math.Min(halfW + 60, 640) / EACH) + 1; double down = Clamp((pose.sec - age) / 0.45);
        for (int i = -n; i <= n; i++) // slabs shoot up, the middle ones first
        {
            double up = Ease3((q - Math.Abs(i) * 0.09) / 0.28) * down; if (up <= 0) continue;
            double x = i * EACH, h = (Narrow ? 640 : 520) + Any(i + 20) * 80 - Math.Abs(i) * 14, top = FLOOR + 40 - h * up, w = EACH / 2 + 3, cut = 12 + Any(i, 3) * 22; bool even = (i & 1) == 0;
            Fill(Pts(x - w, top + cut, x - w * 0.5, top, x + w * 0.6, top + 8, x + w, top + cut + 8, x + w, FLOOR + 6, x - w, FLOOR + 6), even ? "#a9764c" : "#99683f", 6);
            Fill(Pts(x + w * 0.5, top + 7, x + w, top + cut + 8, x + w, FLOOR + 6, x + w * 0.62, FLOOR + 6), even ? "#80552f" : "#74492a", 3);
            Fill(Pts(x - w, top + cut, x - w * 0.5, top, x + w * 0.5, top + 7, x + w * 0.3, top + 24, x - w * 0.6, top + 22), "#cf9b69", 3);
            for (int k = 0; k < 4; k++) { double y = top + 90 + k * 118 + Any(i, k + 5) * 40; pen.M((x - w + 4, y)).L((x - w * 0.2, y + 10)).L((x + w * 0.5, y - 4)); pen.Stroke("#6c4527", 6); }
        }
    }
    void Rubble(double q)
    {
        double down = Clamp((pose.sec - age) / 0.4); Dust(-150, q, 330); Dust(150, q, 330);
        foreach (int d in new[] { -1, 1 }) for (int i = 0; i < 3; i++) { double x = d * (170 + i * 82), h = (96 - i * 20) * Ease3((q - 0.12 * i) / 0.25) * down; if (h < 3) continue; Fill(Pts(x - 46, FLOOR + 22, x - 30, FLOOR + 14 - h * 0.7, x + d * 12, FLOOR + 14 - h, x + 40, FLOOR + 14 - h * 0.5, x + 50, FLOOR + 22), "#bb8557", 5); Fill(Pts(x + 8, FLOOR + 22, x + d * 12, FLOOR + 14 - h, x + 40, FLOOR + 14 - h * 0.5, x + 50, FLOOR + 22), "#80552f", 3); }
        for (int i = 0; i < 14; i++) { double f = q - Any(i) * 0.25, x = (Any(i, 1) - 0.5) * 700 * (0.5 + f), y = FLOOR - (900 * f - 1500 * f * f) * (0.5 + Any(i, 2) * 0.5), r = 8 + Any(i, 3) * 13; if (f <= 0 || y > FLOOR) continue; Fill(Pts(x - r, y, x, y - r, x + r, y - r * 0.2, x + r * 0.4, y + r), "#80552f", 2); } // stones fly
    }

    void Ice(double q, int side)
    {
        if (q <= 0) return;
        double left = Clamp((pose.sec - age) / 0.4), end = Math.Min(halfW + 90, 720); pen.Glow((side * 330, 250), 400, new Color(0.45f, 0.85f, 1), 0.5 * Clamp(q * 3) * left);
        pen.Save(); pen.Scale(side, 1);
        double run = Math.Min(end, 100 + q * 1300); pen.Ellipse(((100 + run) / 2, FLOOR + 4), Math.Max(1, (run - 100) / 2 + 40), 24 * left); pen.Fill("#d9f6ff");
        for (int row = 0; row < 2; row++) for (int i = 0; 175 + i * 62 < end; i++) // the front row is short
        {
            double x = 175 + i * 62 + row * 30, k = Ease3((q - (x - 100) / 1300) / 0.16); if (k <= 0) continue; k *= left * (1 + 0.12 * Math.Sin(Clamp((q - (x - 100) / 1300) / 0.4) * Math.PI));
            double h = row == 0 ? 190 + Math.Min(i, 6) * 48 + Any(i) * 90 : 80 + Any(i, 1) * 90, w = row == 0 ? 42 : 30, foot = FLOOR + 8 + row * 16, tip = x + (row == 0 ? 0.24 : 0.36) * h * k, top = foot - h * k;
            Fill(Pts(x - w, foot, x - w * 0.7, foot - h * k * 0.35, tip, top, x + w * 1.15, foot - h * k * 0.3, x + w, foot), row == 0 ? "#7fd0f5" : "#a5e4fd", 2);
            Fill(Pts(x + w * 0.1, foot, tip, top, x + w * 1.15, foot - h * k * 0.3, x + w, foot), row == 0 ? "#4aa3de" : "#69bdec", 1);
            Fill(Pts(x - w * 0.62, foot - h * k * 0.3, tip, top, x - w * 0.25, foot - h * k * 0.22), "#eefbff", 1);
        }
        for (int i = 0; i < 16; i++) { double p = (clock * (0.3 + Any(i, 6) * 0.4) + Any(i, 7)) % 1, x = 130 + Any(i, 8) * (end - 130), y = 340 - Any(i, 9) * 420 + p * 90, r = 9 * Math.Sin(p * Math.PI) * left * Clamp(q * 2); if (r < 1) continue; pen.M((x, y - r * 1.7)).L((x + r * 0.4, y)).L((x, y + r * 1.7)).L((x - r * 0.4, y)).Z(); pen.Fill("#ffffff"); }
        pen.Restore();
    }

    void Bind(double q, bool ground) // his shadow runs to a straw dummy and ties it up
    {
        double end = pose.sec - age, at = Narrow ? 222 : 400, reach = Clamp((q - 0.45) / 0.5) * Clamp((end - 0.35) / 0.3), climb = Ease3((q - 0.95) / 0.7) * Clamp((end - 0.5) / 0.3), z = Narrow ? 0.72 : 1;
        Brush dark = "#120a22", rim = "#7a4fd0"; pen.Save(); pen.Scale(castDir, 1);
        if (ground && reach > 0) // over the ground, with a wave in it
        {
            foreach (bool edge in new[] { true, false })
            {
                double g = edge ? 7 : 0; const int N = 18; pen.New(); double X(int i) => (at) * reach * i / N; double Y(int i) => FLOOR + 8 + Math.Sin(i * 0.6 - clock * 7) * 6;
                for (int i = 0; i <= N; i++) pen.L((X(i), Y(i) - 15 - g)); for (int i = N; i >= 0; i--) pen.L((X(i), Y(i) + 15 + g)); pen.Z(); pen.Fill(edge ? rim : dark);
                pen.Ellipse((at * reach, FLOOR + 8), (38 + 62 * climb) * z + g, 18 + g); pen.Fill(edge ? rim : dark);
            }
        }
        if (!ground && q > 0.08 && end > 0.2)
        {
            double tight = climb * (0.5 + 0.5 * Math.Sin(clock * 5)), shake = climb > 0.6 ? Math.Sin(clock * 47) * 3 : 0;
            pen.Save(); pen.Translate(at + shake, FLOOR); pen.Scale(z * (1 - 0.05 * tight), z * (1 + 0.03 * tight));
            Fill(Pts(-11, 0, 11, 0, 11, -110, -11, -110), "#6d4430", 2); Fill(Pts(-132, -214, 132, -214, 132, -192, -132, -192), "#8a5a3c", 4);
            foreach (int d in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { pen.M((d * 122, -203)).L((d * (158 + i % 2 * 8), -226 + i * 15)); pen.Stroke("#e8c46c", 7); }
            Fill(Pts(-54, -250, 54, -250, 64, -90, -64, -90), "#e8c46c", 14); Fill(Pts(16, -250, 54, -250, 64, -90, 26, -90), "#c79c46", 9);
            foreach (var (r, c) in new[] { (40.0, "#f7f0e2"), (28, "#d8283a"), (14, "#f7f0e2") }) { pen.Arc((0, -168), r); pen.Fill(c); }
            pen.Arc((0, -312), 60); pen.Fill("#efd083"); Fill(Pts(-60, -276, 60, -276, 54, -256, -54, -256), "#d8283a", 5);
            foreach (int d in new[] { -1, 1 }) { double x = d * 24; if (climb > 0.6) { pen.M((x - 10, -330)).L((x + 10, -310)); pen.Stroke(INK, 6); pen.M((x + 10, -330)).L((x - 10, -310)); pen.Stroke(INK, 6); } else { pen.Arc((x, -320), 7); pen.Fill(INK); } }
            pen.M((-14, -290)).L((14, climb > 0.6 ? -284 : -290)); pen.Stroke(INK, 5);
            for (int i = 0; i < 5; i++) { double a = -Math.PI / 2 + (i - 2) * 0.28; pen.M((Math.Cos(a) * 52, -312 + Math.Sin(a) * 52)).L((Math.Cos(a) * 82, -312 + Math.Sin(a) * 82)); pen.Stroke("#e8c46c", 7); }
            for (int i = 0; i < 4; i++) // bands round it, from the ground up
            {
                double k = Clamp(climb * 4 - i); if (k <= 0) continue; double y = -70 - i * 62, w = (i == 3 ? 58 : 76), tail = w * (2 * k - 1);
                foreach (bool edge in new[] { true, false }) { pen.M((-w, y + 16)).C((-w * 0.4, y + 40), (tail * 0.4, y + 14), (tail, y - 14)); pen.Stroke(edge ? rim : dark, edge ? 31 : 21); }
            }
            double hand = Clamp((q - 1.6) / 0.3) * Clamp((end - 0.5) / 0.2); // a shadow hand closes on its head
            if (hand > 0) foreach (bool edge in new[] { true, false }) { pen.M((96, 0)).C((150, -140), (150, -330), (74, -392 + (1 - hand) * 60)); pen.Stroke(edge ? rim : dark, edge ? 36 : 26); for (int i = 0; i < 4; i++) { double x = 62 - i * 34; pen.M((74, -388 + (1 - hand) * 60)).C((x + 14, -410), (x, -396), (x - 6, -394 + 44 * hand + i % 2 * 6)); pen.Stroke(edge ? rim : dark, edge ? 23 : 14); } }
            pen.Restore();
        }
        if (!ground) { Puff(at, FLOOR - 190 * z, 200 * z, q); Puff(at, FLOOR - 190 * z, 200 * z, 0.32 - end); } pen.Restore();
    }
}
