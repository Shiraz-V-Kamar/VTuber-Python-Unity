// The small blocky character: flat shapes, no outlines, big springy poses. Your face and hands drive it; keys play poses on top.
// Units: head centre = 0,0 and about 600 from hair to shoes.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

public class Blocky
{
    public class Arm { public double x, y, angle; public string kind = "fist"; public bool front; }
    // What a mood or a pose adds to the live face. Angles in radians, the rest about -1..1.
    public class Pose
    {
        public double yaw, pitch, roll, smile, brow, cock, gx, gy, lean, hop, shake, open, zoom = 1, sec = 1.9;
        public string eye, mark;
        public Arm L, R; // left and right side of the picture
        public Func<double, (double lx, double ly, double la, double rx, double ry, double ra, double roll, double lean, double hop)> Move; // extra motion over time
    }
    static Arm A(double x, double y, string kind, double angle = 0, bool front = false) => new() { x = x, y = y, kind = kind, angle = angle, front = front };

    public static readonly (char key, string name, Pose pose)[] POSES =
    {
        ('a', "wave", new Pose { L = A(-190, 60, "open", -0.2), smile = 0.7, roll = 0.09, lean = 0.12, Move = q => (Math.Sin(q * 13) * 12, 0, Math.Sin(q * 13) * 0.32, 0, 0, 0, 0, 0, 0) }),
        ('s', "point", new Pose { yaw = 0.45, roll = -0.06, lean = -0.15, smile = 0.3, cock = 1, gx = 0.5, zoom = 1.25, R = A(150, 120, "point", 0.9, true) }),
        ('d', "cheer", new Pose { eye = "happy", mark = "spark", smile = 0.8, roll = 0.1, pitch = -0.1, hop = 1, zoom = 1.1, L = A(-92, 104, "fist", 0.2, true), R = A(92, 104, "fist", -0.2, true) }),
        ('j', "think", new Pose { eye = "flat", mark = "?", roll = -0.13, yaw = -0.35, cock = 1.2, gx = -0.4, gy = -0.5, zoom = 1.25, sec = 2.6, L = A(-44, 142, "fist", 0.5, true) }),
        ('k', "shock", new Pose { eye = "wide", mark = "!", smile = -0.2, pitch = -0.18, open = 0.55, hop = 0.6, L = A(-200, 40, "open", -0.5), R = A(200, 40, "open", 0.5) }),
        ('l', "angry", new Pose { eye = "angry", mark = "anger", brow = 1, smile = -0.6, pitch = 0.14, shake = 1, zoom = 1.3, L = A(-120, 170, "fist", -0.4, true), R = A(120, 170, "fist", 0.4, true) }),
        ('p', "peace", new Pose { eye = "happy", mark = "spark", smile = 0.8, roll = 0.1, cock = 0.5, zoom = 1.1, sec = 2.4, R = A(158, 40, "peace", 0.18, true) }),
        ('b', "dance", new Pose { eye = "happy", smile = 0.7, sec = 5, L = A(-150, 110, "fist"), R = A(150, 110, "fist"), Move = q => {
            double s = Math.Sin(q * 7.5); return (s * 26, s * 62, -0.2, s * 26, -s * 62, 0.2, s * 0.13, s * 0.5, Math.Abs(Math.Cos(q * 7.5)) * 18); } }),
    };
    static readonly Dictionary<string, Pose> MOODS = new()
    {
        ["calm"] = new(), ["joy"] = new() { eye = "happy", mark = "spark", smile = 0.5 }, ["smug"] = new() { eye = "flat", cock = 1.1, smile = 0.5, roll = -0.05 },
        ["rage"] = new() { eye = "angry", mark = "anger", brow = 1, smile = -0.5, shake = 0.5 }, ["sad"] = new() { eye = "sad", mark = "gloom", brow = -0.9, smile = -0.8, pitch = 0.12 },
        ["shock"] = new() { eye = "wide", mark = "!", smile = -0.2 }, ["love"] = new() { eye = "love", mark = "heart", smile = 0.7 }, ["void"] = new() { eye = "void", brow = 0.5 },
    };
    static readonly Pose NONE = new();

