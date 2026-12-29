// What goes on inside him: coding, music, too many thoughts, low days, and a social battery.
// Units and helpers as in Blocky.cs. Mood swings are in Studio.cs, because moods live there.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

public partial class Blocky
{
    public static readonly (char key, string name)[] SWITCHES = { ('L', "music"), ('S', "swings"), ('B', "battery") }; // Ctrl + the letter; they mix with everything
    public bool Music, Social;
    public double Lasts = 60, Energy = 1; // Lasts: seconds of talking until it is empty. // social battery, 0..1
    public bool Drained { get; private set; } // hood up until he is half full again
    public bool Words => codeK > 0.02 || thinkK > 0.02 || batteryK > 0.02; // text in the picture: do not mirror it
    double musicK, codeK, thinkK, gloomK, batteryK, typed, thought; int program;

    static readonly string[][] PROGRAMS =
    {
        new[] { "while (awake)", "{", "  think();", "  overthink();", "}", "// TODO: sleep" },
        new[] { "if (people > 2)", "{", "  battery -= 50;", "  GoHome();", "}", "// works for me" },
        new[] { "try { Sleep(); }", "catch (Idea i)", "{", "  Start(i);", "}", "// never finish" },
    };
    static readonly (double x, double y, string text)[] THOUGHTS =
        { (212, -138, "what if..."), (-212, -138, "but why?"), (218, -62, "or maybe..."), (-220, -58, "did I say\nthat?"), (214, 22, "no wait"), (-214, 26, "what if\nnot?") };
    const double EVERY = 1.25, STORM = 1.5; // seconds per thought; then they all shake and pop
    static readonly string LETTERS = string.Concat(PROGRAMS.SelectMany(p => p).Concat(THOUGHTS.Select(q => q.text)).Append("social").SelectMany(q => q).Where(c => c != '\n').Distinct());

    void UpdateMind(double dt, bool talking)
    {
        double K(string id, bool on) => Math.Max(0, Spring(id, on ? 1 : 0, 190, 20));
        musicK = K("music", Music); codeK = K("code", Doing == "code"); thinkK = K("think", Doing == "overthink"); gloomK = K("gloom", Doing == "gloomy"); batteryK = K("battery", Social);
        thought = Doing == "overthink" ? (thought + dt) % (THOUGHTS.Length * EVERY + STORM + 0.8) : 0;
        if (codeK < 0.05) typed = 0;
        else if (Doing == "code" && (typed += dt * 13) > PROGRAMS[program].Sum(l => l.Length) + 34) { typed = 0; program = (program + 1) % PROGRAMS.Length; }
        // alone it fills, among people it drains, talking drains it faster
        double alone = Place == Spot.Hide ? 1 / 8.0 : Doing is "read" or "draw" or "code" || Music ? 1 / 60.0 : -1 / Lasts / (talking ? 1 : 3);
        Energy = Social ? Clamp(Energy + alone * dt) : 1;
        Drained = Social && (Energy <= 0.02 || Drained && Energy < 0.5);
    }

    bool Storm => Doing == "overthink" && thought > THOUGHTS.Length * EVERY && thought < THOUGHTS.Length * EVERY + STORM;

    // What his state adds to the mood.
    Pose Inner(Pose m)
    {
        double beat = clock * Math.PI * 2 * 1.6, nod = musicK * Math.Pow(Math.Abs(Math.Sin(beat / 2)), 2);
        bool low = Doing == "gloomy", over = Doing == "overthink", bliss = Music && Doing == null && clock % 9 < 5;
        return new Pose
        {
            yaw = m.yaw, cock = m.cock + (over ? 0.6 : 0), shake = m.shake + (Storm ? 1.2 : 0),
            pitch = m.pitch + nod * 0.13 + (low ? 0.13 : 0) + (Drained ? 0.08 : 0), roll = m.roll + musicK * Math.Sin(beat / 4) * 0.07 + (low ? 0.05 : 0),
            lean = m.lean + musicK * Math.Sin(beat / 4) * 0.22, bow = m.bow + (low ? 0.2 : 0) + (Drained ? 0.1 : 0),
            smile = m.smile + (low ? -0.7 : 0) + (over ? -0.25 : 0) + (bliss ? 0.35 : 0), brow = m.brow + (low ? -0.8 : 0) + (over ? -0.4 : 0),
            eye = m.eye ?? (low ? "sad" : Drained ? "flat" : Storm ? "tiny" : bliss ? "closed" : null), mark = m.mark, mouth = m.mouth ?? (Storm ? "wavy" : null),
        };
    }

    int Newest => Math.Min((int)(thought / EVERY), THOUGHTS.Length - 1);

