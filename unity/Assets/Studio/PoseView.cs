// Moving him with the mouse, and the Pose tab: make your own poses, animations and emotions. The moves themselves are in Moves.cs.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static Mapping;

public partial class Studio
{
    const int POSE = 2; // the tab
    const float BAR = 104; // height of the animation bar
    string MoveFolder => Path.Combine(outFolder ?? Folder, "Moves");
    OwnMove shaping; // the one you are changing
    bool Shaping => shaping != null && recorder == null && set.tab == POSE && !Talking && !saying && set.small;
    double poseAt, poseSince; bool poseRuns;
    string limb = "body", poseGroup = "Body", newName = "", kept; bool sure;
    readonly Stack<string> poseUndo = new();
    Action later; // done before the next layout: a panel may not change halfway

    void LoadMoves() { var bad = Moves.Load(MoveFolder); if (bad.Count > 0) Note($"Not used in the Moves folder: {string.Join(", ", bad.Take(3))}. A name needs small letters, a file must be whole."); Say("own moves " + string.Join(", ", Moves.All.Select(m => m.name))); }

    // ---------- strength ----------
    float PowerOf(string mood) { int i = set.feels.IndexOf(mood); return i >= 0 && i < set.powers.Count ? set.powers[i] : 1; }
    void SetPower(string mood, float v) { while (set.powers.Count < set.feels.Count) set.powers.Add(1); int i = set.feels.IndexOf(mood); if (i < 0) { set.feels.Add(mood); set.powers.Add(v); } else set.powers[i] = v; Keep(); }
    static bool IsMood(string n) => Character.MOODS.ContainsKey(n) || Moves.Find(n, true) != null;
    static bool IsPose(string n) => n == "look" || Blocky.Find(n) != null;