    Pose pose = NONE, mood = NONE;
    double age = 99, step, clock, markAge;
    string mark;
    public void Play(string name) { pose = POSES.First(p => p.name == name).pose; age = 0; }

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
    double yaw, pitch, roll, smile, brow, up, cock, gx, gy, lean, hop, open, blinkL, blinkR;
    string eye;
    public double Zoom = 1;

    class Hold { public string kind = "fist", next = "fist"; public double since; public bool front; public double x, y, a, flip = 1; }
    readonly Hold left = new(), right = new();

    // Shape of a tracked hand. Points as in Hands.cs.
    public static string Kind(P3[] p)
    {
        double D(int a, int b) => Math.Sqrt(Math.Pow(p[a].x - p[b].x, 2) + Math.Pow(p[a].y - p[b].y, 2) + Math.Pow(p[a].z - p[b].z, 2));
        bool Up(int k) => D(k + 3, 0) > D(k + 1, 0) * 1.15;
        bool i = Up(5), m = Up(9), r = Up(13), l = Up(17);
        return i && m && !r && !l ? "peace" : i && !m && !r && !l ? "point" : (i ? 1 : 0) + (m ? 1 : 0) + (r ? 1 : 0) + (l ? 1 : 0) >= 3 ? "open" : "fist";
    }

    public void Update(double dt, Face f, string moodName, double liveYaw, double livePitch, double liveRoll, double side, Hands hands, bool seen, bool camera)
    {
        step = dt; clock += dt; age += dt;
        mood = MOODS[moodName];
        bool on = age < pose.sec;
        var p = on ? pose : NONE;
        var m = on && p.eye != null ? NONE : mood; // a pose with its own face replaces the mood
        var mv = p.Move != null ? p.Move(age) : default;
        double S(string id, double v, double live = 0) => live + Spring(id, v);
        double head = on ? 0.6 : 1, wob = Math.Max(p.shake, m.shake); // you still steer the head a bit while a pose plays

        yaw = S("yaw", m.yaw + p.yaw, liveYaw * head) + Math.Sin(clock * 39) * 0.03 * wob;
        pitch = S("pitch", m.pitch + p.pitch, livePitch * head);
        roll = S("roll", m.roll + p.roll + mv.roll, liveRoll * head) + Math.Sin(clock * 2.2) * 0.015 + Math.Sin(clock * 46) * 0.012 * wob;
        lean = S("lean", p.lean + mv.lean, Clamp(side * 0.5, -0.8, 0.8)) + Math.Sin(clock * 1.6) * 0.03;
        smile = Clamp(S("smile", m.smile + p.smile, f.smile), -1, 1);
        brow = Clamp(S("brow", m.brow + p.brow, f.browDown * 0.6), -1, 1.1); up = f.browUp;
        cock = S("cock", m.cock + p.cock); gx = Clamp(S("gx", p.gx, f.gx), -1, 1); gy = Clamp(S("gy", p.gy, f.gy), -1, 1);
        hop = p.hop > 0 ? Math.Abs(Math.Sin(age * 9)) * 26 * p.hop * Math.Exp(-age * 0.9) : mv.hop;
        hop = Spring("hop", hop, 2500, 90);
        open = Math.Max(f.open, p.open);
        blinkL = f.blinkL; blinkR = f.blinkR;
        if (!seen) { double q = clock % 3.7; blinkL = blinkR = Clamp(1 - Math.Abs(q - 0.12) / 0.1); } // nobody in view: blink by itself
        eye = p.eye ?? m.eye ?? "dot";
        string now = p.mark ?? m.mark; if (now != mark) { mark = now; markAge = -0.1; } markAge += dt;
        Zoom = 1 + Spring("zoom", camera ? p.zoom - 1 : 0, 80, 18);

        foreach (var (d, h, to, track, id) in new[] { (-1, left, p.L, hands.right, "L"), (1, right, p.R, hands.left, "R") })
        {
            bool live = to == null && track.up > 0.4 && track.pts != null;
            Arm goal = to ?? A(d * 118, 236, "fist"); double flip = 1;
            if (live)
            {
                var q = track.pts;
                double x = Mix(q[0].x, q[9].x, 0.6) * 0.85, y = Mix(q[0].y, q[9].y, 0.6) * 0.85, sx = d * 78, r = Math.Sqrt((x - sx) * (x - sx) + (y - 146) * (y - 146)), k = r > 190 ? 190 / r : 1; // short arms
                double ax = q[9].x - q[0].x, ay = q[9].y - q[0].y;
                goal = A(sx + (x - sx) * k, Math.Min(146 + (y - 146) * k, 240), Kind(q), Math.Atan2(ay, ax) + Math.PI / 2, true);
                flip = (ax * (q[5].y - q[17].y) - ay * (q[5].x - q[17].x)) * d < 0 ? 1 : -1; // which side the thumb is on
            }
            if (goal.kind != h.next) { h.next = goal.kind; h.since = clock; }
            if (clock - h.since > (live ? 0.1 : 0.05)) { h.kind = h.next; h.flip = flip; }
            h.front = goal.front;
            double sk = live ? 900 : 290, sc = live ? 44 : 22;
            double turn = goal.angle + (d < 0 ? mv.la : mv.ra), was = springs.TryGetValue(id + "a", out var sa) ? sa.x : turn;
            h.x = Spring(id + "x", goal.x + (d < 0 ? mv.lx : mv.rx), sk, sc); h.y = Spring(id + "y", goal.y + (d < 0 ? mv.ly : mv.ry), sk, sc);
            h.a = Spring(id + "a", was + Math.IEEERemainder(turn - was, Math.PI * 2), sk, sc); // the short way round
        }
    }

