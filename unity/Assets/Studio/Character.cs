// The character: eight looks made of drawn parts (Resources/Looks.json, art in unity/art/looks.html), moved by the face.
// Units: head centre = 0,0; x right, y down, z toward the viewer.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

// Each mood changes the face; the camera still drives lips, blinks and head on top.
public struct Mood
{
    public double lid, wide, browY, browTilt, skew, smile, happyEyes, dark, pupil, glow, heart, tears, vein, blush, cracks, shade, shake;

    public void Follow(in Mood to, double dt, double tau)
    {
        double k = 1 - Math.Exp(-dt / tau);
        lid += (to.lid - lid) * k; wide += (to.wide - wide) * k; browY += (to.browY - browY) * k; browTilt += (to.browTilt - browTilt) * k;
        skew += (to.skew - skew) * k; smile += (to.smile - smile) * k; happyEyes += (to.happyEyes - happyEyes) * k; dark += (to.dark - dark) * k;
        pupil += (to.pupil - pupil) * k; glow += (to.glow - glow) * k; heart += (to.heart - heart) * k; tears += (to.tears - tears) * k;
        vein += (to.vein - vein) * k; blush += (to.blush - blush) * k; cracks += (to.cracks - cracks) * k; shade += (to.shade - shade) * k; shake += (to.shake - shake) * k;
    }
}

// What is worn. Head, outfit and mask can each come from another look.
[Serializable]
public class Gear
{
    public int look, outfit, maskOf; // 0..7
    public int goggles = 1; // 0 off, 1 on the forehead, 2 over the eyes
    public bool mask = true, hood, horns, halo;
}

[Serializable]
public class Part
{
    public string kind, cmd, fill, stroke; // cmd: M L C Z; fill: "#rrggbb", or "@h" = the look's hair colors, and so on
    public double[] pts, dash;
    public double width, alpha, y0, y1;
    public bool butt;
}

[Serializable]
public class Look
{
    public string name, sleeve, glove, brow;
    public double jaw; // how far the mask drops when talking
    public int goggles, mask, hood, scope;
    public string[] h, b, m, s; // colors: hair, cloth, mask, skin
    public Part[] layers;
}

public static class Character
{
    [Serializable] class File { public Look[] looks; }
    public const string INK = "#0a0810";
    static Look[] all;
    public static Look[] Looks => all ??= JsonUtility.FromJson<File>(Resources.Load<TextAsset>("Looks").text).looks; // 8 looks, then the shared parts
    public static readonly string[] MOOD_NAMES = { "calm", "joy", "smug", "rage", "sad", "shock", "love", "void", "inferno", "zapped" }; // the last two change blocky himself, see Forms.cs
    public static readonly Dictionary<string, Mood> MOODS = new()
    {
        ["calm"] = new Mood { lid = 0.9, pupil = 1, glow = 0.35 },
        ["joy"] = new Mood { lid = 1, pupil = 1, browY = -9, smile = 0.9, happyEyes = 1, blush = 0.8, glow = 0.5 },
        ["smug"] = new Mood { lid = 0.58, pupil = 1, browTilt = 0.25, skew = 1, smile = 0.55, glow = 0.55 },
        ["rage"] = new Mood { lid = 0.82, browY = 9, browTilt = 1, smile = -0.7, dark = 1, pupil = 0.5, glow = 1, vein = 1, shade = 0.7, shake = 1 },
        ["sad"] = new Mood { lid = 0.7, browY = -3, browTilt = -0.9, smile = -0.7, glow = 0.15, tears = 1, pupil = 1.15 },
        ["shock"] = new Mood { lid = 1, wide = 0.3, browY = -20, browTilt = -0.3, smile = -0.2, pupil = 0.4, glow = 0.2 },
        ["love"] = new Mood { lid = 1, pupil = 1, browY = -8, browTilt = -0.35, smile = 0.7, heart = 1, blush = 1, glow = 0.7 },
        ["void"] = new Mood { lid = 1, wide = 0.12, browY = 4, browTilt = 0.35, smile = 0.35, dark = 1, pupil = 0.25, glow = 1, cracks = 1, shade = 1 },
        ["inferno"] = new Mood { lid = 0.82, browY = 9, browTilt = 1, smile = -0.7, dark = 1, pupil = 0.5, glow = 1, vein = 1, shade = 0.7, shake = 1 }, ["zapped"] = new Mood { lid = 1, wide = 0.3, browY = -20, smile = -0.2, pupil = 0.4, glow = 0.2, shake = 1 },
    };