    // ---------- changing one ----------
    void Shape(OwnMove m) { if (m != null && recorder != null) { Note("Stop the recording first."); return; } shaping = m; listed = null; poseAt = 0; poseRuns = sure = false; poseUndo.Clear(); if (m == null) return; newName = m.name; kept = JsonUtility.ToJson(m); limb = "body"; poseGroup = "Body"; Hush(); Curtain(); blocky.Still(); if (blocky.Place != Blocky.Spot.Stage) blocky.Place = Blocky.Spot.Stage; Say("shape " + m.name); }
    void NewMove(bool emotion, string from = null, bool fromEmotion = false)
    {
        if (recorder != null) { Note("Stop the recording first."); return; }
        var first = from == null ? new Posture { L = new() { x = -118, y = 236 }, R = new() { x = 118, y = 236 } } : Blocky.ToPosture(from, fromEmotion);
        var m = new OwnMove { name = Moves.Next(from != null ? Short("my " + from) : emotion ? "my emotion" : "my pose", MoveFolder), emotion = emotion, steps = new() { first } };
        if (!Store(m)) return; Moves.All.Add(m); Shape(m);
    }
    static string Short(string s) => s.Length > 20 ? s.Substring(0, 20).Trim() : s; // room for a number
    bool Store(OwnMove m) { try { Moves.Save(MoveFolder, m); return true; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note("The pose could not be saved: " + e.Message); return false; } }
    void KeepShape() // after every change, when the mouse button is up
    {
        string now = JsonUtility.ToJson(shaping); if (now == kept) return;
        poseUndo.Push(kept); kept = now; Store(shaping);
    }
    void UndoShape() { if (poseUndo.Count == 0) return; kept = poseUndo.Pop(); JsonUtility.FromJsonOverwrite(kept, shaping); poseAt = Math.Min(poseAt, shaping.sec); poseRuns = false; Store(shaping); }
    void Rename(string to)
    {
        try { File.Move(Moves.File_(MoveFolder, shaping.name), Moves.File_(MoveFolder, to)); Say($"renamed {shaping.name} to {to}"); if (mood == shaping.name) mood = to; shaping.name = newName = to; Note("Renamed. Timelines that used the old name need the new one."); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note("Could not rename it: " + e.Message); }
    }
    void Remove()
    {
        try { File.Delete(Moves.File_(MoveFolder, shaping.name)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note("Could not delete it: " + e.Message); return; }
        if (mood == shaping.name) mood = "calm"; Moves.All.Remove(shaping); Shape(null);
    }

    Posture Here => shaping.steps.Find(s => Math.Abs(s.at - poseAt) < 0.03);
    Posture Touch() // the posture at the white line; made there if there is none
    {
        if (poseRuns) { poseAt = PoseClock; poseRuns = false; }
        if (Here is { } p) return p;
        p = shaping.At(poseAt).Copy(); p.at = (float)poseAt; shaping.steps.Add(p); Order(); return p;
    }
    void Order() => shaping.steps.Sort((a, b) => a.at.CompareTo(b.at));
    Posture Shown => poseRuns ? shaping.At(PoseClock) : Here ?? shaping.At(poseAt); // the last one of a round counts as itself, not as the first
    void NextPosture() // a copy a bit later, to change into the next one
    {
        var p = Touch(); var after = shaping.steps.Find(s => s.at > p.at + 0.03); float at = after != null ? (p.at + after.at) / 2 : p.at + 0.4f;
        if (after != null && after.at - p.at < 0.12f) { Note("No room here. Make it longer first."); return; }
        if (at > 20) { Note("20 seconds is the most."); return; }
        if (shaping.steps.Count == 1) shaping.sec = shaping.emotion || shaping.rounds > 1 ? at + 0.4f : Math.Max(shaping.sec, at + 0.4f);
        shaping.sec = Math.Min(20, Math.Max(shaping.sec, shaping.emotion || shaping.rounds > 1 ? at + 0.4f : at)); var q = p.Copy(); q.at = at; shaping.steps.Add(q); Order(); poseAt = at;
    }
    void DropPosture() { if (Here is not { } p) return; if (shaping.steps.Count == 1) { Note("One posture has to stay."); return; } shaping.steps.Remove(p); poseAt = shaping.steps.OrderBy(s => Math.Abs(s.at - p.at)).First().at; }
    void SetLength(float sec) { float k = sec / shaping.sec; if (shaping.steps.Count > 1) foreach (var s in shaping.steps) s.at *= k; else shaping.steps[0].at = Math.Min(shaping.steps[0].at, sec); poseAt *= k; shaping.sec = sec; }
    double PoseClock => shaping.emotion || shaping.rounds > 1 ? (Now - poseSince) / 1000 % shaping.sec : Math.Min(shaping.sec, (Now - poseSince) / 1000 % (shaping.sec + 0.5)); // a short rest before it starts again
    void PoseRun() { poseRuns = !poseRuns; if (poseRuns) { poseSince = Now; if (shaping.effect != "") particles.Fire(shaping.effect); } else poseAt = 0; }

    // ---------- the mouse on the picture ----------
    string held; Vector2 mouseAt; Posture pull = new(); (double x, double y, double scale) him; Texture2D dot;
    static readonly Dictionary<string, (Color color, string says)> GRIPS = new()
    {
        ["tilt"] = (new(1, 0.75f, 0.25f), "Tilt"), ["head"] = (new(0.3f, 0.75f, 1), "Head"), ["chest"] = (new(0.7f, 0.5f, 1), "Lean and bow"), ["body"] = (new(1, 1, 1), "Move him"),
        ["left hand"] = (new(0.35f, 0.9f, 0.5f), "Hand"), ["right hand"] = (new(0.35f, 0.9f, 0.5f), "Hand"),
    };

    void Grab(Rect view)
    {
        if (!set.small || !blocky.OnStage || !blocky.Seen) { LetGo(); return; }
        bool shape = Shaping, mirrored = set.mirror && !Facing; var e = Event.current; int id = GUIUtility.GetControlID("him".GetHashCode(), FocusType.Passive); float px = view.width / W; if (FilmChosen) { LetGo(); return; }
        Vector2 OnScreen(V p) { p = blocky.Placed(p); double x = him.x + p.x * him.scale; return new Vector2(view.x + (float)(mirrored ? W - x : x) * px, view.y + (float)(him.y + p.y * him.scale) * px); }
        Vector2 Inside(Vector2 p) => new(Mathf.Clamp(p.x, view.x + 12, view.xMax - 12), Mathf.Clamp(p.y, view.y + 12, view.yMax - 12)); // always within reach
        bool over = view.Contains(e.mousePosition); if (!over && held == null && !shape) return;
        var spots = blocky.Handles.Select(h => (h.part, at: Inside(OnScreen(h.at)))).ToArray();
        string near = null; float best = 26; foreach (var s in spots) { float far = Vector2.Distance(s.at, e.mousePosition); if (far < best) { best = far; near = s.part; } }
        if (near == null && over && Vector2.Distance(OnScreen((0, 120)), e.mousePosition) < 200 * him.scale * px) near = "body"; // anywhere on him
        if (!over && held == null) near = null;

        var type = e.GetTypeForControl(id);
        if (type == EventType.Repaint)
        {
            if (dot == null) { dot = new Texture2D(32, 32, TextureFormat.RGBA32, false); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float r = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)); dot.SetPixel(x, y, r > 12.5f ? new Color(0, 0, 0, Mathf.Clamp01(16 - r) * 0.7f) : Color.white); } dot.Apply(); }
            foreach (var (name, at) in spots)
            {
                bool lit = name == (held ?? near); float r = lit ? 9 : shape && name == limb ? 8 : 6; var was = GUI.color; GUI.color = GRIPS[name].color; GUI.DrawTexture(new Rect(at.x - r, at.y - r, r * 2, r * 2), dot); GUI.color = was;
                if (lit) { var words = new GUIContent(GRIPS[name].says); var size = GUI.skin.label.CalcSize(words); var box = new Rect(at.x + 14, at.y - size.y / 2, size.x + 6, size.y); Block(box, new Color(0, 0, 0, 0.65f)); GUI.Label(new Rect(box.x + 3, box.y, size.x + 4, size.y), words); }
            }
        }
        else if (type == EventType.MouseDown && e.button == 0 && near != null)
        {
            if (e.clickCount == 2 && near == "body" && !shape) { PutBack(); e.Use(); return; }
            if (mirrored && near.EndsWith("hand")) near = near == "left hand" ? "right hand" : "left hand"; // the picture turns round now: keep the one under the mouse
            if (near.EndsWith("hand") && Talking && !acting && recorder == null && !saying) PlayPause(); // stop here, to keep it here
            GUIUtility.hotControl = id; held = near; mouseAt = e.mousePosition; if (shape) Part(near); e.Use();
        }
        else if (GUIUtility.hotControl == id && type == EventType.MouseDrag)
        {
            var d = (e.mousePosition - mouseAt) / px / (float)him.scale; mouseAt = e.mousePosition; Drag(held, mirrored ? -d.x : d.x, d.y); e.Use();
        }
        else if (GUIUtility.hotControl == id && type == EventType.MouseUp) { GUIUtility.hotControl = 0; LetGo(); e.Use(); }
        else if (type == EventType.ScrollWheel && over) { Wheel(near, e.delta.y > 0 ? -1 : 1); e.Use(); }
        if (held != null && GUIUtility.hotControl != id && type == EventType.Repaint) LetGo(); // the button came up somewhere else
    }
    void Part(string name) { limb = name; poseGroup = name is "head" or "tilt" ? "Head" : name.EndsWith("hand") ? "Hands" : "Body"; }
    void LetGo() { if (held == null) return; string was = held; held = null; if (was.EndsWith("hand") && !Shaping) KeepHand(was == "left hand"); pull = new(); Keep(); } // he springs back; his place stays, and a hand when the timeline is open
    void PutBack() { set.dx = set.dy = 0; set.zoom = 1; Keep(); }

    void Drag(string what, double dx, double dy) // in his units, as seen in the video
    {
        bool shape = Shaping; var p = shape ? Touch() : pull; V o = blocky.Unplaced((0, 0)), q = blocky.Unplaced((dx, dy)); double ox = q.x - o.x, oy = q.y - o.y; // he may stand on his head
        void Add(string id, double by) { var dial = Array.Find(OwnMove.DIALS, d => d.id == id); dial.Set(p, dial.Get(p) + (float)by); }
        if (what == "body") { dx /= Room1; if (shape) { Add("x", dx); Add("lift", -dy); } else { set.dx = (float)Clamp(set.dx + dx, -700, 700); set.dy = (float)Clamp(set.dy - dy, -400, 500); } }
        else if (what == "head") { Add("yaw", ox / 110); Add("pitch", oy / 90); }
        else if (what == "tilt") Add("roll", ox / 170);
        else if (what == "chest") { Add("lean", ox / 46); Add("bow", oy / 74); }
        else
        {
            bool l = what == "left hand"; var g = l ? p.L : p.R; if (!g.on) { g = blocky.Hand(l ? -1 : 1); if (l) p.L = g; else p.R = g; }
            g.x = (float)Clamp(g.x + ox, -700, 700); g.y = (float)Clamp(g.y + oy, -500, 500);
        }
    }
    void Wheel(string what, int way)
    {
        if (what != null && what.EndsWith("hand"))
        {
            if (!Shaping && held != what) return; // there is nothing to turn yet
            var p = Shaping ? Touch() : pull; bool l = what == "left hand"; var g = l ? p.L : p.R; if (!g.on) { g = blocky.Hand(l ? -1 : 1); if (l) p.L = g; else p.R = g; } g.turn = (float)Math.IEEERemainder(g.turn + way * 0.15, Math.PI * 2);
        }
        else if (Shaping) { var p = Touch(); p.near = Mathf.Clamp(p.near * (way > 0 ? 1.06f : 1 / 1.06f), 0.3f, 4); }
        else { set.zoom = Mathf.Clamp(set.zoom * (way > 0 ? 1.06f : 1 / 1.06f), 0.4f, 4); Keep(); }
    }

    // ---------- the tab ----------
    void PosePanel()
    {
        if (!set.small) return;
        if (shaping == null)
        {
            GUILayout.Label("Make your own poses, animations and emotions. They get a button in the Act tab and a place in the timeline.");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("New pose", GUILayout.Height(30))) later = () => NewMove(false);
            if (GUILayout.Button("New emotion", GUILayout.Height(30))) later = () => NewMove(true);
            GUILayout.EndHorizontal();
            foreach (bool e in new[] { false, true }) if (Moves.Names(e).Any())
            {
                Skin.Title(e ? "My emotions: click to change" : "My poses: click to change");
                if (Keys(Moves.Names(e).Select(n => ('\0', n)), 2) is { } n) later = () => Shape(Moves.Find(n, e));
            }
            Skin.Title("Or start from a ready emotion");
            if (Keys(Character.MOOD_NAMES.Skip(1).Where(n => n is not ("inferno" or "zapped")).Select(n => ('\0', n)), 4) is { } feel) later = () => NewMove(true, feel, true);
            Skin.Title("Or from a ready pose. You get how he stands, not how he moves.");
            if (Keys(Blocky.POSES.Where(p => Array.IndexOf(Blocky.NINJA, p.name) < 0).Select(p => ('\0', p.name)), 3) is { } pose) later = () => NewMove(false, pose);
            if (GUILayout.Button("Open the folder")) { Directory.CreateDirectory(MoveFolder); Application.OpenURL("file:///" + MoveFolder.Replace('\\', '/')); }
            return;
        }
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Done", GUILayout.Height(28))) later = () => Shape(null);
        GUI.enabled = poseUndo.Count > 0; if (GUILayout.Button("Undo", GUILayout.Height(28))) later = UndoShape;
        GUI.enabled = true; if (GUILayout.Button(sure ? "Really delete?" : "Delete", GUILayout.Height(28))) later = sure ? Remove : () => sure = true;
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        newName = GUILayout.TextField(newName, 24, GUILayout.Width(180)); string tidy = Moves.Tidy(newName);
        GUI.enabled = tidy != shaping.name && Moves.Free(tidy); if (GUILayout.Button("Rename")) later = () => Rename(tidy);
        GUI.enabled = true; GUILayout.EndHorizontal();
        GUILayout.Label(poseRuns ? "Playing. Drag a dot to stop and change it." : "Drag the dots on him. Wheel: closer, or turn a hand.");

        if (Talking) { GUILayout.Label("Stop the voice first."); return; }
        if (Event.current.type == EventType.Layout || listed == null) listed = Shown; var p = listed; string[] groups = { "Body", "Head", "Face", "Hands" };
        int g0 = Array.IndexOf(groups, poseGroup), g1 = GUILayout.Toolbar(g0, groups); if (g1 != g0) later = () => poseGroup = groups[g1];
        foreach (var d in OwnMove.DIALS.Where(d => d.group == poseGroup)) if (Dialed(d.label, d.Get(p), d.lo, d.hi, d.middle) is { } v) d.Set(Touch(), v);
        if (poseGroup == "Face")
        {
            if (Pick3("Eyes", OwnMove.EYES, p.eye, "His own", 4) is { } eye) Touch().eye = eye;
            if (Pick3("Mouth while silent", OwnMove.MOUTHS, p.mouth, "Normal", 3) is { } mouth) Touch().mouth = mouth;
            if (Pick3("Sign beside his head", OwnMove.MARKS, p.mark, "None", 5) is { } mark) Touch().mark = mark;
        }
        if (poseGroup == "Hands") foreach (bool l in new[] { true, false })
        {
            var g = l ? p.L : p.R; Grip Mine() { var t = Touch(); var h = l ? t.L : t.R; if (!h.on) { h = blocky.Hand(l ? -1 : 1); if (l) t.L = h; else t.R = h; } return h; }
            if (Pick3(l ? "Hand on the left" : "Hand on the right", OwnMove.HANDS, g.on ? g.kind : "", "Free", 4) is { } kind) { if (kind == "") { var t = Touch(); (l ? t.L : t.R).on = false; } else Mine().kind = kind; }
            if (!g.on) continue;
            if (Dialed("Turn", g.turn, -3.15f, 3.15f, 0) is { } turn) Mine().turn = turn;
            if (Dialed("Size", g.size, 0.4f, 4, 1) is { } size) Mine().size = size;
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(g.front, " In front") != g.front) Mine().front = !g.front;
            if (GUILayout.Toggle(g.turned, " Thumb other side") != g.turned) Mine().turned = !g.turned;
            GUILayout.EndHorizontal();
        }
        if (!shaping.emotion && poseGroup == "Body") { var fx = particles.Names.Select(n => n.name).Prepend("").ToArray(); if (Pick3("Effect that goes off with it", fx, shaping.effect, "None", 4) is { } effect) shaping.effect = effect; }
    }

    static float? Dialed(string label, float v, float lo, float hi, float middle) // a slider with a way back; a value when you moved it
    {
        GUILayout.BeginHorizontal(); GUILayout.Label(label, GUILayout.Width(106)); float to = GUILayout.HorizontalSlider(v, lo, hi); bool back = GUILayout.Button("0", GUILayout.Width(22)); GUILayout.EndHorizontal();
        return back && v != middle ? middle : Math.Abs(to - v) > 1e-5f ? to : null;
    }
    static string Pick3(string label, string[] all, string now, string none, int wide)
    {
        GUILayout.Label(label); int at = Array.IndexOf(all, now), to = GUILayout.SelectionGrid(at, all.Select(n => n == "" ? none : Cap(n)).ToArray(), wide, GUILayout.Width(272));
        return to != at && to >= 0 ? all[to] : null;
    }

    // ---------- the animation bar ----------
    Posture sliding, listed; // listed: what the sliders show; the same from the layout to the picture
    void PoseBar(Rect r)
    {
        tiny ??= Skin.Tiny();
        GUILayout.BeginArea(r); GUILayout.BeginHorizontal();
        if (GUILayout.Button(poseRuns ? "Stop (Space)" : "Play (Space)", GUILayout.Width(96))) later = PoseRun;
        if (GUILayout.Button("+ Next posture", GUILayout.Width(100))) later = NextPosture;
        GUI.enabled = Here != null && shaping.steps.Count > 1 && !poseRuns; if (GUILayout.Button("Delete it (Del)", GUILayout.Width(100))) later = DropPosture; GUI.enabled = true;
        GUILayout.Label($"Length {shaping.sec:0.0} s", GUILayout.Width(84)); float sec = GUILayout.HorizontalSlider(shaping.sec, 0.2f, 20, GUILayout.MinWidth(50)); if (Math.Abs(sec - shaping.sec) > 1e-3f) SetLength(sec);
        if (shaping.emotion) GUILayout.Label("Goes on and on", GUILayout.Width(100));
        else { GUILayout.Label($"Plays {shaping.rounds}x", GUILayout.Width(60)); shaping.rounds = (int)Math.Round(GUILayout.HorizontalSlider(shaping.rounds, 1, 20, GUILayout.MinWidth(40))); }
        GUILayout.EndHorizontal(); GUILayout.EndArea();

        var bar = new Rect(r.x + 10, r.y + 34, r.width - 20, 36); float X(double t) => bar.x + (float)(t / shaping.sec) * bar.width;
        var e = Event.current; int id = GUIUtility.GetControlID("bar".GetHashCode(), FocusType.Passive); var type = e.GetTypeForControl(id);
        if (type == EventType.Repaint)
        {
            Block(bar, new Color(1, 1, 1, 0.07f)); float each = shaping.sec > 8 ? 1 : shaping.sec > 3 ? 0.5f : 0.1f;
            for (int i = 0; i * each <= shaping.sec + 1e-3f; i++) { Block(new Rect(X(i * each), bar.y, 1, bar.height), new Color(1, 1, 1, 0.1f)); if (each > 0.2f || i % 5 == 0) GUI.Label(new Rect(X(i * each) + 1, bar.yMax, 40, 14), $"{i * each:0.0}", tiny); }
            foreach (var s in shaping.steps) { bool on = s == Here && !poseRuns; float z = on ? 11 : 8; var was = GUI.color; GUI.color = on ? new Color(1, 0.75f, 0.25f) : new Color(0.55f, 0.75f, 1); GUI.DrawTexture(new Rect(X(s.at) - z, bar.center.y - z, z * 2, z * 2), dot != null ? dot : Texture2D.whiteTexture); GUI.color = was; }
            Block(new Rect(X(poseRuns ? PoseClock : poseAt) - 1, bar.y - 3, 2, bar.height + 6), Color.white);
        }
        else if (type == EventType.MouseDown && e.button == 0 && new Rect(bar.x - 12, bar.y, bar.width + 24, bar.height).Contains(e.mousePosition))
        {
            GUIUtility.hotControl = id; poseRuns = false; sliding = shaping.steps.OrderBy(s => Math.Abs(X(s.at) - e.mousePosition.x)).First(); if (Math.Abs(X(sliding.at) - e.mousePosition.x) > 12) sliding = null;
            poseAt = sliding?.at ?? TimeAt(); e.Use();
        }
        else if (GUIUtility.hotControl == id && type == EventType.MouseDrag)
        {
            double t = TimeAt(); if (sliding == null) poseAt = t; else if (!shaping.steps.Any(s => s != sliding && Math.Abs(s.at - t) < 0.06)) { sliding.at = (float)t; poseAt = t; Order(); }
            e.Use();
        }
        else if (GUIUtility.hotControl == id && type == EventType.MouseUp) { GUIUtility.hotControl = 0; sliding = null; e.Use(); }
        double TimeAt() => Clamp((e.mousePosition.x - bar.x) / bar.width) * shaping.sec;
        GUI.Label(new Rect(r.x + 10, bar.yMax + 14, r.width - 20, 18), "A dot is a posture: drag it to change its time. He moves from one to the next. Everything is saved by itself.", tiny);
    }

    // ---------- for checks: "shape:pull_left hand,40,-120" and so on ----------
    bool PoseScript(string what)
    {
        string Rest(string start) => what.Substring(start.Length).Replace('_', ' '); float N(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
        if (what == "newpose") NewMove(false); else if (what == "newemotion") NewMove(true); else if (what == "done") Shape(null); else if (what == "next_posture") NextPosture(); else if (what == "runs") PoseRun(); else if (what == "undoshape") UndoShape(); else if (what == "dropposture") DropPosture(); else if (what == "removeshape") Remove(); else if (what == "letgo") LetGo(); else if (what == "putback") PutBack(); else if (what == "loadmoves") LoadMoves();
        else if (what.StartsWith("copypose_")) NewMove(false, Rest("copypose_")); else if (what.StartsWith("copyfeel_")) NewMove(true, Rest("copyfeel_"), true);
        else if (what.StartsWith("shape_")) Shape(Moves.All.Find(m => m.name == Rest("shape_")));
        else if (what.StartsWith("named_")) Rename(Rest("named_"));
        else if (what.StartsWith("at_")) poseAt = N(Rest("at_"));
        else if (what.StartsWith("long_")) SetLength(N(Rest("long_")));
        else if (what.StartsWith("rounds_")) shaping.rounds = (int)N(Rest("rounds_"));
        else if (what.StartsWith("group_")) poseGroup = Rest("group_");
        else if (what.StartsWith("dial_")) { var a = Rest("dial_").Split(','); Array.Find(OwnMove.DIALS, d => d.id == a[0]).Set(Touch(), N(a[1])); }
        else if (what.StartsWith("wheel_")) { var a = Rest("wheel_").Split(','); for (int i = 0; i < Math.Abs(N(a[1])); i++) Wheel(a[0], N(a[1]) > 0 ? 1 : -1); }
        else if (what.StartsWith("eye_")) Touch().eye = Rest("eye_");
        else if (what.StartsWith("pull_")) { var a = Rest("pull_").Split(','); held = a[0]; Drag(a[0], N(a[1]), N(a[2])); if (Shaping) held = null; }
        else if (what.StartsWith("power_")) { var a = Rest("power_").Split(','); SetPower(a[0], N(a[1])); }
        else return false;
        return true;
    }
}
