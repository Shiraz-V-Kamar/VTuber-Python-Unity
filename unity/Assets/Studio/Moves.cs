// Poses and emotions you make yourself in the Pose tab (PoseView.cs). One JSON file each in Videos/Avatar/Moves; the file name is their name.
// A move is a row of postures with a time. Between two postures he glides; one posture alone stands still.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using static Mapping;

[Serializable]
public class Grip // one hand. off: it does what it always does
{
    public bool on, front = true, turned; // front: before his body; turned: thumb on the other side
    public float x, y, turn, size = 1;
    public string kind = "fist";
}

[Serializable]
public class Posture
{
    public float at; // seconds
    public float x, lift, near = 1, lean, bow, spin, stretch = 1, shake; // body
    public float yaw, pitch, roll, head = 1; // head
    public float smile, open, brow, cock, gx, gy, eyes = 1, blush, pale; // face
    public string eye = "", mouth = "", mark = ""; // "" = as his emotion has it
    public Grip L = new(), R = new(); // left and right side of the picture
    public Posture Copy() => JsonUtility.FromJson<Posture>(JsonUtility.ToJson(this));
}

[Serializable]
public class OwnMove
{
    [NonSerialized] public string name;
    public bool emotion; // stays until the next emotion, instead of happening once
    public float sec = 2; // one round
    public int rounds = 1; // poses only; an emotion goes round and round
    public string effect = ""; // goes off with a pose
    public List<Posture> steps = new();

    // Everything that has a slider. Middle = does nothing.
    public class Dial { public string id, label, group; public float lo, hi, middle; public FieldInfo field; public float Get(Posture p) => (float)field.GetValue(p); public void Set(Posture p, float v) => field.SetValue(p, float.IsNaN(v) ? middle : Mathf.Clamp(v, lo, hi)); }
    static Dial D(string group, string id, string label, float lo, float hi, float middle = 0) => new() { group = group, id = id, label = label, lo = lo, hi = hi, middle = middle, field = typeof(Posture).GetField(id) };
    public static readonly Dial[] DIALS =
    {
        D("Body", "x", "Left, right", -700, 700), D("Body", "lift", "Down, up", -400, 500), D("Body", "near", "Farther, closer", 0.3f, 4, 1), D("Body", "lean", "Lean", -3, 3), D("Body", "bow", "Bow", -0.6f, 2),
        D("Body", "spin", "Turn over", -3.15f, 3.15f), D("Body", "stretch", "Flat, long", 0.4f, 2, 1), D("Body", "shake", "Shake", 0, 4),
        D("Head", "yaw", "Look left, right", -1.2f, 1.2f), D("Head", "pitch", "Look up, down", -1, 1), D("Head", "roll", "Tilt", -1.6f, 1.6f), D("Head", "head", "Head size", 0.4f, 2.5f, 1),
        D("Face", "smile", "Sad, smile", -2, 2), D("Face", "open", "Mouth open", 0, 2), D("Face", "brow", "Brows sad, angry", -2, 2), D("Face", "cock", "One brow up", -2, 3), D("Face", "gx", "Eyes left, right", -1, 1), D("Face", "gy", "Eyes up, down", -1, 1),
        D("Face", "eyes", "Eye size", 0.5f, 1.6f, 1), D("Face", "blush", "Blush", 0, 1), D("Face", "pale", "Pale", 0, 1),
    };
    public static readonly string[] EYES = { "", "dot", "happy", "flat", "angry", "sad", "wide", "tiny", "dart", "love", "void", "cry", "closed", "arch", "wink", "squint", "shy", "sleepy", "odd", "cool" };
    public static readonly string[] MOUTHS = { "", "line", "wavy", "smirk", "teeth", "chatter" };
    public static readonly string[] MARKS = { "", "!", "?", "??", "...", "spark", "glint", "heart", "bulb", "ha", "anger", "gloom", "sweat", "drops", "z", "shh", "1", "2", "3" };
    public static readonly string[] HANDS = { "", "fist", "open", "point", "peace", "three", "two", "thumb", "half", "mug", "phone", "pencil", "kunai", "stars" }; // "": free

    public double Lasts => emotion ? double.PositiveInfinity : sec * rounds;
    bool Loops => emotion || rounds > 1;