    // ---------- drawing ----------
    const string HAIR = "#1c1220", HAIR2 = "#35222f", SKIN = "#bd7d55", SKIN_D = "#96573c", BEARD = "#271823", JK = "#2d2c3b", JK2 = "#403f53", JK_D = "#1e1d29", WHITE = "#f7ecee", INK = "#120b14";
    const double NECK = 112;
    Pen pen;
    static Color Dim(Color rgb, double k) => new(rgb.r * (float)k, rgb.g * (float)k, rgb.b * (float)k);
    static Brush Ghost(Brush b, double a) => Character.With(b.a, a);

    // Flat shape with slightly soft corners.
    void Path(IReadOnlyList<V> p, double r)
    {
        pen.New();
        for (int i = 0, n = p.Count; i < n; i++)
        {
            V o = p[(i + n - 1) % n], a = p[i], b = p[(i + 1) % n];
            double ux = o.x - a.x, uy = o.y - a.y, vx = b.x - a.x, vy = b.y - a.y, lu = Math.Max(Math.Sqrt(ux * ux + uy * uy), 1e-6), lv = Math.Max(Math.Sqrt(vx * vx + vy * vy), 1e-6);
            double half = Math.Acos(Clamp((ux * vx + uy * vy) / (lu * lv), -1, 1)) / 2, cut = Math.Min(r / Math.Max(Math.Tan(half), 1e-3), Math.Min(lu, lv) * 0.48);
            pen.L((a.x + ux / lu * cut, a.y + uy / lu * cut)).Q(a, (a.x + vx / lv * cut, a.y + vy / lv * cut));
        }
        pen.Z();
    }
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

    public static void Room(Pen pen, int w, int h, Color rgb, double t, double yaw)
    {
        double k = h / 1080.0, wide = w / k, o = t * 22 % 240;
        pen.SetTransform(k, 0, 0);
        pen.Rect(0, 0, wide, 1080); pen.Fill(Dim(rgb, 0.66));
        for (int y = -2; y < 11; y++) for (int x = -3; x < wide / 120 + 2; x++) if (((x + y) & 1) == 0) { pen.Rect(x * 120 + o - yaw * 30, y * 120 + o, 120, 120); pen.Fill(Dim(rgb, 0.74)); }
        var dark = Dim(rgb, 0.12);
        pen.Radial((wide / 2, 530), 300, 1150, Character.With(dark, 0), Character.With(dark, 0.06), Character.With(dark, 0.45));
    }