    void DrawNotes(double t, Color rgb)
    {
        if (musicK < 0.02) return;
        for (int i = 0; i < 4; i++)
        {
            double q = (t * 0.32 + i * 0.25) % 1, d = codeK > 0.3 ? -easel : i % 2 == 0 ? -1 : 1, x = d * (168 + q * 34 + Math.Sin(t * 2.4 + i) * 9), y = -6 - q * 190;
            pen.Save(); pen.Alpha = Clamp(q * 6) * Clamp((1 - q) * 3) * Clamp(musicK); pen.Translate(x, y); pen.Rotate(Math.Sin(t * 2 + i) * 0.2); pen.Scale(1.15, 1.15);
            Brush c = i < 2 ? WHITE : (Brush)Color.Lerp(rgb, Color.white, 0.45f);
            Fill(Pts(3, -36, 8, -36, 8, 0, 3, 0), c, 1);
            if (i % 2 == 0) Fill(Pts(4, -36, 9, -36, 22, -24, 20, -12, 15, -20, 6, -24), c, 2);
            else { Fill(Pts(3, -36, 32, -42, 32, -32, 3, -26), c, 1); Fill(Pts(27, -40, 32, -40, 32, -6, 27, -6), c, 1); pen.Ellipse((23, -5), 10, 7, -0.35); pen.Fill(c); }
            pen.Ellipse((-1, 0), 10, 7, -0.35); pen.Fill(c);
            pen.Restore();
        }
    }

    // The lid hides his hands; the code floats beside him, because we only see the back of the laptop.
    void DrawLaptop(double t, Color rgb)
    {
        if (codeK < 0.02) return;
        pen.Save(); pen.Translate(0, hop + (1 - Math.Min(desk, codeK)) * 420);
        Fill(Pts(-100, 228, 100, 228, 106, 238, -106, 238), "#8d879c", 3);
        Fill(Pts(-92, 152, 92, 152, 98, 230, -98, 230), "#4b4759", 8); Fill(Pts(8, 152, 92, 152, 98, 230, 30, 230), "#3d394a", 8);
        double glow = 0.8 + 0.2 * Math.Sin(t * 2);
        pen.Glow((0, 191), 60, rgb, 0.35 * glow);
        foreach (int d in new[] { -1, 1 }) Fill(Flip(Pts(17, 176, 23, 176, 38, 191, 23, 206, 17, 206, 30, 191), d), rgb, 1);
        Fill(Pts(4, 174, 10, 174, -4, 208, -10, 208), WHITE, 1);
        pen.Restore();

        pen.Save(); pen.Translate(easel * 248, hop - 18 + Math.Sin(t * 1.3) * 4); pen.Scale(Clamp(codeK, 0, 1.05), Clamp(codeK, 0, 1.05));
        Fill(Pts(-80, -86, 88, -86, 88, 92, -80, 92), new Color(0.1f, 0, 0.04f, 0.35f), 10);
        Fill(Pts(-86, -92, 82, -92, 82, 84, -86, 84), "#17141f", 10); Fill(Pts(-86, -92, 82, -92, 82, -70, -86, -70), "#2c2838", 8);
        for (int i = 0; i < 3; i++) { pen.Arc((-74 + i * 13, -81), 4); pen.Fill(i == 0 ? "#ff5f6b" : i == 1 ? "#ffd166" : "#7ddf8c"); }
        double left = typed, y = -46, cx = -76, cy = y;
        foreach (string line in PROGRAMS[program])
        {
            if (left <= 0) break;
            string s = line.Substring(0, (int)Math.Min(line.Length, left)); left -= line.Length;
            int gap = line.Length - line.TrimStart().Length; double x = -76 + gap * 8; s = s.TrimStart();
            pen.Text(s, x, y, 18, (Brush)(line.StartsWith("//") ? "#7ddf8c" : gap > 0 ? "#8fd0ff" : line.Length == 1 ? "#f7ecee" : "#ff9aa5") is { } b ? b.a : Color.white);
            cx = x + pen.Wide(s, 18) + 2; cy = y; y += 23;
        }
        if (t % 0.9 < 0.55) { pen.Rect(cx, cy - 14, 3, 17); pen.Fill(WHITE); }
        pen.Restore();
    }