    // How he stands t seconds after it began.
    public Posture At(double t)
    {
        if (steps.Count == 1) return steps[0];
        double q = Loops ? emotion || t < Lasts ? t % sec : sec : Math.Min(t, sec);
        int i = steps.FindLastIndex(s => s.at <= q); if (i < 0 && !Loops) return steps[0];
        var a = steps[i < 0 ? steps.Count - 1 : i]; bool end = i == steps.Count - 1; if (end && !Loops) return a;
        var b = steps[(i + 1) % steps.Count]; double from = i < 0 ? a.at - sec : a.at, to = end ? b.at + sec : b.at;
        return Between(a, b, to - from < 1e-6 ? 0 : (q - from) / (to - from));
    }

    static Posture Between(Posture a, Posture b, double q)
    {
        float k = (float)(q * q * (3 - 2 * q)); var p = new Posture { eye = a.eye, mouth = a.mouth, mark = a.mark };
        foreach (var d in DIALS) d.field.SetValue(p, Mathf.Lerp(d.Get(a), d.Get(b), k));
        Grip G(Grip u, Grip v) => new() { on = u.on, front = u.front, turned = u.turned, kind = u.kind, x = v.on ? Mathf.Lerp(u.x, v.x, k) : u.x, y = v.on ? Mathf.Lerp(u.y, v.y, k) : u.y, turn = v.on ? Mathf.Lerp(u.turn, v.turn, k) : u.turn, size = v.on ? Mathf.Lerp(u.size, v.size, k) : u.size };
        p.L = G(a.L, b.L); p.R = G(a.R, b.R);
        return p;
    }

    // Numbers from a file can be anything.
    public bool Clean()
    {
        steps = (steps ?? new()).Where(s => s != null).ToList(); if (steps.Count == 0) return false;
        static float In(float v, float lo, float hi, float other) => float.IsNaN(v) ? other : Mathf.Clamp(v, lo, hi);
        static string Of(string[] all, string s) => all.Contains(s) ? s : "";
        sec = In(sec, 0.2f, 20, 2); rounds = Math.Clamp(rounds, 1, 20); effect ??= "";
        foreach (var s in steps)
        {
            s.at = In(s.at, 0, sec, 0); foreach (var d in DIALS) d.Set(s, d.Get(s)); s.eye = Of(EYES, s.eye); s.mouth = Of(MOUTHS, s.mouth); s.mark = Of(MARKS, s.mark);
            foreach (var g in new[] { s.L ??= new(), s.R ??= new() }) { g.x = In(g.x, -700, 700, 0); g.y = In(g.y, -500, 500, 236); g.turn = In(g.turn, -7, 7, 0); g.size = In(g.size, 0.4f, 4, 1); if (!HANDS.Contains(g.kind) || g.kind == "") g.kind = "fist"; }
        }
        steps = steps.OrderBy(s => s.at).ToList();
        return true;
    }
}

public static class Moves
{
    public static readonly List<OwnMove> All = new();
    public static OwnMove Find(string name, bool emotion) => All.Find(m => m.name == name && m.emotion == emotion);
    public static IEnumerable<string> Names(bool emotion) => All.Where(m => m.emotion == emotion).Select(m => m.name);