    public static Color With(Color c, double a) { c.a = (float)a; return c; }
    static Color A(int r, int g, int b, double a) => new(r / 255f, g / 255f, b / 255f, (float)a);

    // The reds in the art follow the glow color.
    static readonly HashSet<string> REDS = new() { "#ff2b40", "#ff4a5a", "#c3142a", "#8d1426", "#7d1226", "#7d0a1c", "#6d0c1c", "#5a0a18", "#5a0f1c", "#3a0a16", "#2b0812" };
    public static Color Tint(string hex, Color rgb)
    {
        if (hex == "#ff7a80") return Color.Lerp(rgb, Color.white, 0.35f);
        if (hex == "#ffc9c4") return Color.Lerp(rgb, Color.white, 0.75f);
        Color c = ((Brush)hex).a;
        return REDS.Contains(hex) ? With(rgb * c.r, 1) : c;
    }

    public static void HeartPath(Pen pen, V o, double r) => pen.M((o.x, o.y + r))
        .C((o.x - r * 1.7, o.y - r * 0.2), (o.x - r * 0.8, o.y - r * 1.3), (o.x, o.y - r * 0.4))
        .C((o.x + r * 0.8, o.y - r * 1.3), (o.x + r * 1.7, o.y - r * 0.2), (o.x, o.y + r));

    // Depth of the face at x,y; 0 at its edge.
    static double Z(double x, double y) => 120 * Math.Sqrt(Math.Max(0, 1 - Math.Pow(x / 118, 2) - Math.Pow(y / (y > 0 ? 220 : 230), 2)));
    static double Smooth(double v) { v = Clamp(v); return v * v * (3 - 2 * v); }

    static readonly int[] D2 = { -1, 1 };
    static readonly string[] MASK = { "strap", "mask", "top", "jaw", "hose", "canL", "canR", "canC" };

