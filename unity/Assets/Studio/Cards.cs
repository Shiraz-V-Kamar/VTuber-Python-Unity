// YouTube pop-ups on top of the picture: subscribe, like, bell, name bar, speech bubble. Drawn last, never mirrored.
// 1 unit = 1 pixel on a 1080 picture.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

public class Cards
{
    public static readonly (char key, string name)[] KEYS = { ('Q', "subscribe"), ('W', "like"), ('E', "bell"), ('R', "all three"), ('T', "name bar"), ('G', "bubble") };
    const double FIRST = 0.9, EACH = 0.75, REST = 1.5, OUT = 0.25, NAME = 5; // seconds: first click, between clicks, after the last, leaving, name bar stays
    const string INK = "#17171f", WHITE = "#ffffff", GRAY = "#4a4d5c";

    readonly Action<string> sound;
    string[] row = new string[0];
    double rowAge = 1e9, nameAge = 1e9, sayAge = 1e9;
    int clicked;
    string title = "", under = "", say = "";
    public Cards(Action<string> sound) => this.sound = sound;

    double RowEnd => FIRST + EACH * (row.Length - 1) + REST;
    double SayEnd => 2 + say.Length * 0.07; // time to read it
    // The big picture beside him.
    public Texture Big;
    Texture big; double bigAge = 1e9, bigGone = 1e9;
    public bool Visible => big != null || rowAge < RowEnd + OUT || nameAge < NAME + OUT || sayAge < SayEnd + OUT;

    public void Ask(string what) { row = what == "all three" ? new[] { "like", "subscribe", "bell" } : new[] { what }; rowAge = 0; clicked = 0; sound("pop"); }
    public void Name(string name, string line) // again while it shows: take it away
    {
        if (nameAge < NAME) { nameAge = NAME; return; }
        title = name.Trim(); under = line.Trim(); nameAge = 0; sound("whoosh");
    }
    public void Bubble(string text) { say = text; sayAge = 0; sound("pop"); }

    public void Update(double dt)
    {
        rowAge += dt; nameAge += dt; sayAge += dt;
        if (Big != null) { if (big == null) bigAge = 0; big = Big; bigAge += dt; bigGone = 0; } else if (big != null && (bigGone += dt) > OUT) big = null;
        if (clicked < row.Length && rowAge >= FIRST + EACH * clicked) { sound("click"); sound(row[clicked] == "bell" ? "ding" : row[clicked] == "like" ? "pop" : "sparkle"); clicked++; }
    }

    static double Pop(double q) { double t = Clamp(q / 0.35) - 1; return q <= 0 ? 0 : 1 + 2.7 * t * t * t + 1.7 * t * t; } // grows, a bit too far, then settles
    static double Go(double q) { double t = 1 - Clamp(q); return 1 - t * t * t; }
    static V[] P(params double[] n) => Enumerable.Range(0, n.Length / 2).Select(i => new V(n[i * 2], n[i * 2 + 1])).ToArray();
    static V[] Box(double x, double y, double w, double h, double cut) => P(x + cut, y, x + w - cut, y, x + w, y + cut, x + w, y + h - cut, x + w - cut, y + h, x + cut, y + h, x, y + h - cut, x, y + cut);
    static void Shape(Pen pen, V[] p, Brush c, double r = 5) { pen.Soft(p, r); pen.Fill(c); }
    static void Shade(Pen pen, V[] p) { double a = pen.Alpha; pen.Alpha = a * 0.35; Shape(pen, p.Select(q => new V(q.x + 8, q.y + 9)).ToArray(), "#000000"); pen.Alpha = a; }

    // Cuts text into lines no wider than max. A word that is too long alone, like a web address, is cut too.
    public static List<string> Wrap(string text, double max, Func<string, double> wide)
    {
        var lines = new List<string>(); string now = "";
        foreach (var whole in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            string word = whole;
            if (wide(word) > max && now != "") { lines.Add(now); now = ""; }
            while (wide(word) > max && word.Length > 1) { int n = word.Length - 1; while (n > 1 && wide(word.Substring(0, n)) > max) n--; lines.Add(word.Substring(0, n)); word = word.Substring(n); }
            string next = now == "" ? word : now + " " + word;
            if (now != "" && wide(next) > max) { lines.Add(now); now = word; } else now = next;
        }
        if (now != "") lines.Add(now);
        return lines;
    }