    // Small letters, numbers and spaces: the timeline has to be able to say it.
    public static string Tidy(string s) => string.Join(" ", new string((s ?? "").ToLowerInvariant().Select(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' ? c : ' ').ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    public static bool Free(string name) => name != "" && name.Length <= 24 && name != "look" && !name.All(c => char.IsDigit(c) || c == ' ') && !All.Any(m => m.name == name) && !Blocky.POSES.Any(p => p.name == name) && !Character.MOODS.ContainsKey(name);
    public static string Next(string name, string folder = null) // a file that could not be read keeps its name too, or it would be replaced
    {
        bool Ok(string n) => Free(n) && (folder == null || !File.Exists(File_(folder, n)));
        if (Ok(name)) return name; for (int i = 2; ; i++) if (Ok($"{name} {i}")) return $"{name} {i}";
    }

    public static string File_(string folder, string name) => Path.Combine(folder, name + ".json");
    public static void Save(string folder, OwnMove m) { Directory.CreateDirectory(folder); string to = File_(folder, m.name), temp = to + ".new"; File.WriteAllText(temp, JsonUtility.ToJson(m, true)); if (File.Exists(to)) File.Replace(temp, to, null); else File.Move(temp, to); } // whole or not at all
    public static OwnMove Read(string name, string json) { try { var m = JsonUtility.FromJson<OwnMove>(json); if (m == null || !m.Clean()) return null; m.name = name; return m; } catch (ArgumentException) { return null; } }

    public static List<string> Load(string folder) // the names of files that could not be used
    {
        All.Clear(); var bad = new List<string>(); if (!Directory.Exists(folder)) return bad;
        foreach (var f in Directory.GetFiles(folder, "*.json").OrderBy(f => f))
        {
            string name = Path.GetFileNameWithoutExtension(f); OwnMove m = null;
            try { if (name == Tidy(name) && Free(name)) m = Read(name, File.ReadAllText(f)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            if (m != null) All.Add(m); else bad.Add(name);
        }
        return bad;
    }

    // "joy 1.8" -> joy, 1.8. A name that ends in a number is still a name.
    public static (string name, double? power) Split(string what, Func<string, bool> known)
    {
        int cut = what.LastIndexOf(' ');
        return !known(what) && cut > 0 && double.TryParse(what.Substring(cut + 1), System.Globalization.NumberStyles.AllowDecimalPoint, System.Globalization.CultureInfo.InvariantCulture, out var k) && known(what.Substring(0, cut)) ? (what.Substring(0, cut), Clamp(k, 0, 3)) : (what, null);
    }
}

public partial class Blocky
{
    // ---------- own poses, and how strong a pose is ----------
    public Posture Posing; // the Pose tab holds him like this
    public Posture Pulled; // you drag him with the mouse; added on top of everything
    public double Power = 1; // of his emotion, 0..3
    double power = 1; // of the pose
    public double PlaceX, Lift, Near = 1; // where he is: units to the side, units up, times closer
    public double Fit => 1 / (1 + 0.57 * Math.Max(0, headZ - 1)); // a big head needs space above
    double spin, stretch = 1, headZ = 1, eyeZ = 1, markZ = 1, moodAge; string moodWas;

    public static Pose Find(string name) => Moves.Find(name, false) is { } own ? OfMove(own) : Array.Find(POSES, p => p.name == name).pose;
    static Pose OfMove(OwnMove m) => new() { sec = m.Lasts, fx = m.effect == "" ? new string[0] : new[] { m.effect }, At = t => OfPosture(m.At(t)) };
    static Arm OfGrip(Grip g) => g.on ? new Arm { x = g.x, y = g.y, angle = g.turn, kind = g.kind, front = g.front, flip = g.turned ? -1 : 1, size = g.size } : null;
    static Pose OfPosture(Posture p) => new()
    {
        x = p.x, lift = p.lift, near = p.near, lean = p.lean, bow = p.bow, spin = p.spin, stretch = p.stretch, shake = p.shake, yaw = p.yaw, pitch = p.pitch, roll = p.roll, head = p.head,
        smile = p.smile, open = p.open, brow = p.brow, cock = p.cock, gx = p.gx, gy = p.gy, eyes = p.eyes, blush = p.blush, pale = p.pale,
        eye = p.eye == "" ? null : p.eye, mouth = p.mouth == "" ? null : p.mouth, mark = p.mark == "" ? null : p.mark, L = OfGrip(p.L), R = OfGrip(p.R),
    };

    // A ready pose or emotion as the start of your own: how he stands, not how he moves.
    public static Posture ToPosture(string name, bool emotion)
    {
        if (Moves.Find(name, emotion) is { } own) return own.steps[0].Copy();
        var p = emotion ? MOODS[name] : Array.Find(POSES, x => x.name == name).pose; var (l, r) = p.Hands != null ? p.Hands(p.sec * 0.6) : (p.L, p.R);
        static Grip G(Arm a, int d) => a == null ? new() { x = d * 118, y = 236 } : new() { on = true, x = (float)a.x, y = (float)a.y, turn = (float)a.angle, kind = OwnMove.HANDS.Contains(a.kind) ? a.kind : "fist", front = a.front, turned = a.flip < 0, size = (float)a.size };
        return new Posture
        {
            lean = (float)p.lean, bow = (float)p.bow, shake = (float)p.shake, yaw = (float)p.yaw, pitch = (float)p.pitch, roll = (float)p.roll, near = 1 + (float)(p.zoom - 1) * 0.6f,
            smile = (float)p.smile, open = (float)p.open, brow = (float)p.brow, cock = (float)p.cock, gx = (float)p.gx, gy = (float)p.gy, blush = (float)p.blush, pale = (float)p.pale,
            eye = p.eye ?? "", mouth = p.mouth ?? "", mark = p.mark ?? "", L = G(l, -1), R = G(r, 1),
        };
    }

    // The same pose, more or less of it. Above 1 his eyes and head grow too, like in a cartoon.
    static Pose Strong(Pose p, double k)
    {
        if (p == NONE || Math.Abs(k - 1) < 1e-3) return p;
        double more = Math.Max(0, k - 1); double Z(double v) => Math.Max(0.3, 1 + (v - 1) * k);
        double Of(double v, double from) => from + (v - from) * k; // more: farther from the shoulder; less: closer to where it hangs
        Arm H(Arm a, int d) => a == null ? null : new Arm { x = Of(a.x, d * (k > 1 ? 78 : 118)), y = Of(a.y, k > 1 ? 146 : 236), angle = a.angle, kind = a.kind, front = a.front, flip = a.flip, size = a.size * (1 + more * 0.2) };
        return new Pose
        {
            yaw = Clamp(p.yaw * k, -1.2, 1.2), pitch = Clamp(p.pitch * k, -1, 1), roll = Clamp(p.roll * k, -1.6, 1.6), smile = Clamp(p.smile * k, -2, 2), brow = Clamp(p.brow * k, -2, 2), cock = Clamp(p.cock * k, -2, 3), gx = p.gx * k, gy = p.gy * k,
            lean = Clamp(p.lean * k, -3, 3), hop = p.hop * k, shake = p.shake * k, open = Math.Min(2, p.open * k), blush = p.blush * k, pale = p.pale * k, bow = Math.Min(2, p.bow * k), x = p.x * k, lift = p.lift * k, spin = p.spin * k,
            near = Z(p.near), stretch = Z(p.stretch), head = Math.Min(2.5, Z(p.head) + more * 0.1), eyes = Z(p.eyes) + more * 0.25, zoom = 1 + (p.zoom - 1) * k, sec = p.sec, fx = p.fx,
            eye = k < 0.3 ? null : p.eye, mouth = k < 0.3 ? null : p.mouth, mark = k < 0.5 ? null : p.mark, Hands = p.Hands, L = p.Hands != null ? p.L : H(p.L, -1), R = p.Hands != null ? p.R : H(p.R, 1), // a jutsu needs its hands where they are
            Move = p.Move == null ? null : q => { var m = p.Move(q); return (m.lx * k, m.ly * k, m.la * k, m.rx * k, m.ry * k, m.ra * k, m.roll * k, m.lean * k, m.hop * k); },
        };
    }

    // ---------- where things are, for the mouse ----------
    static V Turned(V p, double a) { double c = Math.Cos(a), s = Math.Sin(a), y = p.y - 68; return (p.x * c - y * s, p.x * s + y * c + 68); }
    public V Placed(V p) => Turned((p.x / Math.Sqrt(stretch), 372 + (p.y - 372) * stretch), spin); // his own units -> units of the picture round him
    public V Unplaced(V p) { p = Turned(p, -spin); return (p.x * Math.Sqrt(stretch), 372 + (p.y - 372) / stretch); }
    public (string part, V at)[] Handles
    {
        get
        {
            double c = Math.Cos(roll), s = Math.Sin(roll); V neck = (lean * 46 * 0.95, NECK + bow * 74); V Head(double y) => (neck.x - (y - NECK) * s * headZ, neck.y + (y - NECK) * c * headZ);
            return new[] { ("tilt", Head(-190)), ("head", Head(90)), ("chest", (V)(lean * 30, 160)), ("body", (V)(0, 290)), ("left hand", (V)(left.x + lean * 30, left.y)), ("right hand", (V)(right.x + lean * 30, right.y)) };
        }
    }
    public Grip Hand(int d) { var h = d < 0 ? left : right; return new() { on = true, x = (float)h.x, y = (float)h.y, turn = (float)h.a, size = (float)h.size, kind = OwnMove.HANDS.Contains(h.kind) ? h.kind : "fist", front = true, turned = h.flip < 0 }; } // as it is now
}