    public void Draw(Pen pen, Color rgb)
    {
        this.pen = pen;
        double t = clock, sq = 1 + hop * 0.0012 - open * 0.012, talk = open * 6, cr = Math.Cos(roll), sr = Math.Sin(roll);
        Color accentD = Dim(rgb, 0.7), tip = Dim(rgb, 0.54), tipBack = Dim(rgb, 0.27);

        pen.Save();
        pen.Ellipse((0, 372), 150 - hop * 0.8, 18); pen.Fill(new Color(0.08f, 0, 0.04f, 0.4f));
        pen.Translate(0, -hop);
        V B(double x, double y) { double k = Clamp((330 - y) / 230, 0, 1.2); return (x * (1 + (1 - sq) * 0.6) + lean * 46 * k, y + (y < 330 ? (330 - y) * (1 - sq) : 0)); }
        IEnumerable<V> Bs(V[] p, double d = 1) => p.Select(q => B(q.x * d, q.y));
        V nk = B(0, NECK);
        // z = how far a point stands out from the head; a turn slides it sideways
        V H(double x, double y, double z = 0, double w = 0, V s = default)
        {
            double x1 = x * (1 - Math.Abs(yaw) * 0.1) + z * yaw * 1.05 + s.x * w, y1 = y + z * pitch * 0.8 + s.y * w - (y < 0 ? talk * 0.35 : 0);
            return (nk.x + x1 * cr - (y1 - NECK) * sr, nk.y + x1 * sr + (y1 - NECK) * cr);
        }
        V F(double x, double y, double z = 0) => H(x, y, 34 * (1 - x / 130 * (x / 130)) + z);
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
        Fill(Bs(HOOD), JK_D, 12); Fill(Bs(LINING), accentD, 10);
        foreach (int d in new[] { -1, 1 })
        {
            Fill(Bs(LEG, d), "#191722", 6); Facet(B(d * 48, 0).x, new Color(0, 0, 0, 0.28f), 8);
            Fill(Bs(CUFF, d), "#262433", 4);
            Fill(Flip(SHOE, d), WHITE, 6); Fill(Flip(SHOE_BACK, d), INK, 4); Fill(Flip(SHOE_TOE, d), INK, 4); Fill(Flip(SHOE_BAR, d), INK, 2); Fill(Flip(SOLE, d), "#e2d3d8", 3);
        }
        foreach (var (h, d) in new[] { (left, -1), (right, 1) }) if (!h.front) DrawArm(h, d, sq, B);

        // ===== body =====
        Fill(Bs(JACKET), JK, 12); Facet(B(46, 0).x, JK_D, -14);
        Fill(Bs(HOODIE), "#15131b", 4);
        foreach (int d in new[] { -1, 1 })
        {
            Fill(Bs(PLACKET, d), JK2, 2);
            Fill(Bs(POCKET, d), d > 0 ? "#343345" : JK2, 4); Fill(Bs(BUTTON, d), WHITE, 3);
            Fill(Bs(COLLAR, d), d > 0 ? "#3a394c" : "#4b4a61", 6);
        }
        foreach (double y in new[] { 150.0, 186, 222 }) Fill(new[] { B(27, y), B(35, y), B(35, y + 8), B(27, y + 8) }, WHITE, 3);
        Fill(Bs(HEM), "#232231", 5);
        foreach (int d in new[] { -1, 1 }) // hoodie cords
        {
            V a = B(d * 15, 136), e = (B(d * 16, 200).x + sc.x * 1.1, B(0, d > 0 ? 204 : 194).y + sc.y * 0.7);
            Fill(new V[] { (a.x - 4.5, a.y), (a.x + 4.5, a.y), (e.x + 4.5, e.y), (e.x - 4.5, e.y) }, rgb, 2);
            Fill(new V[] { (e.x - 7, e.y - 4), (e.x + 7, e.y - 4), (e.x + 7, e.y + 14), (e.x - 7, e.y + 14) }, WHITE, 3);
        }

        // ===== head =====
        HairFill(Hair(HAIR_BACK, -34, 1), HAIR, tipBack, 0, 22);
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
        Fill(Fs(NOSE, 20), SKIN_D, 4);
        Mouth(F);
        foreach (int d in new[] { -1, 1 }) Lens(d, F, H, rgb);
        Fill(Fs(BRIDGE, 17), LENS, 3);

        // hair in front: two big sweeps from the parting
        HairFill(Hair(HAIR_R, 34, 0.8), "#150d18", tip, 0.55, 10);
        HairFill(Hair(HAIR_L, 40, 0.8), HAIR, tip, 0.55, 10);
        foreach (var s in SHINE) Fill(Hair(s, 42, 0.8), HAIR2, 4);
        foreach (int d in new[] { -1, 1 }) // two loose tufts
        {
            double w = d < 0 ? 15 : 14; V a = H(d < 0 ? 6 : 20, -158, 20), e = d < 0 ? H(-34, -230, 10, 0.55, sf) : H(66, -234, 10, 0.5, sf), m = ((a.x + e.x) / 2 + d * 13, (a.y + e.y) / 2 + 6);
            Fill(new V[] { (a.x - w, a.y), (m.x - w * 0.75, m.y), e, (m.x + w * 0.75, m.y + 5), (a.x + w, a.y + 4) }, HAIR, 5);
        }
        foreach (var (h, d) in new[] { (left, -1), (right, 1) }) if (h.front) DrawArm(h, d, sq, B);
        Mark(H(176, -128), H(-150, -160), rgb);
        pen.Restore();
    }