    // cx, cy: his face in picture pixels; side, top: how far his hair reaches.
    public void Draw(Pen pen, int w, int h, Color accent, double cx, double cy, double side, double top, bool shares) // shares: he has only a part of the picture
    {
        double u = Math.Min(w, h) / 1080.0; bool tall = h > w;
        pen.Begin(w, h);
        pen.Ready(title + under + say + "SUBSCRIBED");
        if (big != null)
        {
            double most = 940, high = tall ? 390 : 690, fit = Math.Min(most / big.width, high / big.height), bw = big.width * fit, bh = big.height * fit, s = Pop(bigAge) * (1 - Go(bigGone / OUT));
            double x = tall ? w / u / 2 : cx < w / 2.0 ? w / u - 60 - most / 2 : 60 + most / 2, y = tall ? 60 + high / 2 : 60 + high / 2 + 20;
            if (s > 0.01) { pen.SetTransform(u * s, x * u, y * u); var card = Box(-bw / 2 - 16, -bh / 2 - 16, bw + 32, bh + 32, 12); Shade(pen, card); Shape(pen, card, WHITE); pen.Image(big, -bw / 2, -bh / 2, bw, bh); }
        }
        if (nameAge < NAME + OUT) Name(pen, tall ? 60 : 80, tall && !shares ? h / u - 520 : h / u - 230, w / u, u, accent);
        if (rowAge < RowEnd + OUT) Row(pen, tall ? w / u / 2 : shares && cx > w / 2.0 ? 400 : w / u - 400, tall && !shares ? h / u - 640 : h / u - 150, u, accent);
        if (sayAge < SayEnd + OUT) Say(pen, w / u, h / u, u, cx / u, cy / u, side / u, top / u, tall);
    }

    void Name(Pen pen, double x, double y, double wide, double u, Color accent)
    {
        double most = wide - x * 2 - 90, big = Math.Min(66, 66 * most / Math.Max(1, pen.Wide(title, 66))), small = Math.Min(36, 36 * most / Math.Max(1, pen.Wide(under, 36)));
        double go = Go(nameAge / 0.4) * (1 - Go((nameAge - NAME) / OUT)), go2 = Go((nameAge - 0.15) / 0.4) * (1 - Go((nameAge - NAME) / OUT));
        double w1 = (pen.Wide(title, big) + 90) * go, w2 = (pen.Wide(under, small) + 76) * go2;
        pen.SetTransform(u, x * u, y * u);
        if (title != "" && w1 > 4)
        {
            var p = P(0, 0, w1, 0, Math.Max(0, w1 - 22), 104, 0, 104);
            Shade(pen, p); pen.Save(); pen.Soft(p, 4); pen.Fill(INK); pen.Restore();
            Shape(pen, P(0, 0, 14, 0, 14, 104, 0, 104), accent, 1);
            pen.Alpha = Clamp((nameAge - 0.25) / 0.15) * go; pen.Text(title, 42, 52 + big * 0.36, big, Color.white); pen.Alpha = 1;
        }
        if (under != "" && w2 > 4)
        {
            Shape(pen, P(0, 104, w2, 104, Math.Max(0, w2 - 13), 164, 0, 164), accent, 3);
            pen.Alpha = Clamp((nameAge - 0.4) / 0.15) * go2; pen.Text(under, 42, 134 + small * 0.36, small, accent.grayscale > 0.62f ? new Color(0.09f, 0.09f, 0.12f) : Color.white); pen.Alpha = 1;
        }
    }

