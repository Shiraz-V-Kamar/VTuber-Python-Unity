// Longer things the blocky one does: draw, read, watch, wear a headset, and peek or hide behind a door.
// Units and helpers as in Blocky.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

public partial class Blocky
{
    public static readonly (char key, string name)[] DOINGS = { ('D', "draw"), ('R', "read"), ('W', "watch"), ('C', "code"), ('T', "overthink"), ('G', "gloomy"), ('P', "peek"), ('H', "hide") }; // Ctrl + the letter
    public string Doing; // one of DOINGS or nothing; stays until switched off
    public bool Headset;
    public double LookX, LookY; // where the thing he watches is, -1..1
    double headK, drawK, readK, watchK, sketch, held, spent; int easel = 1, doodle; bool drawing;
    Drawing own; public Drawing Own { set { if (own == value) return; own = value; sketch = held = spent = 0; } } // draw this one and leave it on the easel; null: his own ideas, one after the other
    Drawing Sheet => own ?? IDEAS[doodle].it;
    public double Shift => -easel * (85 * Clamp(drawK) + 58 * Clamp(codeK)); // he makes room for the easel
    public double Room4 => JutsuOn ? 640 : codeK > 0.1 ? 630 : drawK > 0.1 || thinkK > 0.1 ? 560 : 0; // width he needs in a tall video
    const double EASEL_X = 250, EASEL_Y = 34;

    void UpdateThings(double dt)
    {
        int side = Side > 0.3 ? -1 : 1; // the easel stands towards the middle of the picture
        if (drawK < 0.05) easel = side;
        headK = Math.Max(0, Spring("headset", Headset ? 1 : 0, 200, 18));
        drawK = Math.Max(0, Spring("draw", Doing == "draw" && easel == side ? 1 : 0, 150, 20));
        readK = Math.Max(0, Spring("read", Doing == "read" && Held == null ? 1 : 0, 210, 19));
        watchK = Math.Max(0, Spring("watch", Doing == "watch" && Held == null ? 1 : 0, 210, 19));
        if (drawK < 0.05) { sketch = held = spent = 0; }
        else if (drawK > 0.9)
        {
            double whole = Length(Sheet.lines);
            spent += dt;
            if (sketch < whole) { double pace = Math.Max(130, whole / 6); if (drawing) sketch += dt * Math.Clamp((whole - sketch) / Math.Max(0.5, whole / pace - spent), pace, pace * 2.5); } // a full sheet takes 6 seconds; after a pose he hurries
            else if ((held += dt) > 2.2 && own == null) { held = sketch = spent = 0; doodle = (doodle + 1) % DOODLES.Length; } // a fresh sheet
        }
    }

    // Head and eyes while he is busy. Added to the live face.
    (double yaw, double pitch, double gx, double gy) Busy()
    {
        bool up = Math.Sin(clock * 0.8) + Math.Sin(clock * 0.37) > 1.05; // now and then he looks up at you
        if (Doing == "draw") return up ? (easel * 0.08, 0, 0, 0) : (easel * 0.34, -0.02, easel * 0.7, 0.1);
        if (Doing == "overthink") return Storm ? default : (Math.Sign(THOUGHTS[Newest].x) * 0.16, 0, Math.Sign(THOUGHTS[Newest].x) * 0.85, THOUGHTS[Newest].y / 160);
        if (Doing == "gloomy") return (Math.Sin(clock * 0.5) * 0.08, 0, 0, 0.55);
        if (Doing == "read" && Held == null) return up ? (0, 0.02, 0, 0) : (0, 0.15, clock * 0.5 % 1 * 1.3 - 0.65, 0.75); // eyes run along the lines
        if (Doing == "watch" && Held == null) return (LookX * 0.3, LookY * 0.12, LookX * 0.8, LookY * 0.8 - 0.1);
        return default;
    }