    void Mouth(Func<double, double, double, V> F)
    {
        double w = 22 + smile * 9 - (eye == "wide" ? 8 : 0), y = 62;
        V[] M(params double[] n) => Pts(n).Select(q => F(q.x, q.y, 6)).ToArray();
        if (open > 0.08)
        {
            double h = 8 + open * 34;
            Fill(M(-w, y - smile * 4, -w * 0.4, y - 2, w * 0.4, y - 2, w, y - smile * 4 - 2, w * 0.72, y + h * 0.75, w * 0.2, y + h, -w * 0.3, y + h, -w * 0.76, y + h * 0.7), "#5c0a1e", 5);
            pen.Save(); pen.Clip();
            Fill(M(-w, y + h * 0.55, w * 0.1, y + h * 0.42, w, y + h * 0.6, w, y + h + 8, -w, y + h + 8), "#ff6d78", 4);
            Fill(M(-w - 4, y - 14, w + 4, y - 14, w + 4, y + 5, -w - 4, y + 4), "#ffffff", 2);
            pen.Restore();
        }
        else Fill(M(-w, y - smile * 7, -w * 0.5, y + smile * 3, w * 0.5, y + smile * 3, w + 2, y - smile * 9 - 1, w + 2, y - smile * 9 + 5, w * 0.5, y + smile * 3 + 7, -w * 0.5, y + smile * 3 + 7, -w, y - smile * 7 + 6), "#e07a6c", 3);
    }

