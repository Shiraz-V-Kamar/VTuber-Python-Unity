// The small blocky character: flat shapes, no outlines, big springy poses. Your face and hands drive it; keys play poses on top.
// Units: head centre = 0,0 and about 600 from hair to shoes.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

public partial class Blocky
{
    public class Arm { public double x, y, angle; public string kind = "fist"; public bool front; public int flip = 1; public double size = 1; } // flip -1: thumb on the other side
    // What a mood or a pose adds to the live face. Angles in radians, the rest about -1..1.
    public class Pose
    {
        public double yaw, pitch, roll, smile, brow, cock, gx, gy, lean, hop, shake, open, blush, pale, bow, zoom = 1, sec = 1.9;
        public double x, lift, spin, near = 1, stretch = 1, head = 1, eyes = 1; // only in your own poses, see Moves.cs
        public Func<double, Pose> At; // your own: how he stands t seconds after the start
        public string eye, mark, mouth; // mouth: only while you are not talking
        public string[] fx = { }; // particle effects that go off with the key
        public Func<double, (Arm L, Arm R)> Hands; // hands that change on the way, instead of L and R
        public Arm L, R; // left and right side of the picture
        public Func<double, (double lx, double ly, double la, double rx, double ry, double ra, double roll, double lean, double hop)> Move; // extra motion over time
    }
    static Arm A(double x, double y, string kind, double angle = 0, bool front = false) => new() { x = x, y = y, kind = kind, angle = angle, front = front };

    public static readonly (char key, string name, Pose pose)[] POSES = new (char key, string name, Pose pose)[]
    {
        ('a', "wave", new Pose { L = A(-190, 60, "open", -0.2), smile = 0.7, roll = 0.09, lean = 0.12, Move = q => (Math.Sin(q * 13) * 12, 0, Math.Sin(q * 13) * 0.32, 0, 0, 0, 0, 0, 0) }),
        ('s', "point", new Pose { yaw = 0.45, roll = -0.06, lean = -0.15, smile = 0.3, cock = 1, gx = 0.5, zoom = 1.25, R = A(150, 120, "point", 0.9, true) }),
        ('d', "cheer", new Pose { eye = "happy", mark = "spark", smile = 0.8, roll = 0.1, pitch = -0.1, hop = 1, zoom = 1.1, L = A(-92, 104, "fist", 0.2, true), R = A(92, 104, "fist", -0.2, true) }),
        ('j', "think", new Pose { eye = "flat", mark = "?", roll = -0.13, yaw = -0.35, cock = 1.2, gx = -0.4, gy = -0.5, zoom = 1.25, sec = 2.6, L = A(-44, 142, "fist", 0.5, true) }),
        ('k', "shock", new Pose { eye = "wide", mark = "!", smile = -0.2, pitch = -0.18, open = 0.55, hop = 0.6, L = A(-200, 40, "open", -0.5), R = A(200, 40, "open", 0.5) }),
        ('l', "angry", new Pose { eye = "angry", mark = "anger", brow = 1, smile = -0.6, pitch = 0.14, shake = 1, zoom = 1.3, L = A(-120, 170, "fist", -0.4, true), R = A(120, 170, "fist", 0.4, true) }),
        ('p', "peace", new Pose { eye = "happy", mark = "spark", smile = 0.8, roll = 0.1, cock = 0.5, zoom = 1.1, sec = 2.4, R = A(158, 40, "peace", 0.18, true) }),
        ('b', "dance", new Pose { eye = "happy", smile = 0.7, sec = 5, L = A(-150, 110, "fist"), R = A(150, 110, "fist"), Move = q => {
            double s = Math.Sin(q * 7.5); return (s * 26, s * 62, -0.2, s * 26, -s * 62, 0.2, s * 0.13, s * 0.5, Math.Abs(Math.Cos(q * 7.5)) * 18); }, fx = new[] { "music" } }),
        // second set: capital letter = hold Shift
        ('A', "clap", new Pose { eye = "happy", smile = 0.8, pitch = -0.05, zoom = 1.1, sec = 2.6, L = A(-24, 150, "open", 0.3, true), R = A(24, 150, "open", -0.3, true), fx = new[] { "confetti" },
            Move = q => { double s = Math.Abs(Math.Sin(q * 10)); return (-s * 52, s * 6, -s * 0.2, s * 52, s * 6, s * 0.2, 0, 0, s * 6); } }),
        ('S', "shrug", new Pose { eye = "flat", mark = "?", smile = -0.25, roll = 0.14, brow = -0.5, cock = 0.8, L = A(-176, 130, "open", -1.1), R = A(176, 130, "open", 1.1) }),
        ('D', "laugh", new Pose { eye = "happy", mark = "ha", smile = 1, open = 0.85, pitch = -0.14, sec = 2.8, zoom = 1.15, L = A(-34, 196, "fist", 1.1, true), R = A(150, 96, "fist", 0.2, true),
            Move = q => { double s = Math.Abs(Math.Sin(q * 12)); return (0, -s * 5, 0, s * 10, s * 44, 0, Math.Sin(q * 6) * 0.07, 0, s * 10); } }),
        ('J', "idea", new Pose { mark = "bulb", smile = 0.6, brow = -0.4, gy = -0.6, gx = 0.4, hop = 0.7, roll = 0.06, zoom = 1.1, R = A(152, 62, "point", 0.08, true) }),
        ('K', "blown", new Pose { eye = "wide", open = 0.9, smile = -0.1, pitch = -0.12, shake = 0.8, sec = 2.4, L = A(-168, -6, "open", -0.45, true), R = A(168, -6, "open", 0.45, true), fx = new[] { "poof", "bolts" } }),
        ('L', "cry", new Pose { eye = "cry", mark = "gloom", smile = -0.9, open = 0.3, brow = -1, pitch = 0.1, sec = 3.2, zoom = 1.15, L = A(-104, 92, "fist", 0.3, true), R = A(104, 92, "fist", -0.3, true), fx = new[] { "rain" },
            Move = q => { double s = Math.Sin(q * 16); return (0, s * 3, 0, 0, -s * 3, 0, s * 0.015, 0, 0); } }),
        ('P', "thumbs", new Pose { mark = "spark", smile = 0.9, cock = 0.7, roll = -0.07, hop = 0.5, zoom = 1.15, sec = 2.2, R = new Arm { x = 146, y = 112, kind = "thumb", angle = -Math.PI / 2, front = true, flip = -1 } }),
        ('B', "cool", new Pose { eye = "cool", smile = 0.5, roll = -0.09, cock = 1, pitch = -0.06, zoom = 1.15, sec = 3, R = A(140, 40, "point", -0.95, true) }),
        ('N', "nap", new Pose { eye = "closed", mark = "z", pitch = 0.2, roll = 0.17, open = 0.12, sec = 5, Move = q => (0, 0, 0, 0, 0, 0, Math.Sin(q * 1.6) * 0.05, Math.Sin(q * 1.6) * 0.12, 0) }),
        ('H', "facepalm", new Pose { eye = "closed", mark = "sweat", smile = -0.6, pitch = 0.16, roll = -0.08, sec = 2.4, zoom = 1.15, R = A(36, -8, "open", -0.45, true), Move = q => (0, 0, 0, 0, 0, 0, Math.Sin(q * 9) * 0.05, 0, 0) }),
        // faces: Shift + 1 to 8. The keys are what a US keyboard types for those.
        ('!', "wink", new Pose { eye = "wink", mark = "glint", smile = 0.9, open = 0.3, cock = -0.6, roll = 0.12, yaw = -0.1, zoom = 1.25, sec = 1.8 }),
        ('@', "cringe", new Pose { eye = "squint", mark = "sweat", mouth = "teeth", brow = -0.9, yaw = -0.32, roll = -0.1, pitch = -0.06, lean = -0.3, gx = -0.5, shake = 0.35, zoom = 1.3, sec = 3 }),
        ('#', "nervous", new Pose { eye = "dart", mark = "drops", mouth = "wavy", brow = -0.9, pitch = 0.06, shake = 0.5, zoom = 1.25, sec = 4, L = A(-30, 196, "fist", 0.5, true), R = A(30, 196, "fist", -0.5, true),
            Move = q => { double s = Math.Sin(q * 11); return (s * 5, s * 4, 0, s * 5, -s * 4, 0, 0, 0, 0); } }),
        ('$', "blush", new Pose { eye = "shy", mark = "heart", mouth = "wavy", smile = 0.4, brow = -0.8, blush = 1, roll = -0.13, pitch = 0.12, gx = 0.7, gy = 0.5, zoom = 1.25, sec = 4, L = A(-26, 204, "point", 0.75, true), R = A(26, 204, "point", -0.75, true),
            Move = q => { double s = Math.Abs(Math.Sin(q * 4)) * 10; return (-s, 0, 0, s, 0, 0, Math.Sin(q * 2.5) * 0.04, Math.Sin(q * 2.5) * 0.15, 0); } }),
        ('%', "scared", new Pose { eye = "tiny", mark = "gloom", mouth = "chatter", brow = -1, pale = 1, pitch = 0.08, shake = 1.7, zoom = 1.25, sec = 3.5, L = A(-74, 128, "fist", 0.35, true), R = A(74, 128, "fist", -0.35, true) }),
        ('^', "bored", new Pose { eye = "sleepy", mark = "...", mouth = "line", roll = 0.2, pitch = 0.08, yaw = 0.12, gy = 0.3, zoom = 1.2, sec = 5, R = A(88, 112, "fist", -0.3, true), Move = q => (0, 0, 0, 0, Math.Sin(q * 1.5) * 4, 0, Math.Sin(q * 1.5) * 0.03, 0, 0) }),
        ('&', "proud", new Pose { eye = "arch", mark = "spark", mouth = "smirk", brow = -0.3, pitch = -0.24, roll = -0.05, hop = 0.35, zoom = 1.1, sec = 3.2, R = A(36, 172, "fist", -0.7, true), Move = q => (0, 0, 0, q < 0.7 ? Math.Abs(Math.Sin(q * 9)) * 26 : 0, 0, 0, 0, 0, 0) }), // thumps his chest
        ('*', "confused", new Pose { eye = "odd", mark = "??", mouth = "wavy", cock = 1.6, gx = 0.2, gy = -0.3, zoom = 1.2, sec = 3.6, L = A(-128, -34, "point", 0.75, true),
            Move = q => (Math.Sin(q * 14) * 7, Math.Cos(q * 14) * 5, 0, 0, 0, 0, Math.Sin(q * 2.4) * 0.15, 0, 0) }),
        // presenter: arrow keys point, Shift+C counts
        ('←', "point left", new Pose { yaw = -0.5, roll = 0.05, lean = -0.12, smile = 0.4, gx = -0.8, zoom = 1.05, sec = 3, L = A(-186, 100, "point", -1.5, true), Move = q => (Math.Sin(q * 9) * 7, 0, 0, 0, 0, 0, 0, 0, 0) }),
        ('→', "point right", new Pose { yaw = 0.5, roll = -0.05, lean = 0.12, smile = 0.4, gx = 0.8, zoom = 1.05, sec = 3, R = A(186, 100, "point", 1.5, true), Move = q => (0, 0, 0, Math.Sin(q * 9) * 7, 0, 0, 0, 0, 0) }),
        ('↑', "point up", new Pose { pitch = -0.2, roll = -0.06, smile = 0.4, gy = -1, gx = 0.4, zoom = 1, sec = 3, R = A(182, -30, "point", 0.1, true), Move = q => (0, 0, 0, 0, Math.Sin(q * 9) * 8, 0, 0, 0, 0) }),
        ('↓', "point down", new Pose { pitch = 0.16, smile = 0.4, gy = 0.9, zoom = 1, sec = 3, L = A(-64, 206, "point", Math.PI - 0.15, true), R = A(64, 206, "point", Math.PI + 0.15, true), Move = q => { double s = Math.Sin(q * 9) * 9; return (0, s, 0, 0, s, 0, 0, 0, 0); } }),
        ('①', "one", new Pose { mark = "1", smile = 0.3, roll = -0.05, cock = 0.5, zoom = 1.15, sec = 2.6, L = A(-158, 56, "point", -0.08, true) }),
        ('②', "two", new Pose { mark = "2", smile = 0.3, roll = 0.04, zoom = 1.15, sec = 2.6, L = A(-158, 56, "peace", -0.08, true) }),
        ('③', "three", new Pose { mark = "3", smile = 0.6, roll = -0.04, cock = 0.5, zoom = 1.15, sec = 2.6, L = A(-158, 56, "three", -0.08, true) }),
        // props and more gestures: Ctrl + 3 to 8 (1 and 2 are the desk and typing, which stay on)
        ('⑶', "coffee", new Pose { smile = 0.5, roll = -0.04, zoom = 1.15, sec = 4.6, R = A(92, 156, "mug", 0, true),
            Move = q => { double s = Clamp((q - 0.7) / 0.5) * Clamp((3.1 - q) / 0.5); return (0, 0, 0, -36 * s, -62 * s, -0.42 * s, -0.05 * s, 0, 0); } }),
        ('⑷', "phone", new Pose { pitch = 0.16, roll = 0.07, yaw = 0.12, smile = 0.25, gx = 0.45, gy = 0.9, cock = 0.4, zoom = 1.15, sec = 5, R = A(76, 168, "phone", -0.14, true), Move = q => (0, 0, 0, 0, Math.Sin(q * 2.2) * 3, Math.Sin(q * 2.2) * 0.03, 0, 0, 0) }),
        ('⑸', "stop", new Pose { eye = "flat", mouth = "line", brow = 0.7, pitch = -0.05, roll = -0.05, zoom = 1.2, sec = 2.4, R = new Arm { x = 104, y = 136, kind = "open", angle = 0.05, front = true, size = 1.55 } }),
        ('⑹', "shush", new Pose { eye = "flat", mark = "shh", mouth = "line", cock = 0.8, pitch = 0.05, roll = 0.06, zoom = 1.25, sec = 2.8, R = A(12, 128, "point", -0.04, true) }),
        ('⑺', "heart hands", new Pose { eye = "happy", mark = "heart", smile = 0.9, roll = 0.07, zoom = 1.15, sec = 3.4, L = new Arm { x = -46, y = 178, kind = "half", front = true, size = 1.25 }, R = new Arm { x = 46, y = 178, kind = "half", front = true, size = 1.25 }, fx = new[] { "hearts" },
            Move = q => { double s = Math.Sin(q * 6) * 4; return (0, -s, 0, 0, -s, 0, Math.Sin(q * 3) * 0.05, 0, 0); } }),
        ('⑻', "bow", new Pose { eye = "closed", smile = 0.3, bow = 1, pitch = 0.55, zoom = 1, sec = 2 }),
    }.Concat(JUTSU).ToArray();
    public static readonly string[] PROPS = { "desk", "typing", "coffee", "phone", "stop", "shush", "heart hands", "bow" }; // Ctrl + 1 to 8
    public const string FACES = "!@#$%^&*", ARROWS = "←→↑↓", COUNT = "①②③";
    static readonly Dictionary<string, Pose> MOODS = new()
    {
        ["calm"] = new(), ["joy"] = new() { eye = "happy", mark = "spark", smile = 0.5 }, ["smug"] = new() { eye = "flat", cock = 1.1, smile = 0.5, roll = -0.05 },
        ["rage"] = new() { eye = "angry", mark = "anger", brow = 1, smile = -0.5, shake = 0.5 }, ["sad"] = new() { eye = "sad", mark = "gloom", brow = -0.9, smile = -0.8, pitch = 0.12 },
        ["shock"] = new() { eye = "wide", mark = "!", smile = -0.2 }, ["love"] = new() { eye = "love", mark = "heart", smile = 0.7 }, ["void"] = new() { eye = "void", brow = 0.5 }, ["inferno"] = new() { eye = "angry", brow = 1, smile = -0.4, shake = 0.35, open = 0.25 }, ["zapped"] = new() { eye = "tiny", mouth = "chatter", brow = -0.8, shake = 1.8, L = A(-172, 96, "open", -0.6, true), R = A(172, 96, "open", 0.6, true) },
    };
    static readonly Pose NONE = new();