    // Where a free hand goes while he is busy; null: nothing to do for it.
    Arm BusyArm(int d)
    {
        if (Doing == "draw" && d == easel && (own == null || held < 0.2)) { // done: the hand goes away, so you can see it
            V tip = Sketch(null, Sheet.lines, sketch); return A(d * (EASEL_X - 52) + tip.x, EASEL_Y + 68 + tip.y, "pencil", 0, true); }
        if (Doing == "read") return A(d * 82, 226, "fist", d * -0.35, true);
        if (Doing == "overthink") return Storm ? A(d * 112, 34, "open", d * 0.25, true) : d > 0 ? A(40, 120, "fist", -0.6, true) : null; // chin in hand; then both hands to the head
        if (Doing != "watch") return null;
        if (d < 0) return A(-84, 226, "fist", 0.2, true);
        double q = clock % 3.6; // into the bucket, up to the mouth, rest
        return q < 0.7 ? A(-34, 176, "fist", -0.6, true) : q < 1.35 ? A(16, 108, "corn", -0.5, true) : A(20, 208, "fist", -0.5, true);
    }
    double Chew => Doing == "watch" && Held == null && clock % 3.6 is > 1.3 and < 2.9 ? Math.Abs(Math.Sin(clock * 9)) * 0.22 : 0;

    // ---------- headset ----------
    void DrawHeadset(Func<double, double, double, double, V, V> H, Color rgb)
    {
        double up = (1 - headK) * -90 + 4;
        V[] P(double z, params double[] n) => Pts(n).Select(q => H(q.x, q.y + up, z, 0, default)).ToArray();
        Fill(P(8, -150, -10, -152, -104, -108, -186, 0, -220, 108, -186, 152, -104, 150, -10, 132, -10, 130, -94, 86, -154, 0, -184, -86, -154, -130, -94, -132, -10), "#5a5568", 7);
        Fill(P(8, -60, -205, 0, -221, 60, -205, 56, -188, 0, -201, -56, -188), "#7b7590", 5); // padding on top
        foreach (int d in new[] { -1, 1 })
        {
            V[] C(params double[] n) => Pts(n).Select(q => H(d * q.x, q.y + up, 4, 0, default)).ToArray();
            Fill(C(112, -34, 126, -44, 126, 48, 112, 38), INK, 6); // cushion
            Fill(C(124, -40, 146, -46, 164, -26, 164, 28, 146, 50, 124, 44), d > 0 ? "#322e3e" : "#454054", 9);
            Fill(C(134, -22, 148, -26, 155, -14, 155, 16, 148, 28, 134, 24), rgb, 6);
        }
        Fill(P(14, -148, 40, -138, 42, -124, 74, -84, 92, -86, 102, -132, 82), "#7b7590", 4); // microphone
        Fill(P(24, -92, 82, -62, 84, -58, 98, -66, 108, -92, 106), INK, 7); Fill(P(24, -88, 86, -78, 86, -76, 102, -88, 102), rgb, 3);
    }