    const string LENS = "#ece6f2";
    void Lens(int d, Func<double, double, double, V> F, Func<double, double, double, double, V, V> H, Color rgb)
    {
        V[] G(double k, double ox = 0, double oy = 0) => RIM.Select(q => { var p = F(d * (49 + q.x * k), -2 + q.y * k, 14); return new V(p.x + ox, p.y + oy); }).ToArray();
        Fill(G(1, 4, 8), new Color(0.23f, 0.04f, 0.1f, 0.28f), 9); Fill(G(1), LENS, 9);
        Fill(G(0.8), d > 0 ? "#a96a48" : "#cb8c63", 7);
        pen.Save(); pen.Clip();
        double cx = d * 48 + gx * 10, cy = gy * 9, seen = 1 - (d < 0 ? blinkR : blinkL);
        void E(Brush c, double r, params double[] n) => Fill(Pts(n).Select(q => F(cx + q.x, cy + q.y, 14)), c, r);
        if (eye == "happy") E(INK, 3, -d * 17, -19, -d * 19, -10, d * 7, 0, -d * 19, 11, -d * 16, 20, d * 21, 4, d * 21, -4);
        else if (seen < 0.3) E(INK, 3, -18, -1, 18, -3, 18, 4, -18, 6);
        else if (eye == "wide") { E("#ffffff", 9, -19, -8, -9, -20, 9, -20, 19, -8, 19, 8, 9, 20, -9, 20, -19, 8); E(INK, 6, -7, -7, 7, -7, 7, 7, -7, 7); }
        else if (eye == "love") { double k = 1 + Math.Sin(clock * 7) * 0.08; E(rgb, 4, Pts(0, 21, -21, 0, -20, -13, -10, -19, 0, -10, 10, -19, 20, -13, 21, 0).SelectMany(q => new[] { q.x * k, q.y * k }).ToArray()); E("#ffffff", 2, -13, -11, -7, -13, -7, -6, -13, -4); }
        else
        {
            double h = 21 * seen * (eye == "flat" ? 0.62 : 1); bool hollow = eye == "void";
            E(hollow ? rgb : INK, 7, -12, -h * 0.7, -6, -h, 6, -h, 12, -h * 0.7, 12, h * 0.7, 6, h, -6, h, -12, h * 0.7);
            if (hollow) E(INK, 4, -5, -h * 0.55, 5, -h * 0.55, 5, h * 0.55, -5, h * 0.55);
            else { E("#ffffff", 3, -8, -h * 0.72, 1, -h * 0.78, 1, -h * 0.2, -8, -h * 0.14); E(rgb, 2, 3, h * 0.3, 8, h * 0.25, 8, h * 0.6, 3, h * 0.65); }
            // eyelid: level, falling to the nose (angry) or away from it (sad)
            double tilt = eye == "angry" ? 16 : eye == "sad" ? -14 : 0;
            if (eye is "flat" or "angry" or "sad") E(d > 0 ? "#8a4f37" : "#b0714d", 2, -d * 30, -40, d * 30, -40, d * 30, -10 - tilt * 0.6, -d * 30, -10 + tilt);
        }
        Fill(SLANT.Select(q => F(d * 49 + q.x + yaw * 26, q.y, 14)), new Color(1, 1, 1, 0.3f), 1);
        pen.Restore();
        if (eye == "sad") { double q = clock * 0.7 % 1, y = 34 + q * 46; if (d < 0) Fill(new[] { F(-56, y - 13, 16), F(-47, y + 3, 16), F(-56, y + 11, 16), F(-65, y + 3, 16) }, new Color(0.62f, 0.85f, 1, (float)Math.Min(1, (1 - q) * 3)), 4); }
        Fill(new[] { F(d * 84, -16, 14), H(d * 112, -14, 0, 0, default), H(d * 112, -6, 0, 0, default), F(d * 84, -6, 14) }, LENS, 3);
        double by = -50 - (eye == "wide" ? 16 : 0) - up * 13 + brow * 9 - (d > 0 ? cock * 12 : 0), ti = brow * 14;
        Fill(Pts(20, by - 2 + ti, 52, by - 12, 84, by - 4 - ti * 0.3, 84, by + 6 - ti * 0.3, 52, by + 2, 21, by + 11 + ti).Select(q => F(d * q.x, q.y, 16)), HAIR, 4);
    }