    void Row(Pen pen, double x, double y, double u, Color accent)
    {
        const double H = 112, GAP = 22;
        double Wide(string n) => n == "subscribe" ? 430 : H;
        double at = x - (row.Sum(Wide) + GAP * (row.Length - 1)) / 2, leave = 1 - Go((rowAge - RowEnd) / OUT);
        var spots = new List<V>();
        for (int i = 0; i < row.Length; i++)
        {
            string n = row[i]; double w = Wide(n), since = rowAge - FIRST - EACH * i, press = 1 - 0.14 * Math.Max(0, 1 - Math.Abs(since) / 0.09), size = Pop(rowAge - i * 0.1) * leave * press;
            bool on = since >= 0;
            spots.Add((at + w / 2, y));
            if (size > 0.01)
            {
                pen.SetTransform(u * size, (at + w / 2) * u, y * u);
                if (since > 0 && since < 0.45) // a ring of short lines jumps off
                    for (int k = 0; k < 12; k++)
                    {
                        double a = k * Math.PI / 6 + 0.26, c = Math.Cos(a), s = Math.Sin(a), q = Go(since / 0.45), rx = w / 2 + 6, ry = H / 2 + 6;
                        pen.M((c * (rx + 40 * q), s * (ry + 40 * q))).L((c * (rx + 18 + 40 * q), s * (ry + 18 + 40 * q))); pen.Stroke(Color.white, 8 * (1 - q) + 0.5);
                    }
                var box = Box(-w / 2, -H / 2, w, H, 16);
                Shade(pen, box);
                if (n == "subscribe")
                {
                    Shape(pen, box, on ? GRAY : (Brush)accent);
                    string text = on ? "SUBSCRIBED" : "SUBSCRIBE"; double t = on ? 50 : 56;
                    pen.Text(text, -pen.Wide(text, t) / 2, t * 0.36, t, !on && accent.grayscale > 0.62f ? new Color(0.09f, 0.09f, 0.12f) : Color.white);
                }
                else
                {
                    Shape(pen, box, on ? (Brush)accent : WHITE);
                    Brush ink = on ? WHITE : INK;
                    pen.Save();
                    if (n == "like")
                    {
                        if (on) { pen.Rotate(-0.35 * Math.Max(0, Math.Sin(Clamp(since / 0.4) * Math.PI))); pen.Scale(1.1, 1.1); }
                        Shape(pen, P(-8, -4, 2, -36, 14, -36, 17, -24, 12, -8, 34, -8, 36, 4, 28, 30, -8, 30), ink); Shape(pen, P(-33, -4, -16, -4, -16, 30, -33, 30), ink, 3);
                    }
                    else
                    {
                        if (on) { pen.Translate(0, -32); pen.Rotate(Math.Sin(since * 24) * 0.5 * Math.Exp(-since * 2)); pen.Translate(0, 32); }
                        Shape(pen, P(-6, -38, 6, -38, 6, -24, -6, -24), ink, 3); Shape(pen, P(-31, 20, -20, 6, -19, -14, -10, -30, 10, -30, 19, -14, 20, 6, 31, 20), ink); Shape(pen, P(-9, 25, 9, 25, 5, 35, -5, 35), ink, 3);
                    }
                    pen.Restore();
                }
            }
            at += w + GAP;
        }
        // The pointer walks from one to the next and clicks.
        V from = (x + 260, y + 220); double q0 = rowAge - 0.35, step = FIRST - 0.35;
        V spot = from;
        for (int i = 0; i < spots.Count; i++) { double k = Clamp((rowAge - (i == 0 ? 0.35 : FIRST + EACH * (i - 1) + 0.25)) / (i == 0 ? step : EACH - 0.25)); k = k * k * (3 - 2 * k); spot = (Mix(spot.x, spots[i].x + 14, k), Mix(spot.y, spots[i].y + 12, k)); }
        double gone = Go((rowAge - (RowEnd - REST + 0.45)) / 0.4);
        if (q0 <= 0 || gone >= 1) return;
        double down = Enumerable.Range(0, row.Length).Max(i => Math.Max(0, 1 - Math.Abs(rowAge - FIRST - EACH * i) / 0.1));
        pen.SetTransform(u * (1.35 - 0.25 * down), spot.x * u, (spot.y + gone * 60) * u); pen.Alpha = Clamp(q0 / 0.15) * (1 - gone);
        var arrow = P(0, 0, 0, 52, 13, 41, 23, 62, 35, 56, 25, 36, 42, 36);
        pen.Soft(arrow, 2); pen.Stroke(INK, 10); Shape(pen, arrow, WHITE, 2); pen.Alpha = 1;
    }

    void Say(Pen pen, double w, double h, double u, double cx, double cy, double side, double top, bool tall)
    {
        double size = tall ? 54 : 48, max = tall ? 780 : 470; List<string> lines;
        while (true) // long text gets smaller
        {
            lines = Wrap(say, max, t => pen.Wide(t, size));
            if (size <= 22 || lines.Count <= 5 && (size <= 32 || say.Split(' ').Max(t => pen.Wide(t, size)) <= max)) break;
            size -= 2;
        }
        double line = size * 1.25, bw = Math.Max(120, Math.Min(max, lines.Max(t => pen.Wide(t, size)))) + 84, bh = lines.Count * line + 62, x, y; V tip;
        if (tall) { x = Clamp(cx - bw / 2, 40, w - 40 - bw); y = Math.Max(60, cy - top - 70 - bh); tip = (cx + 20, Math.Max(cy - top - 4, y + bh + 40)); }
        else if (cx > w * 0.6) { x = Math.Max(cx - side - 60 - bw, 40); y = Clamp(cy - bh * 0.5 - 90, 40, h - 40 - bh); tip = (cx - side * 0.92, cy + 10); }
        else { x = Math.Min(cx + side + 60, w - 40 - bw); y = Clamp(cy - bh * 0.5 - 90, 40, h - 40 - bh); tip = (cx + side * 0.92, cy + 10); }
        double s = Pop(sayAge) * (1 - Go((sayAge - SayEnd) / OUT));
        if (s < 0.01) return;
        pen.SetTransform(u * s, tip.x * u, tip.y * u); pen.Translate(-tip.x, -tip.y); // grows out of his mouth side
        var box = Box(x, y, bw, bh, 20); double mid = Clamp(tip.x, x + 60, x + bw - 60);
        var tail = tall ? P(mid - 34, y + bh - 10, mid + 34, y + bh - 10, tip.x, tip.y) : P(tip.x < x + bw / 2 ? x + 10 : x + bw - 10, y + bh * 0.5 - 6, tip.x < x + bw / 2 ? x + 10 : x + bw - 10, y + bh - 26, tip.x, tip.y);
        Shade(pen, box); Shape(pen, tail, WHITE, 3); Shape(pen, box, WHITE, 8);
        int left = (int)((sayAge - 0.15) * 45); // letters typed so far
        for (int i = 0; i < lines.Count && left > 0; i++) { string t = lines[i]; pen.Text(left < t.Length ? t.Substring(0, left) : t, x + 42, y + 31 + line * (i + 0.5) + size * 0.36, size, new Color(0.09f, 0.09f, 0.12f)); left -= t.Length; }
    }
}
