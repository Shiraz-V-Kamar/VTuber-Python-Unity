// What is written on the chalkboard, the blueprint and the notebook page. Everything there can be changed: type, drag it in the picture, wheel for the size.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[Serializable]
public class Note // one line of writing or one little drawing
{
    public string text = "", pic = ""; // pic: a name from Boards.PICS or one of your own drawings; then there is no text
    public float x, y, tx, ty, size, tall; // x, y: wide video, tx, ty: tall video, tx below 0 = not there. Text: its left upper corner, drawings: the middle. tall: size in a tall video
    public bool color, right; // color: the second color of the board; right: x is where the text ends
    public Note() { }
    public Note(string text, float x, float y, float tx, float ty, float size, float tall = 0) { this.text = text; (this.x, this.y, this.tx, this.ty, this.size) = (x, y, tx, ty, size); this.tall = tall > 0 ? tall : size; }
    public Vector2 At(bool up) => up ? new Vector2(tx, ty) : new Vector2(x, y);
    public void Move(bool up, float dx, float dy) { if (up) { tx = Mathf.Clamp(tx + dx, right ? 120 : 20, 1040); ty = Mathf.Clamp(ty + dy, 0, 1900); } else { x = Mathf.Clamp(x + dx, right ? 120 : 20, 1880); y = Mathf.Clamp(y + dy, 0, 1060); } }
    public float Size(bool up) => up ? tall : size;
    public void Resize(bool up, float to) { to = Mathf.Clamp(to, 12, 700); if (up) tall = to; else size = to; }
}
[Serializable]
public class Board { public string look; public List<Note> notes = new(); }

public static class Boards
{
    // look, letters, normal color, second color
    public static readonly (string look, string font, Color ink, Color second)[] ALL = { ("chalk", "Segoe Print", new(0.88f, 0.92f, 0.88f), new(1, 0.83f, 0.45f)), ("blueprint", "Consolas", new(0.92f, 0.96f, 1), new(1, 0.6f, 0.64f)), ("doodle", "Segoe Print", new(0.106f, 0.173f, 0.47f), new(0.886f, 0.188f, 0.29f)) };
    public static bool Has(string look) => ALL.Any(a => a.look == look);

