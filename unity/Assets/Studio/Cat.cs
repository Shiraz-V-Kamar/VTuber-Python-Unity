// His black cat. It walks in, sits beside him for a while and leaves again: "effect cat". In the bedroom it also comes by itself and naps on the blanket.
// The shapes are paths as in an SVG file, about 0, 0 = the middle of its face when it sits.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

public static class Cat
{
    public const double SEC = 14, WALK = 3; // one visit; in and out
    const string FUR = "#26212f", LIGHT = "#393245", DARK = "#1a1621", PINK = "#ef8a93", GOLD = "#ffd13b";
    const string HEAD = "M0,-122C22,-123 42,-120 58,-114C66,-150 84,-184 108,-204C132,-176 148,-116 145,-44L168,-30L151,-13L170,6L147,15C132,64 72,86 0,86C-72,86 -132,64 -147,15L-170,6L-151,-13L-168,-30L-145,-44C-148,-116 -132,-176 -108,-204C-84,-184 -66,-150 -58,-114C-42,-120 -22,-123 0,-122Z";

    static readonly Dictionary<string, (char op, double[] n)[]> read = new();
    static void Path(Pen pen, string d)
    {
        if (!read.TryGetValue(d, out var parts)) read[d] = parts = Regex.Matches(d, @"([MLCZ])([^MLCZ]*)").Select(m => (m.Groups[1].Value[0], Regex.Matches(m.Groups[2].Value, @"-?[\d.]+").Select(n => double.Parse(n.Value, CultureInfo.InvariantCulture)).ToArray())).ToArray();
        pen.New();
        foreach (var (op, n) in parts)
            if (op == 'M') pen.Move((n[0], n[1])); else if (op == 'Z') pen.Z();
            else for (int i = 0; i < n.Length; i += op == 'L' ? 2 : 6) if (op == 'L') pen.L((n[i], n[i + 1])); else pen.C((n[i], n[i + 1]), (n[i + 2], n[i + 3]), (n[i + 4], n[i + 5]));
    }
    static void Fill(Pen pen, string d, Brush c) { Path(pen, d); pen.Fill(c); }
    static void Line(Pen pen, string d, Brush c, double w) { Path(pen, d); pen.Stroke(c, w); }
    static void Both(Pen pen, Action draw) { draw(); pen.Save(); pen.Scale(-1, 1); draw(); pen.Restore(); }
    static void Place(Pen pen, double x, double y, double turn, Action draw) { pen.Save(); pen.Translate(x, y); pen.Rotate(turn); draw(); pen.Restore(); }

    static void Collar(Pen pen, double y)
    {
        Fill(pen, "M-62,70C-30,84 30,84 62,70L58,92C28,104 -28,104 -58,92Z", "#ff2b40");
        pen.Arc((0, y), 15); pen.Fill("#ffc94a"); pen.M((-14, y - 3)).L((14, y - 3)); pen.Stroke("#a86d12", 3.5); pen.Arc((0, y + 5), 3.6); pen.Fill("#3a1e08");
    }

    static void Face(Pen pen, string eyes, double look) // eyes: "open", "shut", "happy"
    {
        Fill(pen, HEAD, FUR); Fill(pen, "M108,-204C132,-176 148,-116 145,-44L168,-30L151,-13L170,6L147,15C136,50 100,72 54,81C122,42 132,-60 108,-204Z", DARK);
        Both(pen, () => { Fill(pen, "M76,-108C82,-138 94,-162 107,-176C121,-152 128,-118 126,-82C112,-98 96,-106 76,-108Z", PINK); Fill(pen, "M76,-108C90,-112 98,-122 100,-136C106,-124 114,-116 127,-112L126,-82C112,-98 96,-106 76,-108Z", "#c9626f"); });
        Fill(pen, "M-22,-119C-18,-136 -10,-148 0,-158C-2,-146 2,-138 6,-134C10,-142 18,-150 26,-152C20,-140 22,-128 24,-119Z", FUR); Fill(pen, "M-52,-100C-40,-108 -20,-111 -4,-110C-26,-102 -42,-92 -50,-80Z", LIGHT);
        if (eyes == "happy") Both(pen, () => Line(pen, "M38,4C52,-24 90,-24 104,4", GOLD, 8));
        else if (eyes == "shut") Both(pen, () => Line(pen, "M40,-6C54,14 88,14 102,-6", GOLD, 7));
        else foreach (int x in new[] { -70, 70 })
        {
            pen.Arc((x, -10), 45); pen.Fill("#ffd23c"); pen.Arc((x, -7), 40); pen.Fill("#ffb41f"); pen.Arc((x + look, -12), 33); pen.Fill("#130e18");
            pen.Arc((x + look - 12, -26), 12); pen.Fill("#ffffff"); pen.Arc((x + look + 12, 4), 6); pen.Fill(new Color(1, 1, 1, 0.85f));
        }
        Fill(pen, "M-10,26C-5,22 5,22 10,26C9,33 3,38 0,38C-3,38 -9,33 -10,26Z", PINK); Line(pen, "M-22,44C-18,56 -2,56 0,40C2,56 18,56 22,44", "#9a8aa6", 4.5);
    }