    // yaw, pitch, roll in radians; side -1..1; sway = hair spring; t in seconds; horn, ring: 0..1 while they grow in and out.
    // Returns where the head and body sit, so the arms can hang on them.
    public static (V head, V body) Draw(Pen pen, Face f, in Mood mood, Gear gear, double horn, double ring, double yaw, double pitch, double roll, double side, V sway, double t, Color rgb)
    {
        Mood m = mood;
        Look look = Looks[gear.look], outfit = Looks[gear.outfit], masks = Looks[gear.maskOf], shared = Looks[8];
        double breath = Math.Sin(t * 1.6) * 3;
        double cy = Math.Cos(yaw), sy = Math.Sin(yaw), cp = Math.Cos(pitch), sp = Math.Sin(pitch), cr = Math.Cos(roll), sr = Math.Sin(roll);
        const double PIVOT = 190; // the neck: the head turns and tilts around it
        double chin = f.open * 14, drop = f.open * masks.jaw;

        // Head point -> canvas. w = how loosely it hangs (hair tips).
        V P(double x, double y, double z = 0, double w = 0)
        {
            double x1 = x * cy + z * sy, z1 = z * cy - x * sy, y1 = y * cp + z1 * sp;
            double px = x1 + sway.x * w, py = y1 + sway.y * w - PIVOT;
            return (px * cr - py * sr + side * 34, px * sr + py * cr + PIVOT + breath * 0.6);
        }
        // Body point: follows a little. The art stops at 460; stretch it below the frame.
        V B(double x, double y, double k = 0.4) => (x + side * 34 * k + yaw * 14 * k, (y >= 438 && y <= 470 ? y + 340 : y) + breath * k);
        V F(double x, double y, double lift = 0) => P(x, y, Z(x, y) + lift);
        V Between(V a, V b, double k) => (Mix(b.x, a.x, k), Mix(b.y, a.y, k)); // k 1 = a
        Brush R(double a = 1) => With(rgb, a);
        void Paint(Brush fill, Brush stroke = default, double width = 3) => pen.Paint(fill, stroke, width);
        Brush none = default;
        double Fall(double y) => drop * Smooth((y - 60) / 70); // lower half of the mask drops with the jaw

        // Where a point of a part goes. (ox, oy) = middle of the part, for things that must keep their shape.
        V At(string kind, double x, double y, double ox, double oy)
        {
            switch (kind)
            {
                case "body": return B(x, y);
                case "tank": return B(x, y, 0.25);
                case "neck": return Between(P(x, y, 10), B(x, y), Clamp((214 - y) / 110));
                case "hose": return Between(P(x, y + Fall(y), 80), B(x, y), Clamp((235 - y) / 100));
                case "face": case "mark": return F(x, y + chin * Smooth((y - 80) / 80), kind == "mark" ? 2 : 0);
                case "strap": return F(x, y, 5);
                case "mask": return P(x, y + Fall(y), Z(x, y) + 14);
                case "top": return F(x, y, 18);
                case "jaw": return P(x, y + drop, Z(x, y) + 18);
                case "canL": case "canR": case "canC": return P(x, y + Fall(oy), Z(ox, oy) + 32);
                case "back": return P(x, y, -45, Clamp((y + 60) / 250) * 0.8);
                case "hair": case "hoodHair": return P(x, y, Z(x, y) + 16, Clamp((y + 90) / 260) * 0.5 + Clamp((-190 - y) / 120) * 0.4);
                case "hoodBack": return Between(P(x, y, -40), B(x, y), Clamp((250 - y) / 120));
                case "hoodFront": return P(x, y, 35);
                case "gogDown": case "gogShine": return F(x, y, 28);
                default: return F(x, y, 26); // goggles on the forehead
            }
        }
        V Hang(double x, double y) => B(x * 0.84, y * 0.84 + 176); // the mask, taken off, rests on the chest

        void Trace(Part q, Func<double, double, V> at)
        {
            pen.New();
            var c = q.pts; int i = 0;
            V Next() { i += 2; return at(c[i - 2], c[i - 1]); }
            foreach (char k in q.cmd)
                if (k == 'M') pen.Move(Next()); else if (k == 'L') pen.L(Next()); else if (k == 'Z') pen.Z();
                else { V a = Next(), b = Next(); pen.C(a, b, Next()); }
        }
        (double x, double y) Middle(Part q)
        {
            double x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
            for (int i = 0; i < q.pts.Length; i += 2) { x0 = Math.Min(x0, q.pts[i]); x1 = Math.Max(x1, q.pts[i]); y0 = Math.Min(y0, q.pts[i + 1]); y1 = Math.Max(y1, q.pts[i + 1]); }
            return ((x0 + x1) / 2, (y0 + y1) / 2);
        }
        // Draw the parts of these kinds, in the order of the art.
        void Show(Look from, bool hang, params string[] kinds)
        {
            (double x, double y) can = default; string last = "";
            foreach (var q in from.layers)
            {
                if (Array.IndexOf(kinds, q.kind) < 0) continue;
                if (q.kind.StartsWith("can") && q.kind != last) can = Middle(q); // its first piece is the full disc
                last = q.kind;
                string kind = q.kind; var (ox, oy) = can;
                Func<double, double, V> at = hang ? Hang : (x, y) => At(kind, x, y, ox, oy);
                Trace(q, at);
                Brush fill = none;
                if (q.fill.StartsWith("@"))
                {
                    var c = q.fill switch { "@h" => (from == shared ? look : from).h, "@b" => (from == shared ? outfit : from).b, "@m" => from.m, "@s" => from.s, _ => GLASS };
                    double y0 = at(0, q.y0).y, y1 = at(0, q.y1).y;
                    fill = c.Length == 3 ? pen.Fade(y0, y1, Tint(c[0], rgb), Tint(c[1], rgb), Tint(c[2], rgb)) : pen.Fade(y0, y1, Tint(c[0], rgb), Tint(c[1], rgb));
                }
                else if (q.fill != "") fill = Tint(q.fill, rgb);
                pen.Alpha = q.alpha; pen.Butt = q.butt; if (q.dash is { Length: 2 } d) pen.Dash = (d[0], d[1], 0);
                Paint(fill, q.stroke == "" ? none : Tint(q.stroke, rgb), q.width);
                pen.Alpha = 1; pen.Butt = false; pen.Dash = null;
            }
        }

        // ---- halo, floating behind the head: a ring broken into drifting pieces ----
        if (ring > 0.02)
        {
            pen.Save(); pen.Alpha = ring;
            double lift = -300 - (1 - ring) * 60 + Math.Sin(t * 1.3) * 5;
            foreach (var (from, to, drift) in new[] { (0.1, 1.2, 0.0), (1.35, 2.5, 0.05), (2.62, 2.95, 0.22), (3.15, 4.4, 0.0), (4.62, 4.8, 0.26), (4.95, 5.95, 0.03) })
            {
                double k = 1 + drift + Math.Sin(t * 1.7 + from * 3) * drift * 0.3, spin = t * 0.12;
                pen.New();
                for (int i = 0; i <= 14; i++) { double a = Mix(from, to, i / 14.0) + spin; pen.L(P(Math.Cos(a) * 128 * k, lift + Math.Sin(a) * 34 * k, -20 + Math.Sin(a) * 60)); }
                pen.Butt = true;
                pen.Stroke(R(0.25), 26); pen.Stroke(R(), 11); pen.Stroke(A(255, 205, 200, 0.9), 3.5);
            }
            pen.Butt = false;
            pen.Glow(P(0, lift, -20), 190, rgb, 0.3);
            pen.Restore();
        }

        if (gear.hood) Show(shared, false, "hoodBack"); else Show(look, false, "back");
        Show(outfit, false, "tank");
        Show(look, false, "neck");
        Show(outfit, false, "body");
        if (!gear.mask)
        {
            foreach (int d in D2) { pen.M(N(d * 84, 192)).L(Hang(d * 74, 90)); Paint(none, "#17141d", 9); }
            Show(masks, true, "mask", "top", "jaw", "canL", "canR", "canC");
        }
        V N(double x, double y) => Between(P(x, y, 10), B(x, y), Clamp((214 - y) / 110));

        // They grow in and out.
        void Horns()
        {
            if (horn <= 0.02) return;
            foreach (int d in D2)
            {
                double g = horn;
                V H(double x, double y) => P(d * Mix(92, x, g), Mix(-168, y, g) + 30, 20);
                pen.M(H(58, -188)).C(H(74, -250), H(150, -268), H(148, -338)).C(H(186, -262), H(150, -205), H(112, -158)).Z();
                Paint(pen.Fade(-310, -140, R(), "#2a1f2c", "#141018"), INK, 4);
                for (int i = 0; i < 4; i++) { double k = i / 4.0; pen.M(H(70 + k * 58, -200 - k * 52)).Q(H(92 + k * 56, -196 - k * 50), H(114 + k * 42, -178 - k * 58)); Paint(none, A(0, 0, 0, 0.5), 3); }
            }
        }
        Horns();

        // ---- face ----
        Show(look, false, "face", "mark");
        if (m.shade > 0.01) // cold gloom over the eyes for the darkest moods
        {
            Part skin = look.layers.Where(q => q.kind == "face" && q.fill == "@s").OrderByDescending(q => q.pts.Length).First();
            pen.Save(); Trace(skin, (x, y) => At("face", x, y, 0, 0)); pen.Clip();
            double y0 = F(0, -110).y, y1 = F(0, 75).y;
            pen.Rect(-400, y0 - 200, 800, y1 - y0 + 200); Paint(pen.Fade(y0, y1, A(14, 6, 22, 0.7 * m.shade), A(14, 6, 22, 0)));
            pen.Restore();
        }
        if (m.blush > 0.01) foreach (int d in D2)
        {
            V b = F(d * 72, 52);
            pen.Glow(b, 36, A(225, 60, 100, 1), 0.5 * m.blush);
            for (int i = -1; i < 2; i++) { pen.M((b.x + i * 10 + 3, b.y - 5)).L((b.x + i * 10 - 3, b.y + 5)); Paint(none, A(170, 30, 70, 0.55 * m.blush), 2.5); }
        }
        if (m.cracks > 0.01) // spreading from the eyes
        {
            pen.Alpha = m.cracks;
            foreach (var line in CRACKS) { pen.New(); foreach (var q in line) pen.L(F(q.x, q.y)); Paint(none, R(0.35), 8); Paint(none, INK, 3.5); }
            pen.Alpha = 1;
        }
        if (!gear.mask) Mouth();

        void Mouth()
        {
            V J(double x, double y) => F(x, y + chin * Smooth((y - 80) / 80));
            foreach (int d in D2) { pen.M(F(d * 6, 28)).C(F(d * 8, 44), F(d * 13, 58), F(d * 12, 66)); if (d > 0) Paint(none, A(110, 66, 84, 0.45), 3); }
            pen.M(F(-13, 66, 8)).C(F(-6, 74, 12), F(8, 74, 12), F(13, 66, 8)); Paint(none, A(110, 66, 84, 0.9), 3);
            double smile = Clamp(m.smile + f.smile * 0.8, -1, 1.2), open = Clamp(f.open), half = 32 + 11 * f.wide + 8 * Math.Max(0, smile) - 14 * f.round + 4 * open;
            double up = m.skew * 7 + 3, my = 112;
            V L = F(-half, my - smile * 8 + up * 0.3), Rt = F(half, my - smile * 8 - up);
            double dip = my + smile * 7 - open * 3;
            if (open > 0.06)
            {
                double low = my + 8 + open * 46;
                void Lips() => pen.M(L).C(F(-half * 0.4, dip), F(half * 0.4, dip), Rt).C(F(half * 0.9, low), F(half * 0.3, low + 4), F(0, low + 4)).C(F(-half * 0.3, low + 4), F(-half * 0.9, low), L);
                Lips(); Paint("#260812");
                pen.Save(); Lips(); pen.Clip();
                pen.Ellipse(F(0, low + 6 - open * 6), half * 0.62, 9 + open * 10); Paint("#8f2c4a");
                pen.M(F(-half, my - 22)).L(F(-half * 0.8, dip + 5)).Q(F(0, dip + 9), F(half * 0.8, dip + 5)).L(F(half, my - 22)).Z(); Paint("#efe6ea");
                pen.Restore();
                foreach (int d in D2) { double q = half * 0.52 * d; pen.M(F(q - 5, dip + 3)).L(F(q + 1, dip + 9 + 11 * Math.Min(1, open * 2.5))).L(F(q + 6, dip + 3)); Paint("#f7f0f3"); }
                Lips(); Paint(none, INK, 3.5);
            }
            else
            {
                pen.M(L).C(F(-half * 0.4, dip + 2), F(half * 0.4, dip + 2), Rt); Paint(none, "#3a1420", 4.5);
                V a = F(half * 0.55, dip); double k = Clamp((smile + 0.1) * 3); // one fang shows, unless the mouth turns down
                if (k > 0) { pen.M((a.x - 5, a.y)).L((a.x + 1, a.y + 14 * k)).L((a.x + 6, a.y - 2)); Paint("#f7f0f3", INK, 1.5); }
            }
            pen.M(J(-12, my + 24 + open * 30)).Q(J(0, my + 28 + open * 30), J(12, my + 24 + open * 30)); Paint(none, A(110, 66, 84, 0.6), 3);
        }

        // ---- eyes ----
        var iris = new List<(V c, double open)>();
        if (gear.goggles < 2) foreach (int d in D2)
        {
            double blink = d > 0 ? f.blinkL : f.blinkR; // the avatar's left eye is on the viewer's right
            double open = Clamp((m.lid + m.wide + f.browUp * 0.15 - (d < 0 ? m.skew * 0.1 : 0)) * (1 - blink) * (1 - m.happyEyes), 0, 1.35);
            V E(double x, double y, double lift = 0) => F(d * x, y, lift);
            if (d < 0 && look.scope > 0) Scope(open);
            else
            {
                double tilt = m.browTilt * 4 * open, t1 = Mix(34, 6, open), t2 = Mix(37, -1, open), outY = Mix(26, 11, open), inY = 27 + tilt;
                if (m.happyEyes > 0.5) { pen.M(E(28, 28)).Q(E(58, -6), E(90, 24)); Paint(none, INK, 7); }
                else
                {
                    Pen Top(Pen p) => p.C(E(40, t1 + tilt), E(66, t2), E(88, outY));
                    void Shape() => Top(pen.M(E(27, inY))).C(E(84, 30), E(66, 37), E(50, 36)).C(E(40, 35), E(32, 32), E(27, inY));
                    if (open > 0.05)
                    {
                        Shape(); double v = Mix(1, 0.1, m.dark); Paint(new Color((float)(0.914 * v), (float)(0.878 * v), (float)(0.902 * v)));
                        pen.Save(); Shape(); pen.Clip();
                        V c = F(d * 58 + f.gx * 13, 19 + f.gy * 7); iris.Add((c, open));
                        double sx = Clamp(cy + d * 0.25 * sy, 0.5, 1.05);
                        pen.Ellipse(c, 14.5 * sx, 17.5, roll); Paint(pen.Linear((0, c.y - 17), (0, c.y + 18), "#12040a", R(), Color.Lerp(rgb, Color.white, 0.7f), 0.5), "#16060c", 3);
                        if (m.heart > 0.5) { HeartPath(pen, c, 11 * sx); Paint("#fff0f4"); }
                        else { pen.Ellipse(c, Clamp(5.5 * m.pupil, 2, 8) * sx, Clamp(6.5 * m.pupil, 2.2, 9)); Paint("#0a0308"); }
                        pen.Arc((c.x - 5, c.y - 6), 4); Paint(With(Color.white, 0.95));
                        Top(pen.M(E(20, inY + 1))).C(E(66, t2 + 7), E(40, t1 + 7 + tilt), E(20, inY + 6)); Paint(A(26, 10, 30, 0.4));
                        pen.Restore();
                    }
                    pen.M(E(22, inY + 2)).C(E(40, t1 - 3 + tilt), E(66, t2 - 5), E(96, outY - 1)).C(E(70, t2 + 4), E(44, t1 + 5 + tilt), E(27, inY + 1)); Paint(INK, INK, 3);
                    pen.M(E(44, 42)).C(E(56, 45), E(70, 42), E(80, 34)); Paint(none, A(109, 72, 96, 0.8), 2.5);
                }
            }
            // brow: + tilt = inner end down (angry)
            double by = m.browY - f.browUp * 13 + f.browDown * 7 - (d > 0 ? m.skew * 12 : 0), tl = m.browTilt * 11 + f.browDown * 4;
            V W(double x, double y) => E(x, y + by + tl * Mix(1, -0.5, (x - 18) / 84), 6);
            pen.M(W(18, 4)).C(W(42, -14), W(72, -22), W(102, -18)).L(W(100, -6)).C(W(74, -8), W(46, -2), W(20, 14)).Z(); Paint(Tint(look.brow, rgb), INK, 2);
        }

        void Scope(double open) // machine eye: the lens closes instead of a lid
        {
            V X(double x, double y) => F(-x, y, 6);
            pen.M(X(20, 18)).C(X(22, -14), X(90, -18), X(98, 14)).C(X(96, 46), X(28, 50), X(20, 18)).Z(); Paint("#3a404e", INK, 5);
            V c = P(-58, 17, Z(58, 17) + 10); pen.Arc(c, 24); Paint("#0d0f14", "#6d7488", 5);
            double k = m.happyEyes > 0.5 ? 0.8 : Clamp(open, 0, 1.2); V q = (c.x + f.gx * 7, c.y + f.gy * 6);
            if (m.happyEyes > 0.5) { pen.M((c.x - 13, c.y + 5)).Q((c.x, c.y - 15), (c.x + 13, c.y + 5)); Paint(none, R(), 7); }
            else if (k < 0.15) { pen.M((c.x - 15, c.y)).L((c.x + 15, c.y)); Paint(none, R(0.7), 4); }
            else if (m.heart > 0.5) { HeartPath(pen, q, 14); Paint(R()); }
            else { pen.Arc(q, 12 * k * Mix(0.6, 1, Clamp(m.pupil))); Paint(R()); pen.Arc(q, 5 * k); Paint(Color.Lerp(rgb, Color.white, 0.8f)); }
            iris.Add((q, k));
        }

        // ---- mask ----
        if (gear.mask)
        {
            bool tanks = outfit.layers.Any(q => q.kind == "tank"); // no tanks, no hoses
            Show(masks, false, tanks ? MASK : MASK.Where(x => x != "hose").ToArray());
            pen.Save(); pen.Add = true; // its lights beat with your voice
            double beat = 0.12 + f.open * 0.75 + m.glow * 0.12;
            foreach (string kind in new[] { "canL", "canR", "canC" })
                if (masks.layers.FirstOrDefault(q => q.kind == kind) is { } disc) { var (x, y) = Middle(disc); pen.Glow(At(kind, x, y, x, y), 46 + f.open * 26, rgb, beat); }
            pen.Glow(P(0, 118 + Fall(118), 110), 52 + f.open * 24, rgb, beat * 0.6);
            pen.Restore();
        }
        if (m.tears > 0.01) foreach (int d in D2)
        {
            pen.Alpha = m.tears;
            double k = (t * 0.55 + (d > 0 ? 0.45 : 0)) % 1; V q = F(d * 62, 42 + k * 90, 18);
            pen.M(F(d * 56, 38, 16)).L(F(d * 58, 38 + k * 90, 16)).L(F(d * 66, 38 + k * 90, 16)).L(F(d * 68, 38, 16)).Z(); Paint(A(170, 205, 255, 0.4));
            pen.Ellipse(q, 5.5, 9); Paint(A(205, 228, 255, 0.95 * (1 - k * k)));
            pen.Alpha = 1;
        }

        // ---- hair, goggles, hood ----
        if (gear.hood) Show(shared, false, "hoodHair"); else Show(look, false, "hair");
        if (gear.goggles == 1) Show(shared, false, "gogUp");
        if (gear.goggles == 2)
        {
            Show(shared, false, "gogDown");
            foreach (int d in D2) Lens(d);
            Show(shared, false, "gogShine");
        }
        if (gear.hood) Show(shared, false, "hoodFront");

        void Lens(int d) // light in the glass; its shape carries the mood
        {
            double blink = d > 0 ? f.blinkL : f.blinkR, o = Clamp((m.lid + m.wide + f.browUp * 0.2 - f.browDown * 0.2) * (1 - blink), 0, 1.3), tl = m.browTilt * 9 + f.browDown * 4;
            double gx = f.gx * 7 * d, gy = f.gy * 6;
            V X(double x, double y) => F(d * (x + gx), y + gy, 30);
            Brush hot = Color.Lerp(rgb, Color.white, 0.8f); V c = X(63, 6);
            pen.Glow(c, 58, rgb, 0.35 + 0.35 * m.glow); iris.Add((c, Math.Max(0.3, o)));
            void Twice(double w) { Paint(none, R(), w); Paint(none, hot, w * 0.36); }
            if (m.heart > 0.5) { HeartPath(pen, c, 20); Paint(R()); HeartPath(pen, c, 10); Paint(hot); }
            else if (m.happyEyes > 0.5) { pen.M(X(38, 18)).Q(X(63, -24), X(89, 16)); Twice(11); }
            else if (o < 0.15) { pen.M(X(40, 8)).L(X(88, 6)); Twice(8); }
            else if (m.pupil < 0.45) { pen.Arc(c, 8); Paint(hot, R(), 5); if (m.cracks > 0.5) { pen.Arc(c, 20); Paint(none, R(), 3.5); } }
            else { pen.M(X(37, 12 + tl)).C(X(49, 12 - 21 * o + tl * 0.5), X(76, 8 - 24 * o - tl * 0.2), X(92, -2 - tl * 0.7)).Q(X(76, 10 + 6 * o), X(37, 12 + tl)).Z(); Paint(R(), R(), 5); pen.M(X(44, 9 + tl * 0.8)).C(X(54, 10 - 15 * o + tl * 0.4), X(74, 6 - 16 * o - tl * 0.1), X(86, 0 - tl * 0.5)); Paint(none, hot, 4); }
        }

        if (m.vein > 0.01)
        {
            V q = F(84, -48, 40); double r = 20 * m.vein * (1 + Math.Sin(t * 9) * 0.1);
            for (int i = 0; i < 4; i++)
            {
                double a = i * Math.PI / 2 + 0.3, c = Math.Cos(a), n = Math.Sin(a);
                V r2(double u, double v) => (q.x + (u * c - v * n) * r, q.y + (u * n + v * c) * r);
                pen.M(r2(0.28, 1)).Q(r2(0.24, 0.24), r2(1, 0.28)); Paint(none, INK, 9); Paint(none, R(), 5);
            }
        }
        // eye light, last so it spills over the hair
        pen.Save(); pen.Add = true;
        foreach (var (c, open) in iris)
        {
            double a = m.glow * Clamp(open * 1.6) * (0.9 + Math.Sin(t * 7) * 0.1);
            pen.Glow(c, 80, rgb, 0.4 * a);
            if (m.glow > 0.8) { pen.Save(); pen.Translate(c.x, c.y); pen.Scale(1, 0.07); pen.Glow((0, 0), 160, rgb, (m.glow - 0.8) * 4 * a); pen.Restore(); }
        }
        pen.Restore();
        return (P(0, 0, 0), B(0, 0));
    }

    static readonly string[] GLASS = { "#ff7a80", "#7d0a1c" };
    static readonly V[][] CRACKS = { new V[] { (80, 40), (90, 54), (82, 70), (92, 92) }, new V[] { (90, 54), (102, 62) }, new V[] { (-84, 38), (-92, 52), (-84, 68), (-90, 86) }, new V[] { (60, -26), (72, -50), (64, -70), (76, -94) } };
}