    void DrawArm(Hold h, int d, double sq, Func<double, double, V> B)
    {
        V s = B(d * 78, 146), hp = (h.x + lean * 30, h.y + (1 - sq) * 60);
        double dx = hp.x - s.x, dy = hp.y - s.y, l = Math.Sqrt(dx * dx + dy * dy), bend = Math.Max(0, (132 - l * 0.5) * 0.62);
        V m = (s.x + dx * 0.5 + d * bend * 0.55, s.y + dy * 0.5 + bend * 0.55);
        void Seg(V a, V b, double w0, double w1, Brush c)
        {
            double ux = b.x - a.x, uy = b.y - a.y, n = Math.Max(Math.Sqrt(ux * ux + uy * uy), 1e-6); ux /= n; uy /= n;
            Fill(new V[] { (a.x - uy * w0 - ux * 8, a.y + ux * w0 - uy * 8), (b.x - uy * w1, b.y + ux * w1), (b.x + uy * w1, b.y - ux * w1), (a.x + uy * w0 - ux * 8, a.y - ux * w0 - uy * 8) }, c, 9);
        }
        double mx = hp.x - m.x, my = hp.y - m.y, ml = Math.Max(Math.Sqrt(mx * mx + my * my), 1);
        V wr = (hp.x - mx / ml * 26, hp.y - my / ml * 26), near = (Mix(wr.x, m.x, 0.12), Mix(wr.y, m.y, 0.12));
        Seg(s, m, 31, 33, JK); Seg(m, wr, 33, 27, d > 0 ? "#343345" : JK2); Seg(near, wr, 29, 28, JK_D);

        double c = Math.Cos(h.a), n = Math.Sin(h.a), f = d * h.flip;
        void P(Brush color, double r, params double[] q) => Fill(Pts(q).Select(p => new V(hp.x + p.x * f * c - p.y * n, hp.y + p.x * f * n + p.y * c)), color, r);
        if (h.kind == "open") { P(SKIN, 8, -34, -22, -46, -46, -34, -54, -20, -32); P(SKIN, 8, -20, -30, -20, -66, -4, -68, -4, -30); P(SKIN, 8, -3, -30, 2, -70, 18, -67, 14, -28); P(SKIN, 8, 12, -28, 26, -58, 39, -50, 30, -20); }
        if (h.kind == "peace") { P(SKIN, 8, -20, -24, -30, -72, -13, -76, -2, -28); P(SKIN, 8, 0, -26, 16, -76, 32, -69, 20, -22); }
        if (h.kind == "point") P(SKIN, 8, -10, -24, -9, -78, 9, -78, 12, -24);
        P(SKIN, 8, -32, -18, -18, -36, 16, -36, 33, -16, 30, 18, 12, 32, -16, 30, -33, 12); P(SKIN_D, 8, 10, -36, 33, -16, 30, 18, 12, 32, 2, 31, 16, 6);
        P("#cf8f66", 8, -34, 4, -44, -14, -32, -24, -14, -8, -12, 8);
        if (h.kind != "open") { P(SKIN_D, 2, -8, -14, 12, -15, 12, -10, -8, -9); P(SKIN_D, 2, -6, 0, 14, -1, 14, 4, -6, 5); }
    }

    // Comic signs beside the head.
    void Mark(V o, V o2, Color rgb)
    {
        if (mark == null || markAge <= 0) return;
        double k = Clamp(markAge / 0.16); k = k * k * (3 - 2 * k) * (1 + 0.12 * Math.Sin(clock * 16));
        void S(V at, double turn, Brush c, double r, params double[] n)
        {
            pen.Save(); pen.Translate(at.x, at.y); pen.Scale(k, k); pen.Rotate(roll + 0.25 + turn); Fill(Pts(n), c, r); pen.Restore();
        }
        if (mark == "!") { S(o, 0, WHITE, 4, -14, -50, 14, -54, 8, 2, -6, 2); S(o, 0, WHITE, 4, -8, 12, 9, 11, 8, 27, -7, 28); }
        if (mark == "?") { S(o, 0, WHITE, 3, -20, -40, -8, -56, 14, -56, 26, -40, 20, -20, 8, -10, 8, 2, -7, 2, -7, -16, 8, -30, 8, -39, -6, -39, -8, -28, -20, -30); S(o, 0, WHITE, 4, -7, 12, 8, 12, 8, 27, -7, 27); }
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
    static readonly V[][] SHINE = { Pts(-92, -118, -34, -146, 6, -142, -48, -118, -82, -78), Pts(-122, -52, -108, -84, -104, -40, -116, -6), Pts(44, -142, 84, -134, 112, -96, 92, -108), Pts(122, -60, 130, -40, 128, -8, 118, -34) };
}