    // ---------- drawing, reading, watching ----------
    void DrawThings(double t, Color rgb, V body)
    {
        if (drawK > 0.02)
        {
            pen.Save(); pen.Translate(easel * EASEL_X, hop + EASEL_Y); pen.Scale(Clamp(drawK, 0, 1.1), Clamp(drawK, 0, 1.1));
            const string WOOD = "#9b664d", WOOD_D = "#6e4336";
            Fill(Pts(-8, -118, 8, -118, 8, -90, -8, -90), WOOD_D, 3);
            foreach (int d in new[] { -1, 1 }) Fill(Pts(d * 44, 90, d * 58, 90, d * 82, 338, d * 68, 338), d > 0 ? WOOD_D : WOOD, 3);
            Fill(Pts(-84, -94, 96, -94, 96, 104, -84, 104), new Color(0.1f, 0, 0.04f, 0.35f), 6);
            Fill(Pts(-92, -100, 92, -100, 92, 98, -92, 98), WOOD, 5); Fill(Pts(-84, -92, 84, -92, 84, 90, -84, 90), "#fbf3ea", 3);
            Fill(Pts(-100, 92, 100, 92, 100, 108, -100, 108), WOOD_D, 4);
            var sheet = Sheet; double wash = Clamp(held / 1.2); // the colors come in when the lines are done
            if (wash > 0 && sheet.color != null && hold <= 0.02) { pen.Alpha = wash; pen.Image(sheet.color, -sheet.w / 2, -1 - sheet.h / 2, sheet.w, sheet.h); pen.Alpha = 1; } // not while he holds up a picture: the pen has only one
            if (wash > 0 && sheet.fills != null) for (int i = 0; i < sheet.lines.Length; i++) if (sheet.fills[i] is { } c) { pen.M(sheet.lines[i][0]); foreach (var p in sheet.lines[i].Skip(1)) pen.L(p); pen.Z(); pen.Fill(Character.With(c, wash)); }
            Sketch(pen, sheet.lines, sketch, sheet.width);
            pen.Restore();
        }
        if (readK > 0.02)
        {
            pen.Save(); pen.Translate(body.x, body.y + Math.Sin(t * 1.5) * 1.5); pen.Scale(readK, readK);
            double turn = clock % 4.6 / 0.55; // a page goes over
            Fill(Pts(-78, -62, -40, -68, 0, -58, 40, -68, 78, -62, 78, -30, -78, -30), "#f3e6d8", 4); Fill(Pts(0, -58, 40, -68, 78, -62, 78, -30, 0, -30), "#dccabb", 4);
            if (turn < 1) { double x = Math.Cos(turn * Math.PI) * 74, y = -64 - Math.Sin(turn * Math.PI) * 34; Fill(Pts(0, -56, x, y, x, y + 40, 0, -20), WHITE, 3); }
            Fill(Pts(-86, -54, -5, -46, -5, 56, -86, 46), "#2f7f96", 5); Fill(Pts(86, -54, 5, -46, 5, 56, 86, 46), "#22606f", 5); Fill(Pts(-8, -47, 8, -47, 8, 57, -8, 57), "#184652", 2);
            Fill(Pts(22, -28, 70, -34, 70, -26, 22, -20), "#ffd166", 1); Fill(Pts(22, -10, 56, -14, 56, -8, 22, -4), "#ffd166", 1);
            Fill(Star(46, 20, 15), "#ffd166", 2);
            pen.Restore();
        }
        if (watchK > 0.02)
        {
            pen.Save(); pen.Translate(body.x - 40, body.y + 8); pen.Scale(watchK, watchK);
            foreach (var (x, y) in new[] { (-30.0, -46.0), (-8, -54), (16, -52), (34, -44), (-20, -60), (6, -66), (24, -60) }) { pen.Arc((x, y), 13); pen.Fill(y < -58 ? "#fff6dc" : "#f2dfae"); }
            Fill(Pts(-48, -42, 48, -42, 36, 46, -36, 46), WHITE, 5);
            for (int i = 0; i < 3; i++) { double a = -32 + i * 28, b = -24 + i * 21; Fill(Pts(a, -42, a + 14, -42, b + 10, 46, b, 46), rgb, 1); }
            Fill(Pts(-50, -46, 50, -46, 49, -36, -49, -36), "#e3d3d8", 3);
            pen.Restore();
        }
    }
    static V[] Star(double x, double y, double r) => Enumerable.Range(0, 10).Select(i => { double a = i * Math.PI / 5 - Math.PI / 2, k = i % 2 == 0 ? r : r * 0.45; return new V(x + Math.Cos(a) * k, y + Math.Sin(a) * k); }).ToArray();

    // Light of the film on face and glasses.
    Color Film { get { if (codeK > watchK) return new Color(0.55f, 0.8f, 1, (float)((0.7 + 0.08 * Math.Sin(clock * 3)) * Clamp(codeK))); int i = (int)(clock * 2.3) % 6; var c = new[] { "#7fb4ff", "#b7e3ff", "#6f8cff", "#d6b8ff", "#8fe0ff", "#5f7dff" }[i]; return Character.With(((Brush)c).a, (0.75 + 0.25 * Math.Sin(clock * 11)) * Clamp(watchK)); } }