    static void Sit(Pen pen, double t, string eyes, double look)
    {
        Place(pen, 60, 226, 0.09 * Math.Sin(t * 1.9), () => { pen.Translate(-60, -226); Fill(pen, "M40,196C96,214 128,196 136,160C142,132 138,104 156,86C172,70 196,82 192,102C176,108 178,130 174,158C166,212 124,250 50,242Z", FUR); });
        Fill(pen, "M-66,60C-86,112 -102,170 -98,222C-97,244 -70,246 -50,246L56,246C84,246 100,240 100,222C104,170 88,112 66,60Z", FUR); Fill(pen, "M50,80C78,124 92,180 76,246C92,245 100,238 100,222C104,170 88,112 66,60Z", DARK);
        Fill(pen, "M-34,84C-30,112 -14,124 0,150C14,124 30,112 34,84Z", LIGHT);
        Line(pen, "M0,166L0,240", DARK, 5); Both(pen, () => { Line(pen, "M50,180C54,200 54,214 52,226", DARK, 5); Line(pen, "M18,234L18,244", DARK, 4); Line(pen, "M34,234L34,244", DARK, 4); });
        Collar(pen, 100); Place(pen, 0, 2 * Math.Sin(t * 2.4), 0.05 * Math.Sin(t * 0.9), () => Face(pen, eyes, look));
    }

    static void Walk(Pen pen, double t, double step) // to the right; step: how far it has gone, in its own units
    {
        void Leg(double x, double phase, Brush c)
        {
            double a = Math.Sin(phase) * 25, up = Math.Max(0, Math.Cos(phase)) * 13, y = 222 - up;
            pen.M((x - 30, 100)).C((x - 26, 140), (x + a - 20, 180 - up), (x + a - 18, y)).C((x + a - 18, y + 14), (x + a + 30, y + 14), (x + a + 30, y + 2)).C((x + a + 28, y - 10), (x + a + 18, y - 10), (x + a + 16, y - 14)).C((x + a + 20, 170 - up), (x + 34, 140), (x + 36, 100)).Z(); pen.Fill(c);
        }
        double p = step / 27; pen.Save(); pen.Translate(0, -3 * Math.Abs(Math.Sin(p)));
        Place(pen, -120, 56, 0.07 * Math.Sin(t * 3.1), () => { pen.Translate(120, -56); Fill(pen, "M-128,72C-176,60 -192,18 -184,-24C-180,-48 -190,-58 -202,-66C-214,-82 -196,-100 -180,-92C-154,-78 -152,-44 -156,-16C-160,16 -146,34 -112,44Z", FUR); });
        Leg(-94, p + Math.PI, DARK); Leg(72, p, DARK);
        Fill(pen, "M-154,104C-160,60 -122,40 -66,46C-10,52 40,40 80,30L132,60C132,110 116,150 84,160C30,170 -60,172 -112,164C-140,156 -152,132 -154,104Z", FUR);
        Leg(-108, p, FUR); Leg(80, p + Math.PI, FUR);
        pen.Translate(112, 4 + 3 * Math.Sin(p * 2)); pen.Scale(0.92, 0.92); Collar(pen, 96); Face(pen, t % 3.3 < 0.13 ? "shut" : "open", 6); pen.Restore();
    }

    static void Sleep(Pen pen, double t)
    {
        double breath = Math.Sin(t * 1.5) * 0.018;
        pen.Save(); pen.Translate(0, 250); pen.Scale(1, 1 + breath); pen.Translate(0, -100);
        Fill(pen, "M-150,40C-160,-30 -90,-76 10,-74C110,-72 166,-20 160,34C158,92 60,104 -14,98C-40,94 -40,68 -14,68C-60,78 -146,76 -150,40Z", FUR); Line(pen, "M150,20C140,62 70,72 -4,68", DARK, 6); Fill(pen, "M60,-66C130,-50 156,-14 150,20C140,44 120,54 96,60C126,20 110,-36 60,-66Z", DARK); pen.Restore();
        Place(pen, -86, 150 - breath * 120, -0.14, () => { pen.Scale(0.8, 0.8); Face(pen, "shut", 0); });
    }

    // q: seconds since it came. from, seat: where it comes in and where it sits; ground: the floor; k: its size. bed: it lies down there, and stays longer.
    public static void Visit(Pen pen, double q, double sec, double from, double seat, double ground, double k, bool bed = false)
    {
        if (q < 0 || q >= sec) return;
        double left = sec - q, far = Math.Abs(seat - from), share = Math.Min(1, Math.Min(q, left) / WALK), x = from + (seat - from) * share; bool walks = share < 1; int to = (seat > from ? 1 : -1) * (left < WALK ? -1 : 1);
        if (!bed) { pen.Ellipse((x, ground), 150 * k, 20 * k); pen.Fill(new Color(0, 0, 0, 0.3f)); }
        pen.Save(); pen.Translate(x, ground - (walks ? 236 : bed ? 250 : 246) * k); pen.Scale(walks ? to * k : k, k);
        double here = Math.Min(q, left) - WALK; // it squashes a little when it sits down and gets up
        if (!walks) { double s = 1 - 0.1 * Math.Max(0, 1 - here / 0.25); pen.Translate(0, 246 * (1 - s)); pen.Scale(1, s); }
        if (walks) Walk(pen, q, far * share / k); else if (bed) Sleep(pen, q); else Sit(pen, q, q is > 7.4 and < 9.2 ? "happy" : q % 2.9 < 0.13 ? "shut" : "open", q % 5 < 2.6 ? Math.Sign(from - seat) * -9 : 0);
        pen.Restore();
    }
}