    // Lines as "x,y x,y / x,y ...", 100 = its size. A * makes a line the second color.
    public static readonly (string name, string lines)[] PICS =
    {
        ("cat", "-100,10 -105,-100 -45,-62 45,-62 105,-100 100,10 100,5 97,24 87,42 71,58 50,70 26,77 0,80 -26,77 -50,70 -71,58 -87,42 -97,24 -100,5 / -32,-2 -32,1 -33,3 -35,5 -37,7 -39,8 -42,8 -45,8 -47,7 -49,5 -51,3 -52,1 -52,-2 -52,-5 -51,-7 -49,-9 -47,-11 -45,-12 -42,-12 -39,-12 -37,-11 -35,-9 -33,-7 -32,-5 -32,-2 / 52,-2 52,1 51,3 49,5 47,7 45,8 42,8 39,8 37,7 35,5 33,3 32,1 32,-2 32,-5 33,-7 35,-9 37,-11 39,-12 42,-12 45,-12 47,-11 49,-9 51,-7 52,-5 52,-2 / -16,30 0,42 16,30 / * -10,20 10,20 0,30 -10,20 / -60,20 -140,12 / -60,36 -140,34 / 60,20 140,12 / 60,36 140,34"),
        ("bulb", "-57,82 -77,64 -91,42 -98,17 -100,-9 -94,-34 -82,-57 -64,-77 -42,-91 -17,-98 9,-100 34,-94 57,-82 77,-64 91,-42 98,-17 100,9 94,34 82,57 64,77 / -42,95 -40,140 40,140 42,95 / -40,118 40,118 / * -25,20 -10,-20 10,20 25,-20 / -135,0 -175,0 / -109,-79 -142,-103 / -42,-128 -54,-166 / 42,-128 54,-166 / 109,-79 142,-103 / 135,0 175,0"),
        ("coffee", "-100,-70 -80,90 80,90 100,-70 -100,-70 / 119,-39 131,-36 142,-29 151,-21 157,-10 160,1 159,13 155,24 148,34 139,42 127,47 114,50 / -40,-100 -22,-130 -50,-160 -30,-195 / 10,-100 28,-130 0,-160 20,-195 / 55,-100 73,-130 45,-160 65,-195 / * -80,50 -55,-20 / * -50,50 -25,-20 / * -20,50 5,-20 / * 10,50 35,-20 / * 40,50 65,-20"),
        ("spiral", "4,5 3,8 1,10 -1,12 -4,13 -8,13 -12,11 -16,9 -19,6 -22,1 -23,-4 -23,-10 -21,-17 -17,-22 -12,-27 -6,-31 2,-33 10,-34 18,-32 27,-28 34,-22 39,-14 43,-4 45,7 43,17 39,28 33,38 24,46 12,52 0,55 -14,55 -27,52 -39,45 -50,36 -59,23 -64,9 -66,-7 -64,-23 -59,-38 -49,-52 -36,-64 -21,-72 -3,-77 15,-77 34,-73 51,-64 66,-51 77,-35 85,-16 88,5 86,26 79,46 67,65 51,80 31,92 9,98 -15,99"),
        ("star", "0,-100 25,-34 95,-31 40,13 59,81 0,42 -59,81 -40,13 -95,-31 -25,-34 0,-100"),
        ("heart", "0,90 -70,25 -100,-25 -85,-70 -45,-80 -12,-60 0,-35 12,-60 45,-80 85,-70 100,-25 70,25 0,90"),
        ("lightning", "25,-100 -55,15 -5,15 -30,100 60,-25 8,-25 25,-100"),
        ("arrow", "100,3 50,20 -10,22 -60,2 -100,-23 / -62,-30 -100,-23 -82,12"),
        ("underline", "-100,3 -30,-3 40,1 100,-3"),
        ("circle", "-18,-61 9,-62 35,-58 59,-51 78,-40 92,-26 100,-11 102,5 96,21 84,36 66,47 43,56 18,61 -9,62 -35,58 -59,51 -78,40 -92,26 -100,11 -102,-5 -96,-21 -84,-36 -66,-47 -43,-56 -18,-61"),
        ("pointer", "-100,0 88,0 / 100,0 100,2 99,3 98,4 97,5 96,6 94,6 92,6 91,5 90,4 89,3 88,2 88,0 88,-2 89,-3 90,-4 91,-5 92,-6 94,-6 96,-6 97,-5 98,-4 99,-3 100,-2 100,0"),
        ("ruler", "0,-100 0,100 / -4,-100 4,-100 / -4,100 4,100"),
        ("box", "-100,-31 100,-31 100,31 -100,31 -100,-31 / -100,0 100,0"),
    };
    static readonly Dictionary<string, (V[] line, bool second)[]> drawn = PICS.ToDictionary(p => p.name, p => p.lines.Split('/').Select(l => (l.Replace("*", "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(w => { var n = w.Split(','); return new V(int.Parse(n[0]) / 100.0, int.Parse(n[1]) / 100.0); }).ToArray(), l.Contains("*"))).ToArray());

    public static List<Note> Original(string look)
    {
        static Note N(string t, float x, float y, float tx, float ty, float s, bool color = false, bool right = false) => new(t, x, y, tx, ty, s) { color = color, right = right };
        static Note P(string p, float x, float y, float tx, float ty, float s, float tall = 0, bool color = false) => new("", x, y, tx, ty, s, tall) { pic = p, color = color };
        const float NO = -1;
        return look switch
        {
            "chalk" => new() { N("E = mc²", 90, 90, 70, 90, 64), N("brain = ∞ tabs", 100, 200, 70, 190, 46), N("∫ thinking dt", 1490, 110, 650, 100, 48), N("= overthinking", 1490, 200, 650, 180, 46), N("TODO:", 90, 800, 70, 1640, 50, true), N("- sleep", 90, 872, 70, 1712, 44), N("- (later)", 90, 936, 70, 1776, 44), N("people > 2 ?", 1530, 838, 690, 1700, 46), N("→ go home", 1530, 908, 690, 1770, 46) },
            "blueprint" => new() { N("HAIR: unruly", 450, 122, 400, 70, 32, false, true), P("pointer", 511, 140, 461, 88, 49), N("BEARD: 100%", 450, 422, 400, 122, 32, false, true), P("pointer", 511, 440, 461, 140, 49), N("SOCIAL BATTERY: 12%", 450, 702, 400, 174, 32, false, true), P("pointer", 511, 720, 461, 192, 49), P("ruler", 1440, 522, 1030, 952, 477, 652), N("2 heads", 1462, 500, 890, 1630, 34), P("box", 1695, 990, 865, 1830, 195), N("INTROVERT v2.0", 1515, 942, 685, 1782, 32), N("scale 1:1  rev. 7", 1515, 1004, 685, 1844, 28) },
            "doodle" => new() { N("Lecture 7", 110, 60, 80, 60, 46), P("underline", 220, 134, 190, 134, 112, 0, true), N("(i stopped listening)", 112, 150, 82, 150, 26), P("bulb", 190, 330, 900, 150, 52), P("cat", 230, 620, 170, 1730, 78), N("he gets me", 140, 712, 90, 1800, 28), P("spiral", 420, 880, NO, 0, 66), N("my thoughts at 3 am", 110, 950, NO, 0, 28), N("if (awake)", 1480, 70, NO, 0, 36), N("think();", 1520, 122, NO, 0, 36), P("star", 1800, 280, 120, 330, 46, 40, true), P("star", 1710, 350, 980, 420, 28), P("coffee", 1620, 540, 920, 1760, 58), N("fuel", 1500, 620, NO, 0, 30), N("me, thinking", 1500, 790, 500, 1690, 38, true), P("arrow", 1410, 850, 415, 1700, 80, 60, true), N("people: 1", 1540, 900, NO, 0, 28), N("(too many)", 1540, 944, NO, 0, 28) },
            _ => new(),
        };
    }

    // Draws all notes and gives back where they are.
    public static List<(int note, Rect at)> Draw(Pen pen, string look, List<Note> notes, bool up, Func<string, Drawing> own)
    {
        var (_, font, ink, second) = Array.Find(ALL, a => a.look == look); var spots = new List<(int, Rect)>(); pen.Face = font; pen.Ready(string.Concat(notes.Select(n => n.text)));
        double line = look == "blueprint" ? 3 : look == "chalk" ? 5 : 4.5;
        for (int i = 0; i < notes.Count; i++)
        {
            var n = notes[i]; var at = n.At(up); if (at.x < 0) continue; double s = n.Size(up); Color c = n.color ? second : ink;
            if (n.pic == "") { double w = pen.Wide(n.text, s), x = n.right ? at.x - w : at.x; pen.Text(n.text, x, at.y + s, s, c); spots.Add((i, new Rect((float)x, at.y + (float)s * 0.1f, Mathf.Max(30, (float)w), (float)s * 1.2f))); continue; }
            double l = at.x, r = at.x, t = at.y, b = at.y;
            void Stroke(IEnumerable<V> pts, Color k, double wide)
            {
                bool first = true; pen.New(); foreach (var p in pts) { V q = (at.x + p.x * s, at.y + p.y * s); if (first) pen.Move(q); else pen.L(q); first = false; l = Math.Min(l, q.x); r = Math.Max(r, q.x); t = Math.Min(t, q.y); b = Math.Max(b, q.y); }
                pen.Stroke(k, wide);
            }
            if (drawn.TryGetValue(n.pic, out var lines))
                foreach (var (pts, other) in lines) { Stroke(pts, other ? second : c, line); if (look == "doodle") Stroke(pts.Select((p, j) => new V(p.x + 0.02 * Math.Sin(j * 2.1 + i), p.y + 0.025 * Math.Cos(j * 1.7 + i))), other ? second : c, line * 0.5); } // the pen goes over it twice
            else if (own(n.pic) is { } d)
                for (int j = 0; j < d.lines.Length; j++) { var pts = d.lines[j].Select(p => new V(p.x / 78, p.y / 78)); Stroke(pts, c, line); if (d.fills?[j] is { } f) { pen.Fill(new Color(f.r, f.g, f.b, 0.75f)); Stroke(pts, c, line); } }
            else continue; // a drawing that is gone
            spots.Add((i, Rect.MinMaxRect((float)l - 8, (float)t - 8, (float)r + 8, (float)b + 8)));
        }
        return spots;
    }
}

public partial class Studio
{
    RenderTexture written; List<(int note, Rect at)> spots = new(); // where the notes are, in the picture
    int noteNow = -1; bool noteHeld, morePics; Vector2 noteAt; string noteLook;
    bool OnBoard => OwnPlace && Boards.Has(Look);
    List<Note> Notes(string look) { var b = set.boards.Find(x => x.look == look); if (b == null) set.boards.Add(b = new Board { look = look, notes = Boards.Original(look) }); return b.notes; }

    void DrawBoard()
    {
        if (noteLook != Look) { noteLook = Look; noteNow = -1; }
        bool shares = !Whole; pen.Begin(shares ? 1920 : W, shares ? 1920 * H / W : H); if (boxed > 0) { pen.End(written, Color.clear); return; } // beside a video: smaller, so that all of it fits. In a box: no room for writing
        spots = Boards.Draw(pen, Look, Notes(Look), !shares && High, name => drawings.Get(name) ?? Array.Find(Blocky.IDEAS, i => i.name == name).it); pen.End(written, Color.clear);
    }

    void GrabNote(Rect view)
    {
        if (!OnBoard || Shaping || !Whole) { noteHeld = false; return; }
        var e = Event.current; int id = GUIUtility.GetControlID("note".GetHashCode(), FocusType.Passive); float px = view.width / W; var type = e.GetTypeForControl(id); var notes = Notes(Look);
        Vector2 at = (e.mousePosition - view.position) / px; bool his = Vector2.Distance(at, new Vector2((float)him.x, (float)him.y)) < 130 * him.scale;
        int over = view.Contains(e.mousePosition) && !his && held == null ? spots.Where(s => s.at.Contains(at)).OrderBy(s => s.at.width * s.at.height).Select(s => s.note).DefaultIfEmpty(-1).First() : -1; // the smallest one: letters inside a box
        if (type == EventType.Repaint)
        {
            foreach (var (n, r) in spots)
            {
                if (n != (noteHeld ? noteNow : over) && !(n == noteNow && set.tab == 3)) continue;
                var b = new Rect(view.x + r.x * px - 3, view.y + r.y * px - 3, r.width * px + 6, r.height * px + 6); var c = new Color(1, 0.75f, 0.25f, 0.9f);
                Block(new Rect(b.x, b.y, b.width, 1), c); Block(new Rect(b.x, b.yMax, b.width, 1), c); Block(new Rect(b.x, b.y, 1, b.height), c); Block(new Rect(b.xMax, b.y, 1, b.height), c);
            }
        }
        else if (type == EventType.MouseDown && e.button == 0 && over >= 0) { GUIUtility.hotControl = id; noteNow = over; noteHeld = true; noteAt = e.mousePosition; e.Use(); }
        else if (GUIUtility.hotControl == id && type == EventType.MouseDrag) { var d = (e.mousePosition - noteAt) / px; noteAt = e.mousePosition; if (noteNow >= 0 && noteNow < notes.Count) notes[noteNow].Move(High, d.x, d.y); e.Use(); }
        else if (GUIUtility.hotControl == id && type == EventType.MouseUp) { GUIUtility.hotControl = 0; noteHeld = false; Keep(); e.Use(); }
        else if (type == EventType.ScrollWheel && over >= 0) { notes[over].Resize(High, notes[over].Size(High) * (e.delta.y > 0 ? 0.92f : 1.08f)); Keep(); e.Use(); }
        if (noteHeld && GUIUtility.hotControl != id && type == EventType.Repaint) noteHeld = false;
    }

    (string look, Note note) lost; double wipeAt = -1e9; // the last one you removed; asked once whether all of it may go
    void NotePanel()
    {
        var notes = Notes(Look); int gone = -1;
        Skin.Title("Written here. Drag it in the picture, wheel = size");
        for (int i = 0; i < notes.Count; i++)
        {
            var n = notes[i]; if (n.At(High).x < 0) continue;
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(noteNow == i, "", GUILayout.Width(16)) != (noteNow == i)) noteNow = noteNow == i ? -1 : i;
            if (n.pic == "") n.text = GUILayout.TextField(n.text, 60, GUILayout.Width(172)); else GUILayout.Label("Drawing: " + Cap(n.pic), GUILayout.Width(172));
            n.color = GUILayout.Toggle(n.color, "Color", "Button", GUILayout.Width(46)); if (GUILayout.Button("X", GUILayout.Width(24))) gone = i;
            GUILayout.EndHorizontal();
            if (noteNow == i) n.Resize(High, Slide("Size", n.Size(High), 12, n.pic == "" ? 160 : 700));
        }
        if (gone >= 0) { lost = (Look, notes[gone]); notes.RemoveAt(gone); noteNow = -1; }
        if (lost.look == Look && GUILayout.Button("Bring back: " + (lost.note.pic == "" ? lost.note.text : Cap(lost.note.pic)))) { notes.Add(lost.note); lost = default; }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("+ Text")) AddNote("");
        if (GUILayout.Toggle(morePics, "+ Drawing", "Button") != morePics) morePics = !morePics;
        if (GUILayout.Button(Now - wipeAt < 4000 ? "Really? Yours goes" : "Put the original back")) { if (Now - wipeAt >= 4000) wipeAt = Now; else { wipeAt = -1e9; lost = default; set.boards.RemoveAll(b => b.look == Look); noteNow = -1; } }
        GUILayout.EndHorizontal();
        if (morePics && Keys(Boards.PICS.Select(p => ('\0', p.name)).Concat(Sheets.Where(n => !Boards.PICS.Any(p => p.name == n)).Select(n => ('\0', n))), 3) is { } pic) { AddNote(pic); morePics = false; }
    }
    void AddNote(string pic)
    {
        float size = pic == "" ? 44 : pic is "box" or "ruler" or "underline" ? 150 : 60, up = pic == "" ? 0 : size; Vector2 at = new(90, 300); var room = new Vector2(pic == "" ? 260 : size * 2, pic == "" ? 60 : size * 2);
        foreach (var x in new[] { 90f, W - 90 - room.x }) for (float y = 60; y < H - 60 - room.y; y += 40) if (!spots.Any(s => s.at.Overlaps(new Rect(x, y, room.x, room.y)))) { at = new(x, y); goto free; } // the first empty place at a side
        free:
        var notes = Notes(Look); notes.Add(new Note(pic == "" ? "Your words" : "", at.x + up, at.y + up, Mathf.Min(at.x + up, 900), at.y + up, size) { pic = pic }); noteNow = notes.Count - 1;
    }
}