    void DrawThoughts(double t)
    {
        if (thinkK < 0.02) return;
        double end = THOUGHTS.Length * EVERY, pop = Clamp((thought - end - STORM) / 0.18);
        for (int i = 0; i < THOUGHTS.Length; i++)
        {
            double born = thought - i * EVERY; if (born <= 0 || pop >= 1) continue;
            var (x, y, text) = THOUGHTS[i]; var lines = text.Split('\n'); double k = Clamp(born / 0.25), wild = Storm ? 4 : 0; k = k * (1 + Math.Sin(k * Math.PI) * 0.18) * (1 + pop * 0.35) * Clamp(thinkK);
            double w = lines.Max(l => pen.Wide(l, 19)) / 2 + 13, h = lines.Length * 11 + 9;
            foreach (var (a, r) in new[] { (0.36, 6.0), (0.2, 9.0) }) if (Math.Abs(x) * (1 - a) > 140) { pen.Arc((x * (1 - a), y + 30 * a + h), r * k); pen.Fill(Character.With(((Brush)WHITE).a, 1 - pop)); }
            pen.Save(); pen.Translate(x + Math.Sin(t * 1.6 + i * 2) * 4 + Math.Sin(t * 50 + i) * wild, y + Math.Cos(t * 1.3 + i) * 4 + Math.Cos(t * 57 + i) * wild); pen.Scale(k, k); pen.Alpha = 1 - pop;
            Fill(Pts(-w + 4, -h + 5, w + 4, -h + 5, w + 4, h + 5, -w + 4, h + 5), new Color(0.1f, 0, 0.04f, 0.3f), 13);
            Fill(Pts(-w, -h, w, -h, w, h, -w, h), WHITE, 13);
            for (int n = 0; n < lines.Length; n++) pen.Text(lines[n], -pen.Wide(lines[n], 19) / 2, 7 + (n - (lines.Length - 1) / 2.0) * 21, 19, ((Brush)INK).a);
            pen.Restore();
        }
    }

    void DrawCloud(double t)
    {
        if (gloomK < 0.02) return;
        double x0 = Math.Sin(t * 0.7) * 10, y0 = -230 - (1 - gloomK) * 120, a = Clamp(gloomK);
        for (int i = 0; i < 16; i++) // rain, only on him
        {
            double q = (t * (0.9 + i % 3 * 0.12) + i * 0.377) % 1, x = x0 - 118 + i * 15.7, y = y0 + 34 + q * 560;
            Fill(Pts(x - 2.4, y, x + 2.4, y, x + 1.4, y + 32, x - 3.4, y + 32), new Color(0.66f, 0.8f, 1, (float)(0.8 * a * Clamp((1 - q) * 5))), 1);
        }
        pen.Save(); pen.Translate(x0, y0); pen.Alpha = a;
        foreach (var (dy, c) in new[] { (7.0, "#4b5068"), (0.0, "#717892") })
        {
            foreach (var (x, y, r) in new[] { (-84.0, 8.0, 27.0), (-44, -8, 35), (6, -14, 40), (54, -4, 34), (92, 10, 25) }) { pen.Arc((x, y + dy), r); pen.Fill(c); }
            Fill(Pts(-108, 4 + dy, 114, 4 + dy, 108, 35 + dy, -102, 35 + dy), c, 12);
        }
        foreach (var (x, y, r) in new[] { (-48.0, -16.0, 20.0), (2, -24, 24) }) { pen.Arc((x, y), r); pen.Fill("#8a91ab"); }
        pen.Restore();
    }

    // Drawn apart from him, so it stays in the picture while he hides.
    public void DrawBattery(Pen pen, Color rgb)
    {
        this.pen = pen;
        double side = Spring("batteryAt", Away ? -DoorSide * (Place == Spot.Hide ? 0.3 : 1) : easel, 60, 16); if (batteryK < 0.02) return; accent = rgb; if (Paper) { PaperBattery(side); return; }
        bool low = Energy < 0.2; double k = Clamp(batteryK, 0, 1.1) * (low ? 1 + Math.Sin(clock * 9) * 0.05 : 1);
        pen.Save(); pen.Ready(LETTERS); pen.Translate(side * 186, -206); pen.Scale(k, k);
        Brush c = Energy > 0.5 ? "#7ddf8c" : low ? "#ff5f6b" : "#ffd166";
        Fill(Pts(-37, -14, 43, -14, 43, 22, -37, 22), new Color(0.1f, 0, 0.04f, 0.35f), 8);
        Fill(Pts(38, -8, 47, -8, 47, 8, 38, 8), WHITE, 3); Fill(Pts(-40, -18, 40, -18, 40, 18, -40, 18), WHITE, 8); Fill(Pts(-35, -13, 35, -13, 35, 13, -35, 13), "#1b1722", 5);
        int full = (int)Math.Ceiling(Energy * 5 - 0.001);
        for (int i = 0; i < 5; i++) if (i < full && !(full == 1 && clock % 0.8 > 0.5)) Fill(Pts(-31 + i * 12.6, -9, -20.5 + i * 12.6, -9, -20.5 + i * 12.6, 9, -31 + i * 12.6, 9), c, 2);
        pen.Text("social", -pen.Wide("social", 17) / 2, 37, 17, ((Brush)WHITE).a);
        pen.Restore();
    }
}