    // Draws the first `upTo` units of the lines (pen may be null) and says where the pencil is.
    static V Sketch(Pen pen, V[][] lines, double upTo, double width = 5)
    {
        V at = lines[0][0];
        foreach (var line in lines)
        {
            double jump = Far(at, line[0]) / 2.5; // the pencil moves faster through the air
            if (upTo <= jump) return jump < 1e-6 ? at : (Mix(at.x, line[0].x, upTo / jump), Mix(at.y, line[0].y, upTo / jump));
            upTo -= jump; at = line[0]; pen?.M(at);
            bool end = false;
            for (int i = 1; i < line.Length && !end; i++)
            {
                double l = Math.Max(Far(at, line[i]), 1e-6), k = Math.Min(1, upTo / l); end = k < 1; upTo -= l;
                at = (Mix(at.x, line[i].x, k), Mix(at.y, line[i].y, k)); pen?.L(at);
            }
            pen?.Stroke("#2a1a28", width);
            if (end) return at;
        }
        return at;
    }
    static double Far(V a, V b) => Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));
    static double Length(V[][] lines) { double sum = 0; V at = lines[0][0]; foreach (var l in lines) { sum += Far(at, l[0]) / 2.5; for (int i = 1; i < l.Length; i++) sum += Far(l[i - 1], l[i]); at = l[^1]; } return sum; }
    static V[] Close(V[] p) => p.Append(p[0]).ToArray();
    static readonly V[][][] DOODLES =
    {
        new[] { Pts(-44, -14, -58, -34, -46, -52, -30, -46, -22, -68, 0, -56, 18, -70, 30, -50, 50, -52, 54, -28, 44, -12), Pts(-42, -14, -30, -30, -10, -16, 6, -36, 26, -18, 42, -12), Pts(-44, -14, -40, 34, -18, 58, 18, 58, 40, 34, 44, -12), // himself
            Close(Pts(-32, -10, -6, -10, -6, 12, -32, 12)), Close(Pts(6, -10, 32, -10, 32, 12, 6, 12)), Pts(-6, -1, 6, -1), Pts(-18, -2, -18, 5), Pts(19, -2, 19, 5), Pts(-40, 20, -20, 24, 0, 18, 20, 24, 40, 20), Pts(-14, 34, 0, 41, 15, 33) },
        new[] { Close(Pts(0, -74, 20, -44, 20, 22, -20, 22, -20, -44)), Pts(-20, -4, -42, 24, -42, 40, -20, 22), Pts(20, -4, 42, 24, 42, 40, 20, 22), Close(Pts(0, -36, 10, -26, 0, -16, -10, -26)), Pts(-12, 30, -4, 62, 0, 40, 6, 66, 12, 30), // rocket
            Close(Star(-58, -46, 14)), Close(Star(58, -20, 11)) },
        new[] { Pts(-44, 8, -46, -56, -22, -36, 22, -36, 46, -56, 44, 8, 26, 38, -26, 38, -44, 8), Pts(-20, -12, -20, 0), Pts(20, -12, 20, 0), Close(Pts(-6, 10, 6, 10, 0, 17)), Pts(-14, 26, 0, 18, 14, 26), Pts(-30, 12, -62, 6), Pts(-30, 20, -60, 26), Pts(30, 12, 62, 6), Pts(30, 20, 60, 26) }, // cat
    };

    public static readonly (string name, Drawing it)[] IDEAS = new[] { "me", "rocket", "cat" }.Select((n, i) => (n, new Drawing(DOODLES[i]))).ToArray(); // his own ones

    // ---------- the door ----------
    public enum Spot { Stage, Peek, Hide }
    public Spot Place;
    public bool Away => stageK < 1; // on his way, or at the door
    public int DoorSide = 1; // side of the picture, -1 left
    double stageK = 1, doorK, openK, outK; // on the stage, door in the picture, door open, he leans out; all 0..1, one after the other
    public bool OnStage => stageK > 0;
    public double Leaving => Soft(1 - stageK); public double Door => Soft(doorK); public double Out => Soft(outK);
    public bool Seen => OnStage || openK > 0.03 || outK > 0;
    public bool Settled => Place == Spot.Stage ? stageK == 1 : Place == Spot.Peek ? outK == 1 : doorK == 1 && openK == 0;
    public const double DOOR_W = 330;
    static double Soft(double k) => k * k * (3 - 2 * k);

    // One step along the way to Place. side: where the door should be. Says "open" or "shut" when the door starts to move.
    public string Travel(double dt, int side)
    {
        double Go(double x, bool on, double sec) => Clamp(x + (on ? dt : -dt) / sec);
        if (stageK == 1 || doorK == 0) DoorSide = side;
        bool door = Place != Spot.Stage && DoorSide == side, peek = door && Place == Spot.Peek; double was = openK;
        stageK = Go(stageK, Place == Spot.Stage && doorK == 0, 0.5);
        doorK = Go(doorK, door && stageK == 0 || openK > 0, 0.35);
        openK = Go(openK, peek && doorK == 1 || outK > 0, 0.3);
        outK = Go(outK, peek && openK > 0.6, 0.35);
        return was == 0 && openK > 0 ? "open" : was > 0 && openK == 0 ? "shut" : null;
    }

    // Door units: x = 0 at the inner post, growing towards the edge of the picture.
    public void DoorBack(Pen pen, Color rgb)
    {
        this.pen = pen; accent = rgb; if (Paper) { PaperDoorBack(); return; }
        Fill(Pts(-60, 366, 420, 366, 420, 392, -40, 392), new Color(0.08f, 0, 0.04f, 0.4f), 8);
        Fill(Pts(-34, -322, 420, -322, 420, 378, -34, 378), "#d8c8cf", 4);
        Fill(Pts(-34, -322, -22, -310, -22, 378, -34, 378), "#f7ecee", 1); Fill(Pts(-34, -322, 420, -322, 420, -310, -22, -310), "#f7ecee", 1);
        Fill(Pts(0, -290, DOOR_W, -290, DOOR_W, 374, 0, 374), "#140c18", 1);
        Fill(Pts(0, 300, DOOR_W, 300, DOOR_W, 374, 0, 374), "#21131f", 1);
    }
    public void DoorFront(Pen pen, Color rgb)
    {
        this.pen = pen; accent = rgb; if (Paper) { PaperDoorFront(Soft(openK), openK > 0 ? 0 : Math.Sin(clock * 47) * open * 3); return; }
        double dim = 0.55 * (1 - Out); if (dim > 0.01) { pen.Rect(0, -290, DOOR_W, 664); pen.Fill(new Color(0.06f, 0.03f, 0.08f, (float)dim)); } // darker further in
        double o = Soft(openK), rattle = openK > 0 ? 0 : Math.Sin(clock * 47) * open * 3, x = o * 138 + rattle, r = DOOR_W;
        V D(double u, double v) => (Mix(x, r, u), Mix(Mix(-290, 374, v) + (v - 0.45) * 52 * o, Mix(-290, 374, v), u)); // the free edge comes towards you
        V[] Board(double u0, double v0, double u1, double v1) => new[] { D(u0, v0), D(u1, v0), D(u1, v1), D(u0, v1) };
        Fill(Board(0, 0, 1, 1), "#5b3a4e", 3);
        foreach (var (v0, v1) in new[] { (0.07, 0.44), (0.55, 0.93) }) { Fill(Board(0.15, v0, 0.86, v1), "#432a3b", 3); Fill(Board(0.2, v0 + 0.03, 0.81, v1 - 0.03), "#6b465c", 3); }
        if (o > 0.01) { V a = D(0, 0), b = D(0, 1); Fill(new V[] { (a.x - 12 * o, a.y + 3), a, b, (b.x - 12 * o, b.y - 3) }, "#8a6078", 2); }
        V k = D(0.075, 0.5); pen.Arc((k.x + 2, k.y + 4), 12); pen.Fill(new Color(0, 0, 0, 0.3f)); pen.Arc(k, 12); pen.Fill("#ffd166"); pen.Arc((k.x - 3, k.y - 4), 4); pen.Fill("#fff0c2");
        if (outK > 0.35) for (int i = 0; i < 4; i++) { double y = 88 + i * 17, l = (i is 0 or 3 ? 24 : 30) * Clamp((outK - 0.35) * 3); Fill(Pts(x - 18, y, x + l - 6, y - 1, x + l - 6, y + 14, x - 18, y + 15), i % 2 == 0 ? SKIN : "#b17450", 6); } // his fingers on the edge
    }
}
