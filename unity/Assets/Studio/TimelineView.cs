// The timeline under the preview: play a voice file from any point, and move, change, add or delete what he does. Saved after every change.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using static Mapping;

public partial class Studio
{
    Timeline cues = new();
    int planned; // next one to happen
    double cursor; // where we are, in seconds
    Cue chosen, typed;
    readonly Stack<(string text, FaceVideo film, bool face)> undo = new(); // face: his face goes back as well
    void Remember(bool face = false) => undo.Push((cues.Write(), film, face));
    string voiceFile = "";
    DateTime fileAt; double lookedAt; // when we last read or wrote the timeline file
    string TimelineFile => Path.ChangeExtension(voiceFile, ".timeline.txt");

    // ---------- what he does at a time ----------
    bool staged; // the timeline is in charge; "before" comes back afterwards
    (string mood, int stand, string doing, Blocky.Spot place, bool desk, bool typing, bool music, bool social) before;
    readonly Dictionary<string, bool> wears = new(); // on top of your own switches, which stay as they are
    string cuedDraw; // "draw cat"
    double? cuedPower; // "mood joy 1.8"; without a number your own slider counts
    bool Has(string thing, bool own) => wears.TryGetValue(thing, out var on) ? on : own;

    void LoadCues()
    {
        chosen = typed = null; part = null; undo.Clear(); cursor = 0; fileAt = default;
        if (voice == null) { cues = new(); return; }
        try
        {
            if (File.Exists(TimelineFile)) { var at = File.GetLastWriteTimeUtc(TimelineFile); cues = Timeline.Parse(File.ReadAllText(TimelineFile), voice.words); if (cues.Odd.Count > 0) Note($"{cues.Odd.Count} lines of the timeline file could not be read. They are kept in the file."); fileAt = at; }
            else cues = set.gestures && film == null ? Filled() : new(); // with a video of you, he does what you did
            if (seed.voice == voiceFile) { cues.list.AddRange(seed.cues); seed = default; cues.Sort(); SaveCues(); goAfter = 1; } // it came from your video
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { cues = new(); Note("The timeline file could not be opened: " + e.Message); }
        Replan();
    }
    bool FileChanged => voice != null && File.Exists(TimelineFile) && File.GetLastWriteTimeUtc(TimelineFile) != fileAt;
    void LookAtFile() // you changed it in another program: yours counts
    {
        if (Now - lookedAt < 1000 || voice == null || Talking || recorder != null || moving || saying) return;
        lookedAt = Now; if (!FileChanged) return;
        double at = cursor; string was = cues.Write(); LoadCues(); if (fileAt == default) return; // still being saved: next time
        undo.Push((was, null, false)); Stage(Clamp(at, 0, voice.Seconds)); Note("The timeline file was changed outside the app, so it was read again."); Say("timeline read again");
    }
    Timeline Filled() => Timeline.Fill(voice.words, voice.spans, GAPS[Math.Clamp(set.lively, 0, 2)], voice.Seconds);
    void Replan() => planned = cues.list.Count(c => c.at < cursor);

    // Everything as it should be at this moment, also after a jump.
    void Stage(double t)
    {
        if (!staged) { before = (mood, stand, blocky.Doing, blocky.Place, blocky.Desk, blocky.Typing, blocky.Music, blocky.Social); staged = true; }
        cuedPower = null; mood = cues.Has("mood") ? "calm" : before.mood; stand = cues.Has("stand") ? 0 : before.stand; steppedAside = false; cuedScene = cuedDraw = cuedLook = cuedCostume = cuedClan = null;
        if (!cues.Has("does")) (blocky.Doing, blocky.Place, blocky.Desk, blocky.Typing) = (before.doing, before.place, before.desk, before.typing); else if (cues.At("does", t) == null) Does("nothing");
        wears.Clear(); (blocky.Music, blocky.Social) = (before.music, before.social);
        foreach (var kind in new[] { "scene", "look", "mood", "does", "stand" }) if (cues.At(kind, t) is { } now) Happen(kind, now);
        foreach (var c in cues.list) if (c.kind == "wear" && c.at <= t) Happen("wear", c.what);
        blocky.Still();
        if (set.small && cues.list.LastOrDefault(c => c.kind == "pose" && c.at <= t) is { } p) Pose(p.what, t - p.at);
        cursor = t; Replan();
    }

    void Curtain() // the timeline lets go
    {
        cursor = 0; Replan();
        if (!staged) return;
        staged = false; cuedScene = cuedDraw = cuedLook = cuedCostume = cuedClan = null; wears.Clear(); (mood, stand, blocky.Doing, blocky.Place, blocky.Desk, blocky.Typing, blocky.Music, blocky.Social) = before; blocky.Still();
    }

    void Go(double t)
    {
        if (voice == null || recorder != null || acting || saying) return;
        t = Clamp(t, 0, voice.Seconds); Stage(t);
        if (Talking) Sync(t);
    }
    void Sync(double t) { voiceAt = Now - t * 1000; voiceRead = (int)(t * Recorder.RATE); speaker.time = Math.Max(0, Math.Min((float)t, speaker.clip.length - 0.05f)); }

    void PlayPause()
    {
        if (saying) { EndSay(); return; }
        if (voice == null || recorder != null || saving != null || spoken != null) return;
        if (Talking) Hush(); else Talk(false, cursor > voice.Seconds - 0.1 ? 0 : cursor);
    }

    void RunCues(double t)
    {
        for (; planned < cues.list.Count && cues.list[planned].at <= t; planned++) { var c = cues.list[planned]; Happen(c.kind, c.what); Say($"cue {c.kind} {c.what}"); }
        cursor = Math.Min(t, voice.Seconds);
    }

    void Happen(string kind, string what) { cueing = true; try { Happens(kind, what); } finally { cueing = false; } }
    void Happens(string kind, string what) // names that do not exist do nothing: the file can be typed by hand
    {
        if (kind == "scene") { if (Scenes.NAMES.Contains(what)) cuedScene = what; }
        else if (kind == "look") { if (Looks.NAMES.Contains(what)) cuedLook = what; }
        else if (kind == "mood") { var (name, k) = Moves.Split(what, IsMood); if (IsMood(name)) { mood = name; cuedPower = k; } }
        else if (kind == "does") Does(what);
        else if (kind == "stand") { int i = Array.IndexOf(Timeline.STAND, what); if (i >= 0) stand = i - 1; }
        else if (kind == "wear") { if (!Timeline.WEAR.Contains(what)) return; if (what.StartsWith("costume ")) { cuedCostume = what.Substring(8); return; } int cut = what.LastIndexOf(' '); var p = new[] { what.Substring(0, cut), what.Substring(cut + 1) }; if (p[1] == "on" && Blocky.MASKS.Contains(p[0])) foreach (var m in Blocky.MASKS) wears[m] = false; wears[p[0]] = p[1] == "on"; if (p[0] == "music") blocky.Music = p[1] == "on"; if (p[0] == "battery") blocky.Social = p[1] == "on"; }
        else if (kind == "pose") { if (set.small && Now - reactedAt >= 3000) Pose(what, 0); } // you pressed a key: yours goes first
        else if (kind == "effect") { if (SHOTS.ContainsValue(what)) Shoot(what); else if (Moments.Known(what)) Moment(what); else if (particles.Names.Any(p => p.name == what)) Fx(what); }
        else if (kind == "popup") { if (Cards.KEYS.Any(k => k.name == what)) Card(what); }
        else if (kind == "bubble") cards.Bubble(what);
        else if (kind == "sound") Play(what);
    }

    void Does(string what)
    {
        if (!Choices("does").Contains(what)) return;
        cuedDraw = what.StartsWith("draw ") ? what.Substring(5) : null; if (cuedDraw != null) what = "draw";
        blocky.Place = what == "peek" ? Blocky.Spot.Peek : what == "hide" ? Blocky.Spot.Hide : Blocky.Spot.Stage;
        blocky.Desk = what is "desk" or "typing" or "code"; blocky.Typing = what is "typing" or "code"; deskByCode = what == "code";
        blocky.Doing = what is "nothing" or "desk" or "typing" or "peek" or "hide" ? null : what;
    }

    void Pose(string name, double age)
    {
        var (bare, power) = Moves.Split(name, IsPose); name = bare; if (name == "look") name = showing != 2 ? "point" : set.tall ? "point up" : stand < 0 ? "point right" : "point left";
        var p = Blocky.Find(name);
        if (p == null || age >= p.sec) return;
        blocky.Play(name, 0.6, age, power ?? set.big); if (age < 0.1) { foreach (var fx in p.fx) particles.Fire(fx); if (Blocky.NINJA.Contains(name)) Noise(name); }
    }

    // ---------- changing it ----------
    void Change(Action how)
    {
        if (voice == null || recorder != null || acting || saying) return; // still loading: there is nothing to change yet, and saving would lose what is in the file
        Remember(); how(); Changed();
    }
    void Changed()
    {
        cues.Sort(); SaveCues();
        if (Talking) Replan(); else Stage(cursor);
    }
    static void WriteSafe(string file, string text) { string half = file + ".part"; File.WriteAllText(half, text); File.Copy(half, file, true); File.Delete(half); } // a full disk must not empty the old one
    void SaveCues()
    {
        if (FileChanged) { lookedAt = 0; if (Talking) Note("The timeline file was changed outside the app. Pause to load it."); return; } // never write over what somebody else wrote
        try { WriteSafe(TimelineFile, cues.Write()); fileAt = File.GetLastWriteTimeUtc(TimelineFile); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { fileAt = File.GetLastWriteTimeUtc(TimelineFile); Note("The timeline could not be saved: " + e.Message); }
    }
    void Undo() { if (voice == null || undo.Count == 0 || recorder != null || acting || saying) return; var u = undo.Pop(); if (u.face) { film = u.film; SaveFace(); } cues = Timeline.Parse(u.text); chosen = typed = null; Changed(); }
    void Drop() { if (chosen == null || recorder != null) return; var c = chosen; chosen = null; Change(() => cues.list.Remove(c)); }
    void Add(string kind)
    {
        if (voice == null || recorder != null || acting || saying) return; if (kind == "video") { AddClip(); return; }
        var c = new Cue { at = cursor, kind = kind, what = kind == "bubble" ? "Your words" : kind == "scene" ? "bedroom" : kind == "look" ? "manga" : kind == "mood" ? "joy" : kind == "does" ? "overthink" : kind == "layout" ? cues.At(kind, cursor)?.StartsWith("full") != false ? "explain" : "full" : kind == "camera" ? cues.At(kind, cursor) == "off" ? "on" : "off" : kind == "hand" ? HandKey.Write(true, blocky.Hand(-1)) : Choices(kind)[0] };
        Change(() => cues.list.Add(c)); chosen = c; typed = null; Preview(c);
    }
    // ---------- an AI writes it ----------
    string ForAI()
    {
        var text = new System.Text.StringBuilder(Resources.Load<TextAsset>("AI Guide").text);
        text.Append($"\n---\n\n# The recording to direct now\n\nIt is {Timeline.Clock(voice.Seconds)} long. Answer with one code block.\n\n");
        string said = Path.ChangeExtension(voiceFile, ".txt");
        try { if (File.Exists(said)) text.Append("## The script\n\n" + File.ReadAllText(said).Trim() + "\n\n"); } catch (IOException) { } // the words below are enough
        if (voice.words.Count > 0) text.Append("## The words with their times\n\nA computer heard these, so some may be wrong.\n\n" + string.Join(" ", voice.words.Select(w => $"[{Timeline.Clock(w.at)}] {w.word}")) + "\n");
        else text.Append("## When he speaks\n\nThe words are not known, only the times.\n\n" + string.Join("\n", voice.spans.Select(s => $"{Timeline.Clock(s.from)} to {Timeline.Clock(s.to)}")) + "\n");
        if (ClipNames.Length > 0) text.Append("\n## Videos the user has\n\nUse them with `video`: " + string.Join(", ", ClipNames.Select(n => $"`\"{n}\"`" + (FileOf(n) is { Ok: true } f ? $" ({f.seconds.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)} seconds)" : ""))) + "\n");
        if (drawings.Names.Length > 0) text.Append("\n## Drawings the user made\n\nHe can draw these too: " + string.Join(", ", drawings.Names.Select(n => $"`draw {n}`")) + "\n");
        foreach (bool e in new[] { false, true }) if (Moves.Names(e).Any()) text.Append($"\n## {(e ? "Emotions" : "Poses")} the user made\n\nYou can use these too: " + string.Join(", ", Moves.Names(e).Select(n => $"`{(e ? "mood" : "pose")} {n}`")) + "\n");
        return text.Append("\n## The timeline as it is now\n\n```\n" + cues.Write() + "```\n").ToString();
    }

    void FromAI(string text)
    {
        if (voice == null || recorder != null || acting || saying) return;
        var got = Timeline.Parse(text ?? "", voice.words);
        try { if (drawings.Keep(text ?? "") is { Count: > 0 } made) Say("new drawings: " + string.Join(", ", made)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note("A drawing could not be saved: " + e.Message); }
        if (got.list.Count == 0) { Note("Nothing to use was copied. Copy the AI's answer first: lines like 0:12.40 mood joy."); return; }
        var bad = got.Odd.Where(l => l.StartsWith("@") || char.IsDigit(l[0])).Concat(got.list.Where(c => !Known(c)).Select(c => $"{c.kind} {c.what}")).ToList();
        got.ForgetOdd(); got.list.RemoveAll(c => !Known(c)); foreach (var c in got.list) c.at = Math.Min(c.at, voice.Seconds); foreach (var own in new[] { "video", "layout" }) if (!got.Has(own)) got.list.AddRange(cues.list.Where(c => c.kind == own)); // your films stay
        chosen = null; Change(() => cues = got);
        Note($"{got.list.Count} things set. Undo takes it back." + (bad.Count > 0 ? $" {bad.Count} not used: {string.Join("; ", bad.Take(2))}" : "")); Say($"from AI {got.list.Count}, not used: {string.Join("; ", bad)}");
    }
    bool Known(Cue c) => c.kind == "bubble" || c.kind == "effect" && Moments.Known(c.what) || Choices(c.kind).Contains(Bare(c));
    static string Bare(Cue c) => c.kind == "mood" ? Moves.Split(c.what, IsMood).name : c.kind == "pose" ? Moves.Split(c.what, IsPose).name : c.kind == "hand" ? HandKey.Read(c.what, out _, out var g) ? g?.kind ?? "free" : "?" : c.kind == "video" ? ClipKey.Read(c.what)?.file ?? "?" : c.kind == "layout" ? LayoutKey.Read(c.what)?.how ?? "?" : c.what; // without its strength; a hand: only its shape

    void Preview(Cue c) { if (!Talking && Timeline.ONCE.Contains(c.kind)) Happen(c.kind, c.what); }

    string[] Choices(string kind) => kind switch
    {
        "scene" => Scenes.NAMES, "look" => Looks.NAMES, "mood" => Character.MOOD_NAMES.Concat(Moves.Names(true)).ToArray(), "does" => Timeline.DOES.Concat(Sheets.Select(n => "draw " + n)).ToArray(), "wear" => Timeline.WEAR, "stand" => Timeline.STAND, "camera" => new[] { "on", "off" }, "video" => ClipNames, "layout" => LayoutKey.NAMES, "hand" => OwnMove.HANDS.Skip(1).Append("free").ToArray(),
        "pose" => Blocky.POSES.Select(p => p.name).Append("look").Concat(Moves.Names(false)).ToArray(),
        "effect" => particles.Names.Select(p => p.name).Concat(SHOTS.Values).Concat(Moments.ALL.Select(m => m.name).Where(n => n != "shout")).Concat(Moments.SHOUTS).Concat(Moments.SEALS).ToArray(),
        "popup" => Cards.KEYS.Select(k => k.name).Where(n => n != "bubble").ToArray(),
        "sound" => Sounds.KEYS.Select(k => k.name).Concat(own.Select(o => o.name)).ToArray(),
        _ => new string[0],
    };

    // ---------- on screen ----------
    static bool Low => Screen.height < 700; // small window: tighter rows, more room for the picture
    static float STRIP => Low ? 374 : 464; static float ROW => Low ? 13 : 18;
    const float WAVE = 46, NAMES = 58, CHIP = 74;
    static readonly Color[] INKS = { new(0.5f, 0.42f, 0.35f), new(0.3f, 0.5f, 0.5f), new(0.85f, 0.3f, 0.4f), new(0.25f, 0.55f, 0.85f), new(0.3f, 0.65f, 0.4f), new(0.55f, 0.75f, 0.3f), new(0.6f, 0.45f, 0.8f), new(0.45f, 0.5f, 0.6f), new(0.85f, 0.55f, 0.2f), new(0.75f, 0.3f, 0.65f), new(0.25f, 0.6f, 0.65f), new(0.6f, 0.55f, 0.25f), new(0.45f, 0.75f, 0.6f), new(0.8f, 0.65f, 0.25f), new(0.4f, 0.45f, 0.85f) };
    float wide = 70; // points per second
    Vector2 along, choices;
    bool moving, moved; double grab; int edge, trim; double trimAt; ClipKey trimmed; // edge: which side of the part you drag, 1 or 2
    Texture2D wave;
    GUIStyle tiny;

    void DrawWave() // one point every 20 ms, less for long files
    {
        if (wave != null) Destroy(wave);
        int n = Math.Clamp((int)(voice.Seconds * 50), 1, 8192), h = 32; wave = new Texture2D(n, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * h];
        for (int i = 0; i < n; i++)
        {
            float top = 0; for (long k = (long)i * voice.samples.Length / n, to = (long)(i + 1) * voice.samples.Length / n; k < to; k++) top = Math.Max(top, Math.Abs(voice.samples[k]));
            for (int y = 0; y < h; y++) if (Math.Abs(y - h / 2 + 0.5f) <= Math.Max(0.5f, top * h / 2)) px[y * n + i] = new Color32(120, 135, 165, 255);
        }
        wave.SetPixels32(px); wave.Apply();
    }

    static void Block(Rect r, Color c) { var was = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = was; }

    void TimelineStrip(Rect r)
    {
        tiny ??= Skin.Tiny();
        bool free = recorder == null && saving == null && !saying; GUI.enabled = free;
        GUILayout.BeginArea(r);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button(Talking ? "Pause (Space)" : "Play (Space)", GUILayout.Width(96))) PlayPause();
        if (GUILayout.Button("To start", GUILayout.Width(60))) Go(0);
        GUILayout.Label($"{Timeline.Clock(cursor)} / {Timeline.Clock(voice.Seconds)}", GUILayout.Width(112));
        if (GUILayout.Button(acting ? "Stop acting" : "Act along", GUILayout.Width(80))) ActAlong();
        GUI.enabled = free && !acting; if (GUILayout.Button(part == null ? "Retake a part" : "No part", GUILayout.Width(100))) { bool none = chosen != null && part != null; chosen = null; if (!none) MarkPart(); }
        GUI.enabled = free && undo.Count > 0; if (GUILayout.Button("Undo", GUILayout.Width(50))) Undo();
        GUI.enabled = free && !acting; if (GUILayout.Button("Fill in again", GUILayout.Width(86))) { chosen = null; Change(() => { var films = cues.list.Where(c => c.kind is "video" or "layout").ToList(); cues = Filled(); cues.list.AddRange(films); }); Note("Filled in again. Undo brings your version back."); }
        GUI.enabled = free;
        if (r.width > 700) GUILayout.Label("Zoom", GUILayout.Width(38)); wide = GUILayout.HorizontalSlider(wide, 12, 240, GUILayout.MinWidth(40));
        GUILayout.EndHorizontal();

        float tall = WAVE + ROW * Timeline.KINDS.Length;
        var all = GUILayoutUtility.GetRect(100, tall + 16, GUILayout.ExpandWidth(true));
        for (int i = 0; i < Timeline.KINDS.Length; i++) GUI.Label(new Rect(all.x, all.y + WAVE + i * ROW, NAMES, ROW), Cap(Timeline.KINDS[i]), tiny);
        if (Event.current.type == EventType.Repaint) lanesAt = new Rect(r.x + all.x + NAMES, r.y + all.y, all.width - NAMES, all.height); Lanes(new Rect(all.x + NAMES, all.y, all.width - NAMES, all.height), tall, free && !acting);

        GUILayout.BeginHorizontal();
        GUILayout.Label("Add:", GUILayout.Width(30));
        foreach (var kind in Timeline.KINDS) if (GUILayout.Button(Cap(kind), Skin.Small)) Add(kind);
        GUILayout.EndHorizontal();
        if (chosen == null && part != null) { GUI.enabled = free && !acting; PartRow(); GUI.enabled = free; }
        else if (chosen == null)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Copy for AI", GUILayout.Width(90))) { GUIUtility.systemCopyBuffer = ForAI(); Note("Copied. Paste it into an AI chat, copy its answer, then press Paste from AI."); }
            if (GUILayout.Button("Paste from AI", GUILayout.Width(100))) FromAI(GUIUtility.systemCopyBuffer);
            GUILayout.Label(cues.list.Count == 0 ? "Nothing here yet. Click the wave where you want something, then press a button after Add. Or press Act along, or Fill in again." : "Click the wave to jump there. Click a block to change it, drag to move it.");
            GUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{Cap(Splice.Track(chosen) is { } side && chosen.kind == "hand" ? side : chosen.kind)} at {Timeline.Clock(chosen.at)}", GUILayout.Width(130));
            if (chosen.kind == "bubble")
            {
                string text = GUILayout.TextField(chosen.what, 90);
                if (text != chosen.what && text.Trim() != "") { if (typed != chosen) { Remember(); typed = chosen; } chosen.what = text; SaveCues(); }
            }
            else if (chosen.what.StartsWith("shout "))
            {
                string text = "shout " + GUILayout.TextField(chosen.what.Substring(6), 12).ToLowerInvariant();
                if (text != chosen.what && Moments.Known(text)) { if (typed != chosen) { Remember(); typed = chosen; } chosen.what = text; SaveCues(); }
            }
            else if (chosen.kind == "video") ClipButtons();
            else if (chosen.kind == "layout") LayoutRow();
            else if (chosen.kind is "mood" or "pose" && Bare(chosen) is var bare && bare != "calm")
            {
                double now = Moves.Split(chosen.what, chosen.kind == "mood" ? IsMood : IsPose).power ?? (chosen.kind == "mood" ? PowerOf(bare) : set.big);
                GUILayout.Label($"How strong: {now:0.0}", GUILayout.Width(100)); double lead = Math.Round(GUILayout.HorizontalSlider((float)now, 0, 3, GUILayout.MinWidth(80)), 1);
                if (Math.Abs(lead - now) > 0.049) { if (typed != chosen) { Remember(); typed = chosen; } chosen.what = bare + lead.ToString(" 0.0", System.Globalization.CultureInfo.InvariantCulture); SaveCues(); if (!Talking) Stage(chosen.at + (chosen.kind == "pose" ? 0.5 : 0)); }
                GUILayout.FlexibleSpace();
            }
            else GUILayout.FlexibleSpace();
            var picked = chosen; if (GUILayout.Button("Delete (Del)", GUILayout.Width(90))) Drop();
            GUILayout.EndHorizontal();
            choices = GUILayout.BeginScrollView(choices); if (picked.kind == "video" && chosen == picked) ClipRow();
            var names = Choices(picked.kind); int at = Array.IndexOf(names, Bare(picked)), to = names.Length == 0 ? -1 : GUILayout.SelectionGrid(at, names.Select(Cap).ToArray(), Math.Max(3, (int)(r.width / 96)));
            if (to != at && to >= 0 && chosen == picked) { Change(() => picked.what = picked.kind == "hand" ? Shaped(picked.what, names[to]) : picked.kind == "video" ? new ClipKey { file = names[to] }.Write() : picked.kind == "layout" ? Relaid(picked.what, names[to]) : names[to]); if (!Talking) Go(picked.at); Preview(picked); }
            GUILayout.EndScrollView();
        }
        GUILayout.EndArea();
        GUI.enabled = true;
    }

    double Snap(Cue c, double at) // close to another video, to its layout or to the white line: exactly there, no gap
    {
        double len = ClipLength(c), best = at, near = 7 / wide; foreach (double s in cues.list.Where(o => o != c && o.kind is "video" or "layout" && o != c).SelectMany(o => o.kind == "video" ? new[] { o.at, o.at + ClipLength(o) } : new[] { o.at }).Append(0))
        { if (Math.Abs(at - s) < near) (near, best) = (Math.Abs(at - s), s); if (Math.Abs(at + len - s) < near) (near, best) = (Math.Abs(at + len - s), s - len); }
        return best;
    }
    string Shaped(string hand, string kind) { HandKey.Read(hand, out bool left, out var g); if (kind == "free") return HandKey.Write(left, null); g ??= blocky.Hand(left ? -1 : 1); g.kind = kind; return HandKey.Write(left, g); }
    static string Relaid(string what, string how) { var k = LayoutKey.Read(what) ?? new LayoutKey(); k.how = how; return k.Write(); }
    static string Said(Cue c) => c.what.StartsWith("costume ") ? c.what.Substring(8) : c.kind is "video" or "layout" ? Bare(c) : c.what; // short enough for its block
    void Lanes(Rect area, float tall, bool free)
    {
        float full = Math.Max(area.width, (float)voice.Seconds * wide + CHIP), head = (float)cursor * wide;
        if (Talking && !moving && (head < along.x || head > along.x + area.width * 0.9f)) along.x = Math.Max(0, head - area.width * 0.1f); // follow
        along = GUI.BeginScrollView(area, along, new Rect(0, 0, full, tall), true, false);
        var e = Event.current; int id = GUIUtility.GetControlID(FocusType.Passive);
        Rect Chip(Cue c) => c.kind == "hand" ? new((float)c.at * wide - 1, WAVE + Array.IndexOf(Timeline.KINDS, c.kind) * ROW + (c.what.StartsWith("left") ? 0 : ROW / 2), 9, ROW / 2) : c.kind == "video" ? new((float)c.at * wide, WAVE + Array.IndexOf(Timeline.KINDS, c.kind) * ROW + 1, Math.Max(10, (float)ClipLength(c) * wide), ROW - 2) : new((float)c.at * wide, WAVE + Array.IndexOf(Timeline.KINDS, c.kind) * ROW + 1, Math.Min(CHIP, Math.Max(30, 14 + Said(c).Length * 7)), ROW - 2);

        if (e.type == EventType.Repaint)
        {
            float from = along.x - 60, till = along.x + area.width; // only what is in view: a long recording has thousands of words
            for (int i = 0; i < Timeline.KINDS.Length; i++) Block(new Rect(0, WAVE + i * ROW, full, ROW), new Color(1, 1, 1, i % 2 == 0 ? 0.05f : 0.02f));
            if (wave != null) GUI.DrawTexture(new Rect(0, 14, (float)voice.Seconds * wide, 18), wave);
            int each = wide > 60 ? 1 : wide > 25 ? 5 : 10;
            for (int s = Math.Max(0, (int)(from / wide) / each * each); s <= voice.Seconds && s * wide < till; s += each) { Block(new Rect(s * wide, 0, 1, tall), new Color(1, 1, 1, 0.09f)); GUI.Label(new Rect(s * wide, -1, 50, 15), $"{s / 60}:{s % 60:00}", tiny); }
            float end = -9; foreach (var (at, word) in voice.words) { float x = (float)at * wide; if (x < from) continue; if (x > till) break; float w = tiny.CalcSize(new GUIContent(word)).x; if (x < end) continue; GUI.Label(new Rect(x, 30, w + 2, 16), word, tiny); end = x + w; }
            foreach (var c in cues.list)
            {
                var b = Chip(c); if (b.x > till) continue; bool lasts = c.kind is "scene" or "look" or "mood" or "does" or "stand" or "camera" or "layout"; if (!lasts && b.xMax < from) continue; int k = Array.IndexOf(Timeline.KINDS, c.kind); var ink = INKS[k];
                bool known = b.xMax < from || Known(c); if (!known) ink = Color.gray;
                if (lasts && c.what is not ("calm" or "blocky" or "nothing" or "middle" or "on" or "full")) // how long it lasts
                {
                    double to = cues.list.Where(n => n.kind == c.kind && n.at > c.at).Select(n => n.at).DefaultIfEmpty(voice.Seconds).Min();
                    Block(new Rect(b.x, b.y, (float)(to - c.at) * wide, b.height), new Color(ink.r, ink.g, ink.b, 0.35f));
                }
                if (c == chosen) Block(new Rect(b.x - 1, b.y - 1, b.width + 2, b.height + 2), Color.white);
                if (c.kind == "hand") // left hand above, right hand below; a line while the hand is held
                {
                    if (known && Bare(c) != "free") { double to = cues.list.Where(n => n.at > c.at && Splice.Track(n) == Splice.Track(c)).Select(n => n.at).DefaultIfEmpty(voice.Seconds).First(); Block(new Rect(b.x, b.center.y - 1, (float)(to - c.at) * wide, 2), ink); }
                    Block(b, known && Bare(c) == "free" ? new Color(0.45f, 0.45f, 0.5f) : ink); continue;
                }
                if (c.kind == "video") { Block(b, ink); Block(new Rect(b.x, b.y, 3, b.height), Color.white); Block(new Rect(b.xMax - 3, b.y, 3, b.height), Color.white); GUI.Label(new Rect(b.x + 5, b.y, Math.Max(0, b.width - 10), b.height), known ? Said(c) : Said(c) + "?", tiny); continue; }
                Block(b, ink); GUI.Label(b, known ? Said(c) : Said(c) + "?", tiny);
            }
            if (film != null) { float y = WAVE + Array.IndexOf(Timeline.KINDS, "camera") * ROW + ROW - 3; for (double s = Math.Max(0, Math.Floor(from / wide * 5) / 5); s < voice.Seconds && s * wide < till; s += 0.2) if (film.At(s).r?.scores != null) Block(new Rect((float)s * wide, y, wide / 5 + 0.5f, 2), Skin.GOOD); } // your face was seen here
            if (part is { } m) { Block(new Rect((float)m.from * wide, 0, (float)(m.to - m.from) * wide, tall), new Color(1, 0.85f, 0.2f, 0.13f)); foreach (double s in new[] { m.from, m.to }) { Block(new Rect((float)s * wide - 1, 0, 2, tall), new Color(1, 0.85f, 0.2f)); Block(new Rect((float)s * wide - 5, 0, 10, 14), new Color(1, 0.85f, 0.2f)); } }
            Block(new Rect(head, 0, 2, tall), Color.white);
        }

        var type = e.GetTypeForControl(id);
        if (free && type == EventType.MouseDown && e.button == 0 && new Rect(along.x, 0, area.width, tall).Contains(e.mousePosition))
        {
            float mx = e.mousePosition.x; edge = 0; bool top = e.mousePosition.y < WAVE; if (part is { } p0 && top) edge = Math.Abs(mx - p0.to * wide) < 8 ? 2 : Math.Abs(mx - p0.from * wide) < 8 ? 1 : 0;
            if (edge == 0 && top && e.shift) { double s = Clamp(mx / wide, 0, voice.Seconds); part = (s, s); edge = 2; }
            if (edge != 0) { GUIUtility.hotControl = id; chosen = typed = null; e.Use(); GUI.EndScrollView(); return; }
            var hit = cues.list.LastOrDefault(c => Chip(c).Contains(e.mousePosition));
            GUIUtility.hotControl = id; chosen = hit; typed = null; moving = hit != null; moved = false; trim = 0;
            if (hit == null) Go(e.mousePosition.x / wide);
            else if (hit.kind == "video") // the white line goes where you click, so that you can cut there
            {
                var b = Chip(hit); trim = b.width < 24 ? 0 : b.xMax - mx < 7 ? 2 : mx - b.x < 7 ? 1 : 0; trimmed = ClipKey.Read(hit.what); trimAt = hit.at; if (trimmed == null || FileOf(trimmed.file) is not { Ok: true }) trim = 0;
                grab = hit.at - mx / wide; if (!Talking) Go(mx / wide);
            }
            else { grab = hit.at - e.mousePosition.x / wide; if (!Talking) Go(hit.at); Preview(hit); }
            e.Use();
        }
        else if (GUIUtility.hotControl == id && type == EventType.MouseDrag)
        {
            double t = e.mousePosition.x / wide;
            if (edge != 0 && part is { } p1) { t = Clamp(t, 0, voice.Seconds); part = edge == 1 ? (Math.Min(t, p1.to), p1.to) : (p1.from, Math.Max(t, p1.from)); }
            else if (!moving) Go(t);
            else if (chosen != null)
            {
                if (!moved) { Remember(); moved = true; }
                if (trim != 0 && FileOf(trimmed.file) is { Ok: true } f)
                {
                    var k = trimmed.Copy(); double end = k.from + k.Length(f.seconds), by = trim == 1 ? Clamp(t - trimAt, -Math.Min(k.from, trimAt), end - k.from - 0.2) : 0;
                    if (trim == 1) { k.from += by; k.to = end; chosen.at = trimAt + by; } else k.to = Clamp(k.from + t - trimAt, k.from + 0.2, f.seconds);
                    chosen.what = k.Write(); if (!Talking) cursor = Math.Min(voice.Seconds, trim == 1 ? chosen.at : chosen.at + k.to.Value - k.from - 0.04);
                }
                else { chosen.at = Clamp(chosen.kind == "video" ? Snap(chosen, t + grab) : t + grab, 0, voice.Seconds); if (!Talking) cursor = chosen.kind == "video" ? Clamp(t, 0, voice.Seconds) : chosen.at; }
            }
            e.Use();
        }
        else if (GUIUtility.hotControl == id && type == EventType.MouseUp)
        {
            if (edge != 0 && part is { } p2 && p2.to - p2.from < 0.3) { double a = Math.Min(p2.from, Math.Max(0, voice.Seconds - 1)); part = (a, Math.Min(voice.Seconds, a + 1)); } edge = 0;
            GUIUtility.hotControl = 0; if (moved && chosen != null) Changed(); moving = moved = false; e.Use();
        }
        GUI.EndScrollView();
    }
}