    Pose pose = NONE, mood = NONE;
    double age = 99, step, clock, markAge;
    string mark;
    double zoomShare = 1, poseOpen;
    public void Play(string name, double zoom = 1, double from = 0, double power = 1) { this.power = power; pose = Find(name) ?? NONE; age = from; zoomShare = zoom; playing = name; castDir = Side > 0.3 ? -1 : 1; }
    public void Still() { age = 99; sketch = held = spent = 0; } // no pose, a fresh sheet
    public bool TalkL, TalkR; // hands that move along with the voice
    public double Loud;

    // ---------- springs ----------
    readonly Dictionary<string, (double x, double v)> springs = new();
    double Spring(string id, double to, double k = 290, double c = 22)
    {
        var s = springs.TryGetValue(id, out var old) ? old : (to, 0);
        int n = Math.Max(1, (int)Math.Ceiling(step / 0.006)); double h = step / n;
        for (int i = 0; i < n; i++) { s.v += ((to - s.x) * k - s.v * c) * h; s.x += s.v * h; }
        springs[id] = s;
        return s.x;
    }
    V Lag(string id, double x, double y, double k, double c, double mx, double my) => (Clamp((Spring(id + "x", x, k, c) - x) * mx, -46, 46), Clamp((Spring(id + "y", y, k, c) - y) * my, -34, 34));

    // ---------- live + mood + pose ----------
    double yaw, pitch, roll, smile, brow, up, cock, gx, gy, lean, hop, open, round, wide, teeth, tongue, blinkL, blinkR, blush, pale, quiet;
    string eye, mouth;
    public double Zoom = 1;
    public bool Desk, Typing, Tap; // stay on until switched off; Tap: a key went down in this picture
    double desk, bow; int taps;
    public bool HoodUp, Horned, Haloed; double hoodK, hornK, haloK; // switches, and how far each one is out, 0..1
    public double Headroom => Math.Max(Math.Min(hatK, 1) * 0.55, Math.Max(Clamp(haloK), Clamp(gloomK))); // the halo and the cloud need space above him
    public double CardRoom => Paper ? Math.Max(Math.Max(34 * Clamp(haloK), 16 * Clamp(hornK)), 62 * Clamp(gloomK)) : 0; // on cards they are bigger
    public double Walk, Side; // steps to the side: speed; where he stands, -1..1 (he turns to the middle a bit)
    public Texture Held; // a picture in both hands
    Texture board; double boardW, boardH, hold;

    class Hold { public string kind = "fist", next = "fist"; public double since; public bool front; public double x, y, a, flip = 1, size = 1; }
    readonly Hold left = new(), right = new();

    // Shape of a tracked hand. Points as in Hands.cs.
    public static string Kind(P3[] p)
    {
        double D(int a, int b) => Math.Sqrt(Math.Pow(p[a].x - p[b].x, 2) + Math.Pow(p[a].y - p[b].y, 2) + Math.Pow(p[a].z - p[b].z, 2));
        bool Up(int k) => D(k + 3, 0) > D(k + 1, 0) * 1.15;
        bool i = Up(5), m = Up(9), r = Up(13), l = Up(17);
        if (!i && !m && !r && !l) return D(4, 5) > D(0, 9) * 0.6 ? "thumb" : "fist";
        return i && m && !r && !l ? "peace" : i && !m && !r && !l ? "point" : (i ? 1 : 0) + (m ? 1 : 0) + (r ? 1 : 0) + (l ? 1 : 0) >= 3 ? "open" : "fist";
    }

    public void Update(double dt, Face f, string moodName, double liveYaw, double livePitch, double liveRoll, double side, Hands hands, bool seen, bool camera)
    {
        step = dt; clock += dt; age += dt;
        if (moodName != moodWas) { moodWas = moodName; moodAge = 0; } moodAge += dt;
        mood = Moves.Find(moodName, true) is { } felt ? OfPosture(felt.At(moodAge)) : MOODS.TryGetValue(moodName, out var known) ? known : NONE; if (moodName != "calm") mood = Strong(mood, Power);
        bool on = Posing != null || age < pose.sec;
        var p = Posing != null ? OfPosture(Posing) : on ? Strong(pose.At?.Invoke(age) ?? pose, power) : NONE;
        var mo = on && p.eye != null ? NONE : mood; var u = Pulled != null ? OfPosture(Pulled) : NONE;
        if (Posing != null) { liveYaw = livePitch = liveRoll = side = 0; } // hold still
        UpdateMind(dt, f.open > 0.1); var m = on && p.eye != null ? NONE : Inner(mood); // a pose with its own face replaces the mood
        var mv = p.Move != null ? p.Move(age) : default;
        double S(string id, double v, double live = 0) => live + Spring(id, v);
        double head = on ? 0.6 : 1, wob = Math.Max(p.shake, m.shake); // you still steer the head a bit while a pose plays

        UpdateForms(dt, moodName); UpdateWorn(); var cast = Casting(); var (pl, pr) = PoseHands(p); if (!on && (mood.L ?? mood.R) != null) (pl, pr) = (mood.L, mood.R); pl = u.L ?? pl; pr = u.R ?? pr;
        UpdateThings(dt); var busy = on ? default : Busy(); double peek = -DoorSide * Out;
        yaw = S("yaw", m.yaw + p.yaw + u.yaw + cast.yaw + busy.yaw - Side * 0.14, liveYaw * head) + Math.Sin(clock * 39) * 0.03 * wob;
        hoodK = Math.Max(0, Spring("hood", HoodUp ? 1 : 0, 170, 17)); hornK = Math.Max(0, Spring("horn", Horned ? 1 : 0, 260, 17)); haloK = Math.Max(0, Spring("halo", Haloed ? 1 : 0, 120, 15));
        desk = Spring("desk", Desk ? 1 : 0, 170, 21); bow = S("bow", p.bow + m.bow + u.bow);
        bool typing = Typing && Desk && Held == null && (pl == null || pr == null); double beat = clock * 15, at = typing && Math.Sin(clock * 1.1) + Math.Sin(clock * 0.47) > -0.9 ? 1 : 0; // short pauses to think
        int tapped = (int)Math.Floor(beat / Math.PI); Tap = at > 0 && tapped != taps; taps = tapped;
        pitch = S("pitch", m.pitch + p.pitch + u.pitch + (typing && !on ? 0.1 : 0) + cast.pitch + busy.pitch, livePitch * head);
        roll = S("roll", m.roll + p.roll + u.roll + mv.roll + peek * 0.2, liveRoll * head) + Math.Sin(clock * 2.2) * 0.015 + Math.Sin(clock * 46) * 0.012 * wob;
        lean = S("lean", p.lean + m.lean + u.lean + mv.lean + peek * 0.8, Clamp(side * 0.5, -0.8, 0.8) + Walk * 0.45) + Math.Sin(clock * 1.6) * 0.03;
        double wild = Math.Max(1, Math.Max(Math.Abs(p.smile), Math.Abs(m.smile))), wilder = Math.Max(1, Math.Max(Math.Abs(p.brow), Math.Abs(m.brow))); smile = Clamp(S("smile", m.smile + p.smile, f.smile), -wild, wild);
        brow = Clamp(S("brow", m.brow + p.brow, f.browDown * 0.6), -wilder, wilder * 1.1); up = f.browUp + Loud * 0.5;
        cock = S("cock", m.cock + p.cock); gx = Clamp(S("gx", mo.gx + p.gx + busy.gx, f.gx), -1, 1); gy = Clamp(S("gy", mo.gy + p.gy + (typing && !on ? 0.75 : 0) + busy.gy, f.gy), -1, 1);
        hop = p.hop > 0 ? Math.Abs(Math.Sin(age * 9)) * 26 * p.hop * Math.Exp(-age * 0.9) : mv.hop;
        hop = Spring("hop", Math.Max(hop, Math.Abs(Math.Sin(clock * 13)) * 20 * Math.Min(1, Math.Abs(Walk) * 1.6)), 2500, 90);
        if (Held != null) { board = Held; double fit = Math.Min(300.0 / board.width, 184.0 / board.height); boardW = board.width * fit; boardH = board.height * fit; }
        hold = Math.Max(0, Spring("hold", Held != null ? 1 : 0, 230, 20));
        quiet = f.open > 0.1 ? 0 : quiet + dt; poseOpen = Ease(poseOpen, quiet > 0.25 ? Math.Max(p.open, mo.open) : 0, dt, 0.05); // your own words beat the open mouth of a pose
        open = Math.Max(f.open, Math.Max(poseOpen, quiet > 0.25 ? Chew : 0)); round = f.round; if (cast.blow > 0) { open = 0.75; round = 0.9; } if (burnK > 0.5 && quiet > 0.25) open = Math.Max(open, 0.2); wide = f.wide; teeth = f.teeth; tongue = f.tongue;
        blinkL = f.blinkL; blinkR = f.blinkR; blush = Clamp(S("blush", p.blush + mo.blush)); pale = Clamp(S("pale", p.pale + mo.pale));
        mouth = quiet > 0.25 ? p.mouth ?? m.mouth : null;
        if (!seen) { double q = clock % 3.7; blinkL = blinkR = Clamp(1 - Math.Abs(q - 0.12) / 0.1); } // nobody in view: blink by itself
        eye = p.eye ?? m.eye ?? "dot";
        PlaceX = S("px", p.x + mo.x + u.x); Lift = S("lift", p.lift + mo.lift + u.lift); spin = S("spin", p.spin + mo.spin + u.spin); Near = Math.Max(0.2, 1 + Spring("near", p.near * mo.near * u.near - 1, 120, 20));
        stretch = Math.Max(0.3, 1 + Spring("stretch", p.stretch * mo.stretch - 1)); headZ = Math.Max(0.3, 1 + Spring("head", Math.Min(2.5, p.head * mo.head) - 1)); eyeZ = Math.Max(0.4, 1 + Spring("eyes", Math.Min(1.6, p.eyes * mo.eyes) - 1)); markZ = Clamp(p.mark != null ? power : Power, 0.7, 1.8); // wider glasses than that do not fit his head
        string now = p.mark ?? m.mark; if (now != mark) { mark = now; markAge = -0.1; } markAge += dt;
        Zoom = 1 + Spring("zoom", !camera || Posing != null || Room4 > 0 || gloomK > 0.1 ? 0 : Held != null ? 0.2 : (p.zoom - 1) * zoomShare, 80, 18);

        foreach (var (d, h, own, track, id) in new[] { (-1, left, pl, hands.right, "L"), (1, right, pr, hands.left, "R") })
        {
            var to = Held == null ? own : own != null && (pl == null || pr == null) ? own : A(d * (boardW / 2 + 14), 236, "fist", -d * 0.25, true); // both hands on the picture; a pose may borrow one
            Arm rest = !Desk ? A(d * 118, 236, "fist") : typing ? A(d * 47, 196 - 15 * at * Math.Max(0, Math.Sin(beat) * d), "fist", d * -0.25, true) : A(d * 104, 198, "fist", d * -0.2, true);
            rest = Held != null ? rest : BusyArm(d) ?? rest;
            bool live = to == null && !(typing && track.up < 0.9) && track.up > 0.4 && track.pts != null;
            Arm goal = to ?? (pl == null && pr == null && (d < 0 ? TalkL : TalkR) && rest.kind != "pencil" ? A(d * (146 + Loud * 14), 176 - Loud * 44, "open", d * (0.75 - Loud * 0.25), true) : rest); double flip = goal.flip;
            if (live)
            {
                var q = track.pts;
                double x = Mix(q[0].x, q[9].x, 0.6) * 0.85, y = Mix(q[0].y, q[9].y, 0.6) * 0.85, sx = d * 78, r = Math.Sqrt((x - sx) * (x - sx) + (y - 146) * (y - 146)), k = r > 190 ? 190 / r : 1; // short arms
                double ax = q[9].x - q[0].x, ay = q[9].y - q[0].y;
                goal = A(sx + (x - sx) * k, Math.Min(146 + (y - 146) * k, Desk ? 200 : 240), Kind(q), Math.Atan2(ay, ax) + Math.PI / 2, true);
                flip = (ax * (q[5].y - q[17].y) - ay * (q[5].x - q[17].x)) * d < 0 ? 1 : -1; // which side the thumb is on
            }
            if (!OnStage && d == DoorSide) { goal = A(d * 80, 118, "fist"); flip = 1; live = false; } // this hand holds the door: hidden behind it, DoorFront draws its fingers
            if (d == easel) drawing = goal == rest && goal.kind == "pencil"; // a pose or your own hand stops the pencil
            if (goal.kind != h.next) { h.next = goal.kind; h.since = clock; }
            if (clock - h.since > (live ? 0.1 : 0.05)) { h.kind = h.next; h.flip = flip; }
            h.front = goal.front; h.size = Spring(id + "z", goal.size);
            double sk = live || goal.kind == "pencil" && drawK > 0.9 ? 900 : 290, sc = sk > 290 ? 44 : 22;
            double turn = goal.angle + (d < 0 ? mv.la : mv.ra), was = springs.TryGetValue(id + "a", out var sa) ? sa.x : turn;
            h.x = Spring(id + "x", goal.x + (d < 0 ? mv.lx : mv.rx), sk, sc); h.y = Spring(id + "y", goal.y + (d < 0 ? mv.ly : mv.ry), sk, sc);
            h.a = Spring(id + "a", was + Math.IEEERemainder(turn - was, Math.PI * 2), sk, sc); // the short way round
        }
    }

    // ---------- drawing ----------
    const string HAIR = "#1c1220", HAIR2 = "#35222f", SKIN = "#bd7d55", SKIN_D = "#96573c", BEARD = "#271823", JK = "#2b2b2f", JK2 = "#414146", JK_D = "#1c1c1f", WHITE = "#f7ecee", INK = "#120b14", HOOD_L = "#1b1722", HOOD_D = "#100d15";
    const double NECK = 112;
    Pen pen; Color accent;
    static Color Dim(Color rgb, double k) => new(rgb.r * (float)k, rgb.g * (float)k, rgb.b * (float)k);
    static Brush Ghost(Brush b, double a) => Character.With(b.a, a);

    // Flat shape with slightly soft corners.
    void Path(IReadOnlyList<V> p, double r) => pen.Soft(p, r);
    void Fill(IEnumerable<V> p, Brush c, double r = 5) { Path(p as IReadOnlyList<V> ?? p.ToArray(), r); pen.Fill(c); }
    // "x y x y ..." as points. d mirrors.
    static V[] Pts(params double[] n) { var p = new V[n.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = (n[i * 2], n[i * 2 + 1]); return p; }
    static IEnumerable<V> Flip(V[] p, double d) => p.Select(q => new V(q.x * d, q.y));
    // Darker side of the shape that was just filled: everything right of a slanted line.
    void Facet(double x, Brush c, double slant)
    {
        pen.Save(); pen.Clip();
        pen.M((x + slant, -900)).L((1500, -900)).L((1500, 900)).L((x - slant, 900)).Z(); pen.Fill(c);
        pen.Restore();
    }

    public static void Room(Pen pen, int w, int h, Color rgb, double t, double yaw, double off = 0)
    {
        double k = h / 1080.0, wide = w / k, o = t * 22 % 240;
        pen.SetTransform(k, off, 0);
        pen.Rect(0, 0, wide, 1080); pen.Fill(Dim(rgb, 0.66));
        for (int y = -2; y < 11; y++) for (int x = -3; x < wide / 120 + 2; x++) if (((x + y) & 1) == 0) { pen.Rect(x * 120 + o - yaw * 30, y * 120 + o, 120, 120); pen.Fill(Dim(rgb, 0.74)); }
        var dark = Dim(rgb, 0.12);
        pen.Radial((wide / 2, 530), 300, 1150, Character.With(dark, 0), Character.With(dark, 0.06), Character.With(dark, 0.45));
    }

    public V Eyes = (0, 0); public double Tilt; // between his eyes, as last drawn
    public void DrawAgain(Pen pen, Color rgb) { double was = step; step = 0; bare = true; Draw(pen, rgb); step = was; bare = false; } // the same moment once more, for the cut-in: hair does not swing on, nothing floats round his head
    bool bare;

    public void Draw(Pen pen, Color rgb)
    {
        this.pen = pen; accent = rgb; if (Paper) { DrawPaper(clock); return; }
        if (Words) pen.Ready(LETTERS);
        double t = clock, sq = 1 + hop * 0.0012 - open * 0.012, talk = open * 6, cr = Math.Cos(roll), sr = Math.Sin(roll);
        Color accentD = Dim(rgb, 0.7), tip = Dim(rgb, 0.54), tipBack = Dim(rgb, 0.27);

        pen.Save();
        double flies = Math.Max(0, Lift); pen.Ellipse((0, 372 + flies), Math.Max(30, (150 - hop * 0.8 - flies * 0.2) / Math.Sqrt(stretch)), 18); pen.Fill(new Color(0.08f, 0, 0.04f, 0.4f)); // the shadow stays on the floor
        pen.Translate(0, -hop);
        if (Math.Abs(spin) > 1e-3) { pen.Translate(0, 68); pen.Rotate(spin); pen.Translate(0, -68); }
        if (Math.Abs(stretch - 1) > 1e-3) { pen.Translate(0, 372); pen.Scale(1 / Math.Sqrt(stretch), stretch); pen.Translate(0, -372); }
        V B(double x, double y) { double k = Clamp((330 - y) / 230, 0, 1.2); return (x * (1 + (1 - sq) * 0.6) + lean * 46 * k, y + (y < 330 ? (330 - y) * (1 - sq) : 0)); }
        IEnumerable<V> Bs(V[] p, double d = 1) => p.Select(q => B(q.x * d, q.y));
        V nk = B(0, NECK); nk.y += bow * 74;
        // z = how far a point stands out from the head; a turn slides it sideways
        V H(double x, double y, double z = 0, double w = 0, V s = default)
        {
            double x1 = x * (1 - Math.Abs(yaw) * 0.1) + z * yaw * 1.05 + s.x * w, y1 = y + z * pitch * 0.8 + s.y * w - (y < 0 ? talk * 0.35 : 0);
            return (nk.x + (x1 * cr - (y1 - NECK) * sr) * headZ, nk.y + (x1 * sr + (y1 - NECK) * cr) * headZ);
        }
        V F(double x, double y, double z = 0) => H(x, y, 34 * (1 - x / 130 * (x / 130)) + z);
        Eyes = Placed(F(0, -2, 14)); Eyes.y -= hop; Tilt = roll + spin;
        if (Swapped && !bare) { DrawLog(); DrawJutsu(t, F); pen.Restore(); return; }
        if (XRay) { Bones(H, F, B, sq); Sparks(); DrawJutsu(t, F); pen.Restore(); return; }
        FlamesBehind();
        IEnumerable<V> Fs(V[] p, double z = 0, double d = 1) => p.Select(q => F(q.x * d, q.y, z));
        double hx = nk.x + yaw * 60 + roll * 150, hy = nk.y + pitch * 50 - hop;
        V sl = Lag("hl", hx, hy, 95, 7, 0.9, 0.8), sR = Lag("hr", hx, hy, 120, 8, 0.9, 0.8), sf = Lag("hf", hx, hy, 150, 9, 0.9, 0.8), sc = Lag("hc", nk.x * 2 + roll * 50, -hop, 70, 4, 0.9, 0.8);
        V[] Hair(V[] p, double z, double f) => p.Select(q =>
        {
            double d = Math.Sqrt(q.x * q.x + (q.y * 0.9 + 30) * (q.y * 0.9 + 30)), w = Clamp((d - 86) / 80, 0, 1.1) + Clamp((q.y + 20) / 90, 0, 0.5);
            return H(q.x + Math.Sin(t * 1.8 + q.x * 0.03) * 2 * w, q.y, z * (1 - q.x / 170 * (q.x / 170) * 0.7), w * f, q.x < 0 ? sl : sR);
        }).ToArray();
        void HairFill(V[] p, Brush a, Brush b, double from, double r) { double y0 = p.Min(q => q.y), y1 = p.Max(q => q.y); Fill(p, pen.Fade(Mix(y0, y1, from), y1, a, b), r); }

        // ===== behind the body =====
        Fill(Bs(HOOD), HOOD_D, 12); if (hoodK < 0.5) Fill(Bs(LINING), accentD, 10);
        if (!Skulled) Back(B);
        foreach (int d in new[] { -1, 1 })
        {
            Legs(B, d);
        }
        foreach (var (h, d) in new[] { (left, -1), (right, 1) }) if (!h.front) DrawArm(h, d, sq, B);

        // ===== body =====
        if (Costume == "jacket" || Skulled) {
        Fill(Bs(JACKET), JK, 12); Facet(B(46, 0).x, JK_D, -14);
        Fill(Bs(HOODIE), "#131316", 4);
        foreach (int d in new[] { -1, 1 })
        {
            Fill(Bs(PLACKET, d), JK2, 2);
            Fill(Bs(POCKET, d), d > 0 ? "#34343a" : JK2, 4); Fill(Bs(BUTTON, d), WHITE, 3);
            Fill(Bs(COLLAR, d), d > 0 ? "#3b3b41" : "#4f4f56", 6);
        }
        foreach (double y in new[] { 150.0, 186, 222 }) Fill(new[] { B(27, y), B(35, y), B(35, y + 8), B(27, y + 8) }, WHITE, 3);
        Fill(Bs(HEM), "#222226", 5);
        foreach (int d in new[] { -1, 1 }) // hoodie cords
        {
            V a = B(d * 15, 136), e = (B(d * 16, 200).x + sc.x * 1.1, B(0, d > 0 ? 204 : 194).y + sc.y * 0.7);
            Fill(new V[] { (a.x - 4.5, a.y), (a.x + 4.5, a.y), (e.x + 4.5, e.y), (e.x - 4.5, e.y) }, rgb, 2);
            Fill(new V[] { (e.x - 7, e.y - 4), (e.x + 7, e.y - 4), (e.x + 7, e.y + 14), (e.x - 7, e.y + 14) }, WHITE, 3);
        }

        }
        if (Skulled) Leather(B); else if (Costume != "jacket") Dress(B, sc, rgb);

        // ===== head =====
        // the hood rises out of the collar; its top swings a little
        IEnumerable<V> Up(V[] p, double z) => p.Select(q => H(q.x * (0.78 + 0.22 * hoodK), 126 + (q.y - 126) * hoodK, z, q.y < -120 ? 0.35 : 0, sf));
        V[] Tuck(V[] p) => p.Select(q => new V(q.x * (1 - 0.08 * Clamp(hoodK)), q.y)).ToArray(); // hair stays inside the hood
        bool hooded = hoodK > 0.5;
        if (haloK > 0.02) HaloHalf(H, t, false);
        if (hoodK > 0.02) Fill(Up(HOOD_UP, 0), "#120f18", 16);
        BandTails(H, sf);
        if (Skulled) BurningHead(H, F);
        else {
        if (!hooded) HairFill(Hair(HAIR_BACK, -34, 1), HAIR, tipBack, 0, 22);
        foreach (int d in new[] { -1, 1 })
        {
            Fill(EAR.Select(q => H(q.x * d, q.y, -6)), d > 0 ? SKIN_D : SKIN, 7);
            Fill(EAR_IN.Select(q => H(q.x * d, q.y, -4)), d > 0 ? "#7c4230" : SKIN_D, 4);
        }
        double jd = open * 12;
        Fill(Fs(Pts(-100, -92, 100, -92, 106, 6, 88, 80 + jd * 0.6, 42, 106 + jd, -42, 106 + jd, -88, 80 + jd * 0.6, -106, 6)), SKIN, 12);
        pen.Save(); pen.Clip();
        Fill(Fs(FACE_SHADE), SKIN_D, 4); Fill(Fs(HAIR_SHADE), new Color(110 / 255f, 40 / 255f, 44 / 255f, 0.45f), 5);
        pen.Restore();
        Fill(Fs(Pts(-108, -4, -98, 14, -88, 38, -64, 47, -34, 38, -12, 33, 0, 38, 12, 33, 34, 38, 64, 47, 88, 38, 98, 14, 108, -4, 100, 82 + jd * 0.6, 62, 120 + jd, 18, 132 + jd, -18, 132 + jd, -62, 120 + jd, -100, 82 + jd * 0.6), 2), BEARD, 8);
        pen.Save(); pen.Clip();
        Fill(Fs(BEARD_SHADE, 2), "#1a0f19", 4);
        foreach (var q in BEARD_BITS) Fill(new[] { F(q.x, q.y, 3), F(q.x + 15, q.y + 3, 3), F(q.x + 7, q.y + 17, 3) }, "#442c3a", 3);
        pen.Restore();
        foreach (int d in new[] { -1, 1 }) Fill(Fs(CHEEK, 3, d), new Color(0.91f, 0.27f, 0.35f, (float)(0.35 + 0.45 * Math.Max(0, smile))), 4);
        if (pale > 0.02) { pen.Save(); Path(Fs(Pts(-100, -92, 100, -92, 106, 6, 98, 44, -98, 44, -106, 6)).ToArray(), 12); pen.Clip(); double p0 = F(0, -80).y, p1 = F(0, 46).y; pen.Rect(-400, p0 - 60, 800, p1 - p0 + 120); pen.Fill(pen.Fade(p0, p1, new Color(0.32f, 0.42f, 0.85f, (float)(0.75 * pale)), new Color(0.45f, 0.55f, 0.9f, (float)(0.12 * pale)))); pen.Restore(); }
        if (blush > 0.02) foreach (int d in new[] { -1, 1 })
        {
            Fill(Fs(Pts(38, 32, 56, 22, 88, 20, 104, 32, 98, 52, 74, 60, 48, 54), 5, d), new Color(1, 0.36f, 0.45f, (float)(0.85 * blush)), 9);
            for (int i = 0; i < 3; i++) Fill(Fs(Pts(56 + i * 14, 40, 61 + i * 14, 40, 56 + i * 14, 53, 51 + i * 14, 53), 7), new Color(1, 0.85f, 0.88f, (float)(d > 0 ? blush : 0)), 1);
            for (int i = 0; i < 3; i++) Fill(Fs(Pts(-(84 - i * 14), 40, -(79 - i * 14), 40, -(84 - i * 14), 53, -(89 - i * 14), 53), 7), new Color(1, 0.85f, 0.88f, (float)(d < 0 ? blush : 0)), 1);
        }
        Fill(Fs(NOSE, 20), SKIN_D, 4);
        Mouth(F);
        if (Costume.StartsWith("sage")) foreach (int d in new[] { -1, 1 }) Fill(Fs(Pts(d * 8, -40, d * 50, -58, d * 104, -44, d * 112, -6, d * 100, 32, d * 50, 40, d * 14, 26), 14), Costume == "sage" ? "#e8762a" : "#c8202f", 8);
        foreach (int d in new[] { -1, 1 }) Lens(d, F, H, rgb);
        Fill(Fs(BRIDGE, 17), Rims, 3);

        if (watchK > 0.02 || codeK > 0.02)
        {
            var film = Film;
            Fill(Fs(Pts(-100, -92, 100, -92, 106, 6, 98, 24, -98, 24, -106, 6), 1), Character.With(film, film.a * 0.16), 12);
            foreach (int d in new[] { -1, 1 }) Fill(Fs(Pts(24, -26, 60, -28, 44, 24, 18, 24), 16, d), Character.With(film, film.a * 0.34), 4);
        }
        DrawMask(F, H, false);
        // hair in front: two big sweeps from the parting
        HairFill(Hair(Tuck(HAIR_R), 34, 0.8), "#150d18", tip, 0.55, 10);
        HairFill(Hair(Tuck(HAIR_L), 40, 0.8), HAIR, tip, 0.55, 10);
        foreach (var s in SHINE) Fill(Hair(Tuck(s), 42, 0.8), HAIR2, 4);
        if (!hooded && hatK < 0.5) foreach (int d in new[] { -1, 1 }) // two loose tufts
        {
            double w = d < 0 ? 15 : 14; V a = H(d < 0 ? 6 : 20, -158, 20), e = d < 0 ? H(-34, -230, 10, 0.55, sf) : H(66, -234, 10, 0.5, sf), m = ((a.x + e.x) / 2 + d * 13, (a.y + e.y) / 2 + 6);
            Fill(new V[] { (a.x - w, a.y), (m.x - w * 0.75, m.y), e, (m.x + w * 0.75, m.y + 5), (a.x + w, a.y + 4) }, HAIR, 5);
        }
        }
        if (!Skulled) DrawMask(F, H, true);
        DrawBand(H); DrawHat(H);
        if (hoodK > 0.02)
        {
            Fill(Up(HOOD_UP, 0).Concat(Up(HOOD_IN, 30)), HOOD_L, 9);
            Fill(Up(HOOD_UP.Skip(6).ToArray(), 0).Concat(Up(HOOD_IN.Take(7).ToArray(), 30)), HOOD_D, 9); // darker right half
            Fill(Up(HOOD_EDGE, 26).Concat(Up(HOOD_IN, 30)), rgb, 5);
        }
        if (headK > 0.02) DrawHeadset(H, rgb);
        if (hornK > 0.02) foreach (int d in new[] { -1, 1 })
        {
            V[] Horn(params double[] n) => Pts(n).Select(q => H(d * (78 + (q.x - 78) * hornK), -146 + (q.y + 146) * hornK, 14)).ToArray();
            Fill(Horn(50, -148, 64, -164, 94, -152, 104, -132, 128, -150, 136, -182, 126, -236, 112, -196, 92, -176, 66, -168), d > 0 ? "#352c3e" : "#483d53", 5);
            Fill(Horn(104, -132, 128, -150, 136, -182, 126, -236, 122, -186, 112, -160), "#1d1724", 4); Fill(Horn(126, -238, 132, -202, 122, -194, 112, -199), Color.Lerp(rgb, Color.white, d > 0 ? 0.16f : 0.34f), 3); // outer side in shade; red tip, lighter than the room
            Fill(Horn(46, -150, 62, -170, 84, -160, 110, -128, 96, -118, 70, -132), hooded ? d > 0 ? "#241f2c" : "#2e2838" : HAIR2, 6); // it grows out of here
        }
        if (haloK > 0.02) HaloHalf(H, t, true);
        if (desk > 0.01) Table(t, rgb);
        DrawThings(t, rgb, B(0, 214));
        bool card = hold > 0.02 && board != null; // arms behind the picture, hands in front of it
        if (card)
        {
            foreach (var (h, d) in new[] { (left, -1), (right, 1) }) if (h.front) DrawArm(h, d, sq, B, true, false);
            V at = B(0, 230); double w = boardW / 2, z = boardH / 2;
            pen.Save(); pen.Translate(at.x + lean * 14, at.y + (1 - hold) * 70); pen.Rotate(roll * 0.25 + Math.Sin(t * 1.7) * 0.012); pen.Scale(hold, hold);
            Fill(Pts(-w - 5, -z - 1, w + 17, -z - 1, w + 17, z + 19, -w - 5, z + 19), new Color(0.1f, 0, 0.04f, 0.4f), 7); Fill(Pts(-w - 11, -z - 11, w + 11, -z - 11, w + 11, z + 11, -w - 11, z + 11), WHITE, 8);
            pen.Image(board, -w, -z, boardW, boardH);
            pen.Restore();
        }
        foreach (var (h, d) in new[] { (left, -1), (right, 1) }) if (h.front) DrawArm(h, d, sq, B, !card, true);
        if (!bare) { DrawLaptop(t, rgb); DrawNotes(t, rgb); DrawCloud(t); DrawThoughts(t); }
        Sparks(); if (!bare) DrawJutsu(t, F);
        if (thinkK < 0.3 && !bare) Mark(H(176, -128), H(-150, -160), rgb);
        pen.Restore();
    }

    // A broken ring over the head. The far half goes behind him, the near half in front.
    void HaloHalf(Func<double, double, double, double, V, V> H, double t, bool near)
    {
        double y = -236 - (1 - haloK) * 90 + Math.Sin(t * 1.4) * 4, z = Clamp(haloK), beat = z * (0.85 + 0.15 * Math.Sin(t * 2.6)); // the light breathes
        if (!near) pen.Glow(H(0, y, 0, 0, default), 190, new Color(1, 0.8f, 0.78f), 0.5 * beat);
        foreach (var (from, to, off) in new[] { (0.12, 1.45, 0.0), (1.62, 2.9, 0.0), (3.05, 3.5, 0.16), (3.72, 4.95, 0.0), (5.1, 5.38, 0.24), (5.55, 6.1, 0.05) })
        {
            if (Math.Sin((from + to) / 2) > 0 != near) continue;
            double o = 1 + off + (off > 0 ? Math.Sin(t * 1.7 + from) * 0.04 : 0), up = off * -40;
            IEnumerable<V> Arc(double r, double dy) => Enumerable.Range(0, 9).Select(i => { double a = Mix(from, to, i / 8.0); return H(Math.Cos(a) * r * o * z, y + up + dy + Math.Sin(a) * r * 0.28 * o * z, Math.Sin(a) * 30, 0, default); });
            foreach (int k in new[] { 15, 10, 5 }) Fill(Arc(100 + k, 0).Concat(Arc(71 - k, 0).Reverse()), new Color(1, 0.86f, 0.84f, (float)(0.17 * beat)), 8);
            Fill(Arc(100, 9).Concat(Arc(71, 9).Reverse()), "#e79aa0", 2); Fill(Arc(100, 0).Concat(Arc(71, 0).Reverse()), WHITE, 2);
        }
    }

    // Desk with keyboard and cup. It slides up from below and stands still when he hops.
    void Table(double t, Color rgb)
    {
        pen.Save(); pen.Translate(0, hop + (1 - desk) * 420);
        foreach (int d in new[] { -1, 1 }) { Fill(Flip(Pts(196, 250, 222, 250, 216, 376, 200, 376), d), d > 0 ? "#3a2430" : "#4a2e3a", 4); }
        Fill(Pts(-214, 250, 214, 250, 208, 300, -208, 300), "#2b1a24", 4);
        Fill(Pts(-222, 206, 222, 206, 252, 240, -252, 240), "#8a5742", 6); Fill(Pts(-222, 206, -60, 206, -110, 240, -252, 240), "#9b664d", 6);
        Fill(Pts(-252, 238, 252, 238, 250, 260, -250, 260), "#5f3a34", 5);
        if (codeK < 0.5) {
        Fill(Pts(-80, 214, 80, 214, 90, 236, -90, 236), INK, 5); Fill(Pts(-80, 211, 80, 211, 89, 231, -89, 231), "#35333f", 5);
        for (int r = 0; r < 3; r++) for (int i = 0; i < 11; i++) { double y = 213.5 + r * 5.6, w = 13.2 + r * 0.5, x = (i - 5.5) * w; Fill(Pts(x + 1.2, y, x + w - 1.2, y, x + w - 1.2, y + 4, x + 1.2, y + 4), i == 10 && r == 2 || i == 0 && r == 0 ? (Brush)rgb : "#d9d2de", 1); }
        }
        if (left.kind != "mug" && right.kind != "mug") { pen.Translate(172, 196); Cup(t, rgb); }
        pen.Restore();
    }
    // Cup with its handle to the right; 0,0 = its middle.
    void Cup(double t, Color rgb)
    {
        Fill(Pts(20, -20, 42, -20, 46, -12, 46, 10, 40, 18, 18, 20, 18, 10, 34, 8, 36, 4, 36, -8, 33, -11, 20, -11), "#d8c8d0", 4);
        Fill(Pts(-26, -30, 26, -30, 23, 28, -23, 28), WHITE, 6); Fill(Pts(8, -30, 26, -30, 23, 28, 2, 28), "#d8c8d0", 6);
        Fill(Pts(-25.5, -12, 25.5, -12, 24.5, 6, -24.5, 6), rgb, 1); Fill(Pts(-23, -30, 23, -30, 21, -24, -21, -24), "#4a2618", 2);
        for (int i = 0; i < 2; i++) // steam
        {
            double q = (t * 0.55 + i * 0.5) % 1, x = -9 + i * 18, y = -38 - q * 34, a = Math.Min(q * 4, (1 - q) * 1.6) * 0.5;
            double W(double k) => x + Math.Sin(k * 5 + t * 3 + i * 2) * 5; Fill(Pts(W(0) - 3, y, W(0.5) - 4, y - 11, W(1) - 1, y - 23, W(1) + 1, y - 23, W(0.5) + 4, y - 11, W(0) + 3, y), new Color(1, 1, 1, (float)Clamp(a)), 3);
        }
    }

    void Mouth(Func<double, double, double, V> F)
    {
        double w = Math.Max(9, 22 + Math.Max(-1, smile) * 9 + Math.Max(0, -1 - smile) * 16 - (eye == "wide" ? 8 : 0) + wide * 6 - round * 13), y = 62;
        V[] M(params double[] n) => Pts(n).Select(q => F(q.x, q.y, 6)).ToArray();
        void Line(int n, Func<double, V> at) { pen.New(); for (int i = 0; i <= n; i++) { V q = at((double)i / n); pen.L(F(q.x, q.y, 6)); } pen.Stroke("#e07a6c", 7); }
        if (mouth is "teeth" or "chatter")
        {
            double b = mouth == "chatter" ? Math.Abs(Math.Sin(clock * 34)) * 6 : 0, k = mouth == "chatter" ? 27 : 34; y = 60;
            Fill(M(-k - 4, y - 4, k + 4, y - 7, k + 3, y + 25 + b, -k - 2, y + 26 + b), "#5c0a1e", 7);
            Fill(M(-k, y, k, y - 3, k, y + 8, -k, y + 9), "#ffffff", 3); Fill(M(-k, y + 11 + b, k, y + 10 + b, k - 1, y + 21 + b, -k + 1, y + 22 + b), "#ffffff", 3);
            for (int i = -2; i <= 2; i++) { double x = i * k * 0.36; Fill(M(x - 1, y - 2, x + 1, y - 2, x + 1, y + 23 + b, x - 1, y + 23 + b), new Color(0.36f, 0.04f, 0.12f, 0.45f), 0.1); }
            return;
        }
        if (mouth == "wavy") { Line(24, q => (-30 + 60 * q, 68 + Math.Sin(q * 15 + clock * 9) * 4.5 - smile * 26 * (q - 0.5) * (q - 0.5) * 2)); return; }
        if (mouth == "line") { Line(1, q => (-20 + 40 * q, 72 - 8 * q)); return; }
        if (mouth == "smirk") { Line(12, q => (-24 + 54 * q, 66 + 9 * Math.Sin(q * 2.2) - 20 * q * q)); return; }
        if (open > 0.08)
        {
            double h = 8 + open * 34, side = y - smile * 4 + round * (h * 0.3 + smile * 4);
            V[] Lips(double g) => M(-w - g, side, -w * (0.4 + round * 0.15), y - 2 - g, w * (0.4 + round * 0.15), y - 2 - g, w + g, side - 2 * (1 - round), w * 0.72 + g, y + h * 0.75 + g * 0.5, w * 0.2, y + h + g, -w * 0.3, y + h + g, -w * 0.76 - g, y + h * 0.7 + g * 0.5);
            if (round > 0.15) Fill(Lips(5 * round), "#c9685c", 7); // pushed-out lips
            Fill(Lips(0), "#5c0a1e", 5);
            pen.Save(); pen.Clip();
            double top = 0.55 - tongue * 0.32;
            Fill(M(-w, y + h * (top + tongue * 0.2), w * 0.1, y + h * (top - 0.13), w, y + h * (top + 0.05 + tongue * 0.2), w, y + h + 8, -w, y + h + 8), "#ff6d78", 4);
            double bite = y + 5 * (1 - round) + teeth * h * 0.55;
            if (round < 0.8) Fill(M(-w - 4, y - 14, w + 4, y - 14, w + 4, bite, -w - 4, bite - 1), "#ffffff", 2);
            pen.Restore();
            double lip = Clamp((teeth - wide - 0.4) * 2.5); // f, v: the lower lip comes up to the teeth
            if (lip > 0.05) Fill(M(-w * 0.8, y + h * 0.5, w * 0.8, y + h * 0.5, w * 0.7, y + h * 0.5 + 9 * lip, -w * 0.7, y + h * 0.5 + 9 * lip), "#e07a6c", 4);
        }
        else Fill(M(-w, y - smile * 7, -w * 0.5, y + smile * 3, w * 0.5, y + smile * 3, w + 2, y - smile * 9 - 1, w + 2, y - smile * 9 + 5, w * 0.5, y + smile * 3 + 7, -w * 0.5, y + smile * 3 + 7, -w, y - smile * 7 + 6), "#e07a6c", 3);
    }

    Brush Rims { get { int i = Array.FindIndex(SPECS, s => s.name == Specs); return SPECS[Math.Max(i, 0)].color; } }
    void Lens(int d, Func<double, double, double, V> F, Func<double, double, double, double, V, V> H, Color rgb)
    {
        string eye = this.eye == "wink" ? d > 0 ? "happy" : "dot" : this.eye == "odd" ? d > 0 ? "wide" : "flat" : this.eye == "squint" && d < 0 ? "happy" : this.eye;
        double apart = 1 + Math.Max(0, eyeZ - 1) * 0.7; // big glasses need room
        V[] G(double k, double ox = 0, double oy = 0) => (Frame == "round" ? ROUND : RIM).Select(q => { var p = F(d * (49 * apart + q.x * k * eyeZ), -2 + q.y * k * eyeZ, 14); return new V(p.x + ox, p.y + oy); }).ToArray();
        Fill(G(1, 4, 8), new Color(0.23f, 0.04f, 0.1f, 0.28f), 9); Fill(G(1), eye == "cool" ? INK : Rims, 9);
        Fill(G(Frame == "thin" ? 0.89 : 0.8), eye == "cool" ? "#231a2e" : d > 0 ? "#a96a48" : "#cb8c63", 7);
        pen.Save(); pen.Clip();
        double cx = d * 48 * apart + gx * 10, cy = gy * 9, seen = 1 - (d < 0 ? blinkR : blinkL);
        void E(Brush c, double r, params double[] n) => Fill(Pts(n).Select(q => F(cx + q.x * eyeZ, cy + q.y * eyeZ, 14)), c, r);
        if (eye == "happy") E(INK, 3, -d * 17, -19, -d * 19, -10, d * 7, 0, -d * 19, 11, -d * 16, 20, d * 21, 4, d * 21, -4);
        else if (eye == "cool") { }
        else if (eye == "closed") E(INK, 3, -19, -5, -9, 3, 9, 3, 19, -5, 19, 2, 10, 10, -10, 10, -19, 2);
        else if (eye == "arch") E(INK, 3, -20, 7, -11, -7, 0, -11, 11, -7, 20, 7, 14, 11, 7, 1, 0, -2, -7, 1, -14, 11);
        else if (seen < 0.3) E(INK, 3, -18, -1, 18, -3, 18, 4, -18, 6);
        else if (eye == "wide") { E("#ffffff", 9, -19, -8, -9, -20, 9, -20, 19, -8, 19, 8, 9, 20, -9, 20, -19, 8); E(INK, 6, -7, -7, 7, -7, 7, 7, -7, 7); }
        else if (eye is "dart" or "tiny") // white all round, a small pupil that jumps or shakes
        {
            double x = eye == "dart" ? (Math.Sin(clock * 5.2) > 0 ? 8 : -8) : Math.Sin(clock * 41) * 2, r = eye == "dart" ? 7 : 4.5;
            E("#ffffff", 9, -21, -9, -10, -22, 10, -22, 21, -9, 21, 9, 10, 22, -10, 22, -21, 9); E(INK, 4, x - r, -r, x + r, -r, x + r, r, x - r, r);
        }
        else if (eye == "love") { double k = 1 + Math.Sin(clock * 7) * 0.08; E(rgb, 4, Pts(0, 21, -21, 0, -20, -13, -10, -19, 0, -10, 10, -19, 20, -13, 21, 0).SelectMany(q => new[] { q.x * k, q.y * k }).ToArray()); E("#ffffff", 2, -13, -11, -7, -13, -7, -6, -13, -4); }
        else
        {
            double h = 21 * seen * (eye is "flat" or "squint" ? 0.62 : 1); bool hollow = eye == "void";
            E(hollow ? rgb : INK, 7, -12, -h * 0.7, -6, -h, 6, -h, 12, -h * 0.7, 12, h * 0.7, 6, h, -6, h, -12, h * 0.7);
            if (hollow) E(INK, 4, -5, -h * 0.55, 5, -h * 0.55, 5, h * 0.55, -5, h * 0.55);
            else { E("#ffffff", 3, -8, -h * 0.72, 1, -h * 0.78, 1, -h * 0.2, -8, -h * 0.14); E(rgb, 2, 3, h * 0.3, 8, h * 0.25, 8, h * 0.6, 3, h * 0.65); }
            // eyelid: level, falling to the nose (angry) or away from it (sad)
            double tilt = eye == "angry" ? 16 : eye is "sad" or "cry" or "squint" ? -14 : eye == "shy" ? -8 : 0, low = eye == "sleepy" ? 12 : eye == "shy" ? -5 : 0; Brush lid = d > 0 ? "#8a4f37" : "#b0714d";
            if (eye is "flat" or "angry" or "sad" or "cry" or "squint" or "shy" or "sleepy") E(lid, 2, -d * 34, -46, d * 34, -46, d * 34, -10 + low - tilt * 0.6, -d * 34, -10 + low + tilt);
            if (eye == "sleepy") E(INK, 1, -34, 0, 34, 0, 34, 5, -34, 5);
            if (eye == "squint") E(lid, 2, -34, 9, 34, 9, 34, 46, -34, 46);
        }
        Fill(SLANT.Select(q => F(d * 49 + q.x + yaw * 26, q.y, 14)), new Color(1, 1, 1, 0.3f), 1);
        pen.Restore();
        if (eye == "sad") { double q = clock * 0.7 % 1, y = 34 + q * 46; if (d < 0) Fill(new[] { F(-56, y - 13, 16), F(-47, y + 3, 16), F(-56, y + 11, 16), F(-65, y + 3, 16) }, new Color(0.62f, 0.85f, 1, (float)Math.Min(1, (1 - q) * 3)), 4); }
        if (eye == "cry") // two streams that run down the cheeks
        {
            double W(double y) => 9 + Math.Sin(y * 0.16 - clock * 14) * 2.5;
            var ys = new[] { 30.0, 48, 66, 84, 102 };
            Fill(ys.Select(y => F(d * (54 + W(y)), y, 18)).Concat(ys.Reverse().Select(y => F(d * (54 - W(y)), y, 18))), "#9fd8ff", 6);
            Fill(ys.Select(y => F(d * (54 + W(y) * 0.2), y + 4, 19)).Concat(ys.Reverse().Select(y => F(d * (54 - W(y) * 0.4), y + 4, 19))), "#e2f4ff", 3);
        }
        Fill(new[] { F(d * 84, -16, 14), H(d * 112, -14, 0, 0, default), H(d * 112, -6, 0, 0, default), F(d * 84, -6, 14) }, Rims, 3);
        double by = -50 - (eyeZ - 1) * 34 - (eye == "wide" ? 16 : 0) - up * 13 + brow * 9 - (d > 0 ? cock * 12 : 0), ti = brow * 14;
        Fill(Pts(20, by - 2 + ti, 52, by - 12, 84, by - 4 - ti * 0.3, 84, by + 6 - ti * 0.3, 52, by + 2, 21, by + 11 + ti).Select(q => F(d * q.x, q.y, 16)), HAIR, 4);
    }

    // shoulder, elbow, wrist, hand
    (V s, V m, V wr, V hp) Joints(Hold h, int d, double sq, Func<double, double, V> B)
    {
        V s = B(d * 78, 146), hp = (h.x + lean * 30, h.y + (1 - sq) * 60);
        double dx = hp.x - s.x, dy = hp.y - s.y, l = Math.Sqrt(dx * dx + dy * dy), bend = Math.Max(0, (132 - l * 0.5) * 0.62);
        V m = (s.x + dx * 0.5 + d * bend * 0.55, s.y + dy * 0.5 + bend * 0.55);
        double mx = hp.x - m.x, my = hp.y - m.y, ml = Math.Max(Math.Sqrt(mx * mx + my * my), 1);
        return (s, m, (hp.x - mx / ml * 26, hp.y - my / ml * 26), hp);
    }

    void DrawArm(Hold h, int d, double sq, Func<double, double, V> B, bool arm = true, bool hand = true)
    {
        Brush skin = Skulled ? "#ffe9b8" : SKIN, skinD = Skulled ? "#bfa883" : SKIN_D, skinL = Skulled ? "#dccbaa" : "#cf8f66"; // bones when his head burns
        var (s, m, wr, hp) = Joints(h, d, sq, B); V near = (Mix(wr.x, m.x, 0.12), Mix(wr.y, m.y, 0.12));
        void Seg(V a, V b, double w0, double w1, Brush c)
        {
            double ux = b.x - a.x, uy = b.y - a.y, n = Math.Max(Math.Sqrt(ux * ux + uy * uy), 1e-6); ux /= n; uy /= n;
            Fill(new V[] { (a.x - uy * w0 - ux * 8, a.y + ux * w0 - uy * 8), (b.x - uy * w1, b.y + ux * w1), (b.x + uy * w1, b.y - ux * w1), (a.x + uy * w0 - ux * 8, a.y - ux * w0 - uy * 8) }, c, 9);
        }
        if (arm && Skulled) { Seg(s, m, 31, 33, "#17161d"); Seg(m, wr, 33, 27, d > 0 ? "#1f1d27" : "#2a2834"); Seg(near, wr, 31, 30, "#0c0b10"); for (int i = -1; i <= 1; i++) { double ax = wr.x - m.x, ay = wr.y - m.y, l = Math.Max(1, Math.Sqrt(ax * ax + ay * ay)); pen.Arc((Mix(near.x, wr.x, 0.45) - ay / l * i * 17, Mix(near.y, wr.y, 0.45) + ax / l * i * 17), 5); pen.Fill("#c9cedb"); } } // leather, studs at the wrist
        else if (arm && Costume != "jacket")
        {
            bool wide = Costume == "akatsuki"; var (up_, low, cuff) = Sleeves(d); V on(double k) => (Mix(s.x, m.x, k), Mix(s.y, m.y, k));
            Seg(s, m, 31, 33, Costume == "hokage" ? "#303035" : up_); Seg(m, wr, 33, wide ? 40 : 27, low); Seg(near, wr, 29, wide ? 41 : 28, cuff);
            if (Costume == "hokage") { Seg(s, on(0.95), 35, 45, d > 0 ? "#b01e30" : "#c8202f"); Seg(s, on(0.78), 35, 43, d > 0 ? "#e2d9d6" : up_); } // short wide sleeves with a red edge
            if (Costume.StartsWith("jonin")) { bool k = Costume != "jonin"; if (k) Seg(on(0.02), on(0.5), 38, 40, "#c8202f"); Seg(s, on(k ? 0.42 : 0.48), 38, 40, k ? "#3f3f46" : d > 0 ? "#6d8f48" : "#80a556"); V wa = (Mix(m.x, wr.x, 0.25), Mix(m.y, wr.y, 0.25)); Seg(wa, wr, 32, 30, k ? "#6a6a72" : "#e4ddd3"); for (int i = 1; i < 4; i++) { V a = (Mix(wa.x, wr.x, i / 4.0), Mix(wa.y, wr.y, i / 4.0)), b = (Mix(wa.x, wr.x, i / 4.0 + 0.05), Mix(wa.y, wr.y, i / 4.0 + 0.05)); Seg(a, b, 31, 31, k ? "#4a4a50" : "#b9aea2"); } } // shoulder guard, wrapped arm
            if (Costume.StartsWith("anbu")) { bool k = Costume != "anbu"; pen.Arc(on(0.3), 10); pen.Stroke("#c8202f", 4); pen.M(on(0.3)); pen.L((on(0.3).x + 8, on(0.3).y + 12)); pen.Stroke("#c8202f", 4); Seg(on(0.72), m, 33, 34, "#1a1a1d"); V ga = (Mix(m.x, wr.x, 0.18), Mix(m.y, wr.y, 0.18)); Seg(ga, wr, 35, 31, k ? "#4a4a52" : d > 0 ? "#b4b9c8" : "#dfe1e8"); V gb = (Mix(m.x, wr.x, 0.55), Mix(m.y, wr.y, 0.55)), gc = (Mix(m.x, wr.x, 0.63), Mix(m.y, wr.y, 0.63)); Seg(gb, gc, 33, 33, k ? "#c8202f" : "#7f879c"); } // red mark, long glove, metal guard
            if (Costume.StartsWith("sage")) { bool k = Costume != "sage"; Seg(s, on(0.92), 36, 46, k ? "#c8202f" : "#18181c"); Seg(s, on(0.74), 36, 44, k ? (d > 0 ? "#1b1b1e" : "#26262a") : d > 0 ? "#9c1826" : "#c8202f"); }
            if (Costume == "chunin") { pen.Arc(on(0.42), 15); pen.Stroke("#c8202f", 5); pen.Arc(on(0.42), 6); pen.Stroke("#c8202f", 5); }
        }
        else if (arm) { Seg(s, m, 31, 33, JK); Seg(m, wr, 33, 27, d > 0 ? "#34343a" : JK2); Seg(near, wr, 29, 28, JK_D); }
        if (!hand) return;

        double c = Math.Cos(h.a) * h.size, n = Math.Sin(h.a) * h.size, f = d * h.flip;
        void P(Brush color, double r, params double[] q) => Fill(Pts(q).Select(p => new V(hp.x + p.x * f * c - p.y * n, hp.y + p.x * f * n + p.y * c)), color, r);
        if (h.kind == "kunai") { P("#c3cad9", 1, 0, -150, 19, -78, 6, -48, -6, -48, -19, -78); P("#7f879c", 1, 0, -150, 19, -78, 6, -48, 0, -48); P("#5b2f3a", 2, -7, -50, 7, -50, 7, 46, -7, 46); for (int i = 0; i < 3; i++) P("#d9cfc4", 1, -7, 34 - i * 3 + i * 14 - 22, 7, 30 + i * 11 - 22, 7, 35 + i * 11 - 22, -7, 39 + i * 11 - 22); V o = (hp.x - 58 * n, hp.y + 58 * c); pen.Arc(o, 11); pen.Stroke("#7f879c", 6); }
        if (h.kind == "stars") for (int i = -1; i <= 1; i++) Shuriken(hp.x + 52 * n + i * 34 * c, hp.y - 52 * c + i * 34 * n, 30, h.a + i * 0.5);
        if (h.kind == "mug") { pen.Save(); pen.Translate(hp.x, hp.y); pen.Scale(d, 1); pen.Rotate(h.a * d); pen.Translate(-54, -4); Cup(clock, accent); pen.Restore(); }
        if (h.kind == "phone") { P(INK, 9, -30, -92, 30, -92, 30, 26, -30, 26); P("#3b3a4c", 8, -26, -88, 26, -88, 26, 22, -26, 22); P(INK, 6, -21, -83, 1, -83, 1, -57, -21, -57); P("#8fb4ff", 3, -17, -79, -9, -79, -9, -71, -17, -71); P("#8fb4ff", 3, -11, -69, -3, -69, -3, -61, -11, -61); }
        if (h.kind == "pencil") { P("#ffd166", 2, -20, 26, 41, -54, 49, -48, -12, 32); P("#f3dcc0", 1, 41, -54, 49, -48, 52, -62); P(INK, 1, 47, -58, 51, -55, 54, -65); P("#ff8f9a", 2, -20, 26, -12, 32, -18, 40, -26, 34); }
        if (h.kind == "corn") foreach (var (x, y) in new[] { (-8.0, -38.0), (8, -42) }) { pen.Arc((hp.x + x, hp.y + y), 11); pen.Fill("#fff6dc"); }
        if (h.kind == "half") // half a heart: fingers bend over the top, thumb reaches down to the point
        {
            P(skinD, 8, 20, 4, 34, 26, 24, 50, 2, 46, -2, 20);
            P(skin, 9, 24, 14, 32, -14, 22, -40, 0, -50, -22, -44, -38, -26, -36, -12, -22, -16, -8, -26, 4, -22, 8, -8, 2, 10);
            P(skinL, 8, 26, 10, 22, 30, -8, 44, -36, 52, -38, 40, -18, 28, 2, 6);
            return;
        }
        if (h.kind == "open") { P(skin, 8, -34, -22, -46, -46, -34, -54, -20, -32); P(skin, 8, -20, -30, -20, -66, -4, -68, -4, -30); P(skin, 8, -3, -30, 2, -70, 18, -67, 14, -28); P(skin, 8, 12, -28, 26, -58, 39, -50, 30, -20); }
        if (h.kind == "peace") { P(skin, 8, -20, -24, -30, -72, -13, -76, -2, -28); P(skin, 8, 0, -26, 16, -76, 32, -69, 20, -22); }
        if (h.kind == "three") { P(skin, 8, -24, -22, -36, -66, -20, -72, -8, -28); P(skin, 8, -9, -28, -8, -78, 9, -78, 8, -28); P(skin, 8, 7, -26, 21, -72, 36, -65, 22, -20); }
        if (h.kind == "two") { P(skin, 7, -16, -24, -15, -80, -1, -83, 1, -26); P(skin, 7, 0, -26, 0, -83, 14, -80, 16, -24); P(skinD, 1, -1, -30, -1, -76, 1, -76, 1, -30); }
        if (h.kind == "point") P(skin, 8, -10, -24, -9, -78, 9, -78, 12, -24);
        if (h.kind == "thumb") P(skinL, 9, -16, -30, -56, -28, -66, -14, -60, 2, -20, 8);
        P(skin, 8, -32, -18, -18, -36, 16, -36, 33, -16, 30, 18, 12, 32, -16, 30, -33, 12); P(skinD, 8, 10, -36, 33, -16, 30, 18, 12, 32, 2, 31, 16, 6);
        if (h.kind != "thumb") P(skinL, 8, -34, 4, -44, -14, -32, -24, -14, -8, -12, 8);
        if (h.kind != "open") { P(skinD, 2, -8, -14, 12, -15, 12, -10, -8, -9); P(skinD, 2, -6, 0, 14, -1, 14, 4, -6, 5); }
    }

    // Comic signs beside the head.
    void Mark(V o, V o2, Color rgb)
    {
        if (mark == null || markAge <= 0) return;
        double k = Clamp(markAge / 0.16); k = markZ * k * k * (3 - 2 * k) * (1 + 0.12 * Math.Sin(clock * 16));
        void S(V at, double turn, Brush c, double r, params double[] n)
        {
            pen.Save(); pen.Translate(at.x, at.y); pen.Scale(k, k); pen.Rotate(roll + 0.25 + turn); Fill(Pts(n), c, r); pen.Restore();
        }
        if (mark == "!") { S(o, 0, WHITE, 4, -14, -50, 14, -54, 8, 2, -6, 2); S(o, 0, WHITE, 4, -8, 12, 9, 11, 8, 27, -7, 28); }
        if (mark == "?") { S(o, 0, WHITE, 3, -20, -40, -8, -56, 14, -56, 26, -40, 20, -20, 8, -10, 8, 2, -7, 2, -7, -16, 8, -30, 8, -39, -6, -39, -8, -28, -20, -30); S(o, 0, WHITE, 4, -7, 12, 8, 12, 8, 27, -7, 27); }
        if (mark == "ha") foreach (var (at, z) in new[] { (o, 1.0), (o2, 0.8) })
        {
            double b = 1 + Math.Sin(clock * 24 + z * 9) * 0.1;
            S(at, 0, WHITE, 2, Pts(-44, -24, -33, -24, -33, -6, -19, -6, -19, -24, -8, -24, -8, 24, -19, 24, -19, 5, -33, 5, -33, 24, -44, 24).SelectMany(q => new[] { q.x * z * b, q.y * z * b }).ToArray());
            S(at, 0, WHITE, 2, Pts(16, -24, 30, -24, 44, 24, 32, 24, 29, 12, 17, 12, 14, 24, 2, 24).SelectMany(q => new[] { q.x * z * b, q.y * z * b }).ToArray());
        }
        if (mark == "z") for (int i = 0; i < 3; i++)
        {
            double q = (clock * 0.45 + i / 3.0) % 1, z = 0.5 + q * 0.9;
            S((o.x - 20 + q * 85 + Math.Sin(q * 7) * 8, o.y + 75 - q * 175), 0, Character.With(((Brush)WHITE).a, Math.Min(1, Math.Min(q * 6, (1 - q) * 4))), 2, Pts(-14, -16, 14, -16, 14, -8, -2, 8, 14, 8, 14, 16, -14, 16, -14, 8, 2, -8, -14, -8).SelectMany(p => new[] { p.x * z, p.y * z }).ToArray());
        }
        if (mark == "sweat") S(o, -0.25 - roll, "#9fd8ff", 5, 0, -34, 17, 6, 11, 24, -11, 24, -17, 6);
        if (mark is "1" or "2" or "3") { pen.Save(); pen.Translate(o.x + 4, o.y); pen.Scale(k, k); pen.Rotate(roll + 0.1); pen.Text(mark, -pen.Wide(mark, 128) / 2 + 5, 53, 128, new Color(0.1f, 0, 0.04f, 0.5f)); pen.Text(mark, -pen.Wide(mark, 128) / 2, 47, 128, Color.white); pen.Restore(); }
        if (mark == "shh") { double w = pen.Wide("Shhh", 62); pen.Save(); pen.Translate(o.x + 12, o.y + 20); pen.Scale(k, k); pen.Rotate(0.1); pen.Text("Shhh", -w / 2 + 3, 3, 62, new Color(0.1f, 0, 0.04f, 0.5f)); pen.Text("Shhh", -w / 2, 0, 62, Color.white); pen.Restore(); }
        if (mark == "glint") { S(o, 0, "#ffd166", 2, 0, -46, 10, -10, 44, 0, 10, 10, 0, 46, -10, 10, -44, 0, -10, -10); S((o.x + 44, o.y + 52), 0, WHITE, 2, 0, -20, 5, -5, 20, 0, 5, 5, 0, 20, -5, 5, -20, 0, -5, -5); }
        if (mark == "drops") for (int i = 0; i < 4; i++) // sweat flies off on both sides
        {
            double q = (clock * 1.1 + i * 0.27) % 1, z = 0.75 * Math.Min(1, q * 5) * Math.Min(1, (1 - q) * 4); int d = i % 2 * 2 - 1; V at = d > 0 ? o : o2;
            S((at.x + d * (q * 46 - 14), at.y + (i > 1 ? 58 : 0) - q * 26), d * 0.9 - 0.25 - roll, "#9fd8ff", 5, Pts(0, -34, 17, 6, 11, 24, -11, 24, -17, 6).SelectMany(p => new[] { p.x * z, p.y * z }).ToArray());
        }
        if (mark == "...") for (int i = 0; i < 3; i++) if (markAge % 2 > i * 0.45) S((o.x - 14 + i * 34, o.y), -0.25 - roll, WHITE, 4, -10, -10, 10, -10, 10, 10, -10, 10);
        if (mark == "??") foreach (var (at, z, turn) in new[] { (o, 1.0, 0.0), ((o.x + 62, o.y + 44), 0.7, 0.35) }) // two of them, rocking
        {
            double[] Z(params double[] n) => n.Select(x => x * z).ToArray(); double r = turn + Math.Sin(clock * 5 + z * 4) * 0.14;
            S(at, r, WHITE, 3, Z(-20, -40, -8, -56, 14, -56, 26, -40, 20, -20, 8, -10, 8, 2, -7, 2, -7, -16, 8, -30, 8, -39, -6, -39, -8, -28, -20, -30)); S(at, r, WHITE, 3, Z(-7, 12, 8, 12, 8, 27, -7, 27));
        }
        if (mark == "bulb")
        {
            V up = (o.x - 20, o.y - 26);
            for (int i = 0; i < 5; i++) S(up, (i - 2) * 0.72 - 0.25, "#ffd166", 2, -4, -62, 4, -62, 3, -46, -3, -46);
            S(up, -0.25, "#ffd166", 8, -16, -36, 16, -36, 30, -14, 24, 8, 12, 20, -12, 20, -24, 8, -30, -14); S(up, -0.25, "#fff0c2", 4, -14, -26, 0, -28, -10, -6, -20, -10);
            S(up, -0.25, WHITE, 3, -11, 23, 11, 23, 9, 38, -9, 38);
        }
        if (mark == "anger") for (int i = 0; i < 4; i++) S(o, i * Math.PI / 2, WHITE, 3, 6, -36, 15, -34, 17, -17, 34, -15, 36, -6, 8, -7);
        if (mark == "gloom") for (int i = 0; i < 4; i++) { double y = (i % 2) * 14, l = 58 + i % 3 * 18; S((o2.x + i * 17 - 46, o2.y + 20), -0.25 - roll, "#8fb4ff", 2, -3, y, 3, y, 3, y + l, -3, y + l); }
        if (mark == "heart") foreach (var (at, z) in new[] { (o, 1.0), (o2, 0.6) }) S(at, 0, rgb.r > 0.6 ? WHITE : rgb, 5, Pts(0, 34, -32, 4, -32, -16, -17, -28, 0, -14, 17, -28, 32, -16, 32, 4).SelectMany(q => new[] { q.x * z, q.y * z }).ToArray());
        if (mark == "spark") foreach (var (at, x, y, r) in new[] { (o, 0.0, -10.0, 30.0), (o, 38, 26, 17), (o2, -30, 0, 24), (o2, -64, 44, 14) })
            S(at, 0, WHITE, 2, x, y - r, x + r * 0.24, y - r * 0.24, x + r, y, x + r * 0.24, y + r * 0.24, x, y + r, x - r * 0.24, y + r * 0.24, x - r, y, x - r * 0.24, y - r * 0.24);
    }

    // ---------- the shapes ----------
    static readonly V[] HOOD = Pts(-122, 130, -132, 98, -100, 66, 100, 66, 132, 98, 122, 130, 88, 152, -88, 152), LINING = Pts(-84, 120, -88, 96, -60, 80, 60, 80, 88, 96, 84, 120, 56, 146, -56, 146),
        LEG = Pts(6, 240, 82, 240, 78, 326, 70, 340, 20, 340, 12, 326), CUFF = Pts(18, 328, 72, 328, 72, 342, 18, 342),
        SHOE = Pts(12, 338, 62, 336, 78, 350, 100, 356, 104, 372, 12, 372), SHOE_BACK = Pts(12, 336, 44, 335, 38, 352, 12, 356), SHOE_TOE = Pts(76, 350, 100, 355, 103, 364, 74, 364), SHOE_BAR = Pts(44, 352, 66, 344, 70, 350, 50, 361), SOLE = Pts(10, 366, 106, 366, 106, 375, 10, 375),
        JACKET = Pts(-84, 122, 84, 122, 100, 176, 98, 256, -98, 256, -100, 176), HOODIE = Pts(-34, 116, 34, 116, 24, 258, -24, 258), HEM = Pts(-98, 242, 98, 242, 98, 258, -98, 258),
        PLACKET = Pts(30, 118, 40, 118, 32, 258, 20, 258), POCKET = Pts(46, 166, 84, 164, 84, 194, 65, 204, 46, 195), BUTTON = Pts(62, 188, 69, 188, 69, 195, 62, 195), COLLAR = Pts(26, 112, 72, 108, 92, 136, 58, 156, 34, 140),
        EAR = Pts(98, -16, 122, -22, 128, 8, 112, 34, 98, 30), EAR_IN = Pts(106, -8, 117, -10, 118, 8, 108, 18),
        FACE_SHADE = Pts(60, -110, 130, -110, 130, 130, 34, 130, 74, 30), HAIR_SHADE = Pts(-110, -100, 110, -100, 110, -50, 70, -26, 30, -54, -30, -28, -80, -20, -110, -6),
        BEARD_SHADE = Pts(56, 30, 120, -10, 120, 140, 10, 150, 60, 96), BEARD_BITS = Pts(-78, 64, -60, 92, -34, 112, -86, 30), CHEEK = Pts(66, 30, 88, 24, 86, 37, 68, 42), NOSE = Pts(-8, 14, 6, 12, 13, 28, -11, 29),
        BRIDGE = Pts(-15, -10, 15, -10, 13, -1, -13, -1), RIM = Pts(-36, -30, -24, -37, 26, -37, 38, -28, 37, 20, 24, 33, -22, 33, -36, 18), SLANT = Pts(-22, -40, -8, -40, -26, 40, -40, 40),
        HAIR_BACK = Pts(-116, 60, -148, 30, -132, -4, -168, -34, -152, -92, -122, -100, -124, -156, -66, -184, -34, -170, 4, -204, 66, -202, 90, -176, 136, -168, 142, -120, 170, -96, 162, -40, 138, -18, 152, 24, 120, 60, 60, 40, -60, 40),
        HAIR_L = Pts(26, -150, -52, -160, -116, -116, -142, -52, -138, 2, -120, 44, -108, 2, -94, 20, -86, -26, -64, -6, -56, -44, -26, -24, -16, -62, 30, -88),
        HAIR_R = Pts(14, -150, 76, -154, 124, -110, 146, -50, 140, 4, 122, 46, 112, 0, 97, 16, 90, -34, 66, -18, 58, -60, 24, -88);
    static readonly V[] HOOD_UP = Pts(-118, 130, -146, 72, -158, -10, -154, -90, -122, -160, -60, -204, 8, -216, 66, -202, 124, -158, 155, -88, 158, -8, 146, 72, 118, 130), // left to right, over the top
        HOOD_IN = Pts(84, 124, 106, 68, 114, 0, 110, -64, 88, -112, 46, -138, 0, -144, -46, -138, -88, -112, -110, -64, -114, 0, -106, 68, -84, 124), // the opening, back again
        HOOD_EDGE = Pts(-95, 126, -117, 70, -125, 0, -120, -68, -96, -121, -50, -149, 0, -155, 50, -149, 96, -121, 120, -68, 125, 0, 117, 70, 95, 126);
    static readonly V[][] SHINE = { Pts(-92, -118, -34, -146, 6, -142, -48, -118, -82, -78), Pts(-122, -52, -108, -84, -104, -40, -116, -6), Pts(44, -142, 84, -134, 112, -96, 92, -108), Pts(122, -60, 130, -40, 128, -8, 118, -34) };
}
