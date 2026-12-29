// Do one part of a recording again, keep hand moves, and choose where your camera counts. All of it is on the timeline (TimelineView.cs).
// "Act it again" changes this recording. "Say it again" makes a new one beside it, because the length changes; the old one stays.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;

// "hand left -150 100 0.3 open": which side of the picture, units to the right and down from his chin, turned, shape. "hand left free": it does what it always does.
public static class HandKey
{
    public static bool Read(string what, out bool left, out Grip grip)
    {
        var p = what.Split(' ', StringSplitOptions.RemoveEmptyEntries); left = p.Length > 0 && p[0] == "left"; grip = null;
        if (p.Length < 2 || !left && p[0] != "right") return false;
        if (p[1] == "free") return p.Length == 2;
        bool N(int i, out float v) { v = 0; return i >= p.Length || float.TryParse(p[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v) && !float.IsNaN(v) && !float.IsInfinity(v); }
        if (p.Length < 3 || !N(1, out var x) || !N(2, out var y) || !N(3, out var turn)) return false;
        string kind = p.Length > 4 ? p[4] : "fist"; if (kind == "" || !OwnMove.HANDS.Contains(kind)) return false;
        grip = new Grip { on = true, x = Mathf.Clamp(x, -700, 700), y = Mathf.Clamp(y, -500, 500), turn = turn, kind = kind, turned = p.Length > 5 && p[5] == "turned" }; return true;
    }
    public static string Write(bool left, Grip g) => (left ? "left " : "right ") + (g == null ? "free" : FormattableString.Invariant($"{g.x:0} {g.y:0} {g.turn:0.00} {g.kind}{(g.turned ? " turned" : "")}"));

    // Where this hand is t seconds in. It glides from one key to the next. null = free
    public static Grip At(List<Cue> list, bool left, double t)
    {
        Cue a = null, b = null; Grip u = null, v = null;
        foreach (var c in list) if (c.kind == "hand" && Read(c.what, out bool l, out var g) && l == left) { if (c.at <= t) (a, u) = (c, g); else { (b, v) = (c, g); break; } }
        if (u == null || v == null) return u;
        double q = Mapping.Clamp((t - a.at) / Math.Max(1e-6, b.at - a.at)); float k = (float)(b.at - a.at < 0.3 ? q : q * q * (3 - 2 * q)); // keys close together come from the mouse: they are smooth already
        return new Grip { on = true, x = Mathf.Lerp(u.x, v.x, k), y = Mathf.Lerp(u.y, v.y, k), turn = u.turn + (float)Math.IEEERemainder(v.turn - u.turn, Math.PI * 2) * k, kind = u.kind, turned = u.turned };
    }
}

// Cutting and joining. No screen and no files, so Build.cs can check it.
public static class Splice
{
    public static string Track(Cue c) => c.kind switch // what lasts until the next one of the same. null = happens once
    {
        "scene" or "look" or "mood" or "does" or "stand" or "camera" or "layout" => c.kind,
        "hand" => c.what.StartsWith("left") ? "hand left" : "hand right",
        "wear" => c.what.StartsWith("costume ") ? "wear costume" : c.what.LastIndexOf(' ') is > 0 and var cut ? "wear " + c.what.Substring(0, cut) : null,
        _ => null,
    };
    public static bool Stays(Cue c) => c.kind is "camera" or "video" or "layout"; // not something he does: acting again does not remove it
    public static Dictionary<string, string> StateAt(IEnumerable<Cue> list, double t) { var d = new Dictionary<string, string>(); foreach (var c in list.Where(c => c.at <= t + 1e-6).OrderBy(c => c.at)) if (Track(c) is { } k) d[k] = c.what; return d; }

    // After a part everything goes on as it was planned: what you changed inside does not leak out.
    public static void Restore(List<Cue> list, Dictionary<string, string> was, double at)
    {
        var here = StateAt(list, at);
        foreach (var k in here.Keys.Union(was.Keys).ToList())
        {
            here.TryGetValue(k, out var now);
            string kind = k.Split(' ')[0]; var same = list.Where(c => Track(c) == k).OrderBy(c => c.at).ToList();
            string back = was.TryGetValue(k, out var v) ? v : kind switch { "mood" => "calm", "does" => "nothing", "stand" => "middle", "camera" => "on", "layout" => "full", "hand" => k.Substring(5) + " free", _ => same.Count > 1 ? same[0].what : null };
            if (back != null && back != now) list.Add(new Cue { at = at, kind = kind, what = back });
        }
    }

    // The part from..to becomes len seconds long. mine: what you did in it, counted from its beginning.
    public static List<Cue> Lines(List<Cue> script, List<Cue> mine, double from, double to, double len, bool keep)
    {
        var was = StateAt(script, to); var made = new List<Cue>(); double k = len / Math.Max(1e-6, to - from);
        foreach (var c in script) if (c.at < from || c.at >= to || keep || Stays(c)) made.Add(new Cue { kind = c.kind, what = c.what, at = c.at < from ? c.at : c.at >= to ? c.at + len - (to - from) : from + (c.at - from) * k });
        made.AddRange(mine.Where(c => c.at < len).Select(c => new Cue { kind = c.kind, what = c.what, at = from + Math.Max(0, c.at) }));
        made = made.OrderBy(c => c.at).ToList(); Restore(made, was, from + len); return made.OrderBy(c => c.at).ToList();
    }

    public static float[] Sound(float[] all, int from, int to, float[] part)
    {
        from = Math.Clamp(from, 0, all.Length); to = Math.Clamp(to, from, all.Length); var made = new float[from + part.Length + all.Length - to];
        Array.Copy(all, made, from); Array.Copy(part, 0, made, from, part.Length); Array.Copy(all, to, made, from + part.Length, all.Length - to);
        int soft = Recorder.RATE / 100; // 10 ms softer on both sides of a cut: no click
        foreach (int cut in new[] { from, from + part.Length }) for (int i = -soft; i < soft; i++) if (cut > 0 && cut < made.Length && cut + i >= 0 && cut + i < made.Length) made[cut + i] *= Math.Abs(i + 0.5f) / soft;
        return made;
    }

    // Without the silence before you began and after you stopped. First and last sample; (0, 0) = nothing was said
    public static (int from, int to) Spoken(float[] s)
    {
        int step = Recorder.RATE / 50; float top = 0; foreach (var v in s) top = Math.Max(top, Math.Abs(v)); if (top < 0.003f) return (0, 0);
        float need = Math.Max(0.003f, top * 0.06f); int a = Array.FindIndex(s, v => Math.Abs(v) > need), b = Array.FindLastIndex(s, v => Math.Abs(v) > need);
        return (Math.Max(0, a - step * 6), Math.Min(s.Length, b + step * 10));
    }
}

public partial class Studio
{
    (double from, double to)? part, only; // part: marked on the timeline; only: acting counts just here
    List<Cue> planWas; bool keepScript = true; // the timeline before you acted; your new acting goes on top of it
    bool saying; List<float> said; double? goAfter; // saying: this part is spoken again; said: the new sound; goAfter: where to look when it is ready
    const double LEAD = 2; // seconds you hear before the part begins

    bool Frozen => staged && !Talking && !saying && voice != null && recorder == null; // paused: he stands as in the video
    bool CameraOn => !staged || cues.At("camera", cursor) != "off";
    bool Inside => !acting || only is not { } o || TakeTime >= o.from && TakeTime < o.to;

    // ---------- his hands ----------
    double handAt, handFrom; string handWas;
    Posture WithHands() // what you drag now, or else what the timeline says
    {
        if (!staged || Shaping) return pull;
        Grip l = pull.L.on ? null : HandKey.At(cues.list, true, cursor), r = pull.R.on ? null : HandKey.At(cues.list, false, cursor); if (l == null && r == null) return pull;
        var p = pull.Copy(); if (l != null) p.L = l; if (r != null) p.R = r; return p;
    }
    bool Performing => take != null || acting;
    void FollowHand() // you move his hand while it is recorded: a key about nine times a second
    {
        if (held == null || !held.EndsWith("hand") || !Performing || !Inside || Now - handAt < 110) return;
        bool l = held == "left hand"; var g = l ? pull.L : pull.R; if (!g.on) return; string what = HandKey.Write(l, g); if (what == handWas) return;
        if (handWas == null) handFrom = TakeTime; handAt = Now; handWas = what; Put(TakeTime, "hand", what);
    }
    void KeepHand(bool left) // you let go
    {
        var g = left ? pull.L : pull.R; if (!g.on) return; bool moved = handWas != null; handWas = null;
        if (acting && moved) { double to = TakeTime; cues.list.RemoveAll(c => planWas.Contains(c) && c.at >= handFrom && c.at <= to && Splice.Track(c) == (left ? "hand left" : "hand right")); Replan(); } // the new move takes the place of the old one
        if (Performing) { if (Inside) Put(TakeTime, "hand", HandKey.Write(left, null)); return; }
        if (voice == null || !set.strip || !Idle || Talking) return;
        string what = HandKey.Write(left, g); var c = cues.list.Find(x => x.kind == "hand" && Math.Abs(x.at - cursor) < 0.05 && Splice.Track(x) == (left ? "hand left" : "hand right"));
        Change(() => { if (c == null) cues.list.Add(c = new Cue { at = cursor, kind = "hand" }); c.what = what; }); chosen = c; typed = null; if (!staged) Go(cursor);
        Note($"Hand kept at {Timeline.Clock(c.at)}. Go to another time and drag it again: he moves from one to the next. Free lets it go.");
    }

    // ---------- a part ----------
    void MarkPart()
    {
        if (part != null) { part = null; return; }
        if (voice == null) return; double a = Math.Min(cursor, Math.Max(0, voice.Seconds - 1)); part = (a, Math.Min(voice.Seconds, a + 3)); chosen = null;
    }
    void CameraHere(bool on)
    {
        if (part is not { } p) return;
        Change(() =>
        {
            string after = Splice.StateAt(cues.list, p.to).TryGetValue("camera", out var v) ? v : "on", now = on ? "on" : "off";
            cues.list.RemoveAll(c => c.kind == "camera" && c.at >= p.from && c.at <= p.to); cues.list.Add(new Cue { at = p.from, kind = "camera", what = now });
            if (after != now && p.to < voice.Seconds - 0.05) cues.list.Add(new Cue { at = p.to, kind = "camera", what = after });
        });
    }
    void PartRow()
    {
        var p = part.Value; bool on = cues.At("camera", p.from) != "off";
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Part {Timeline.Clock(p.from)} to {Timeline.Clock(p.to)}", GUILayout.Width(150));
        if (GUILayout.Button("Act it again", GUILayout.Width(88))) ActAlong(true);
        if (GUILayout.Button("Say it again", GUILayout.Width(88))) SayAgain();
        if (GUILayout.Button(on ? "Camera off here" : "Camera on here", GUILayout.Width(112))) CameraHere(!on);
        keepScript = GUILayout.Toggle(keepScript, " Keep the script"); GUILayout.FlexibleSpace(); if (GUILayout.Button("X", GUILayout.Width(24))) part = null;
        GUILayout.EndHorizontal();
        GUILayout.Label("Drag the two yellow edges. Act: same voice, new face and keys. Say: speak it again, as long as you like. You hear 2 seconds before it begins.");
    }
    string Prompt() // big, over the picture
    {
        if (!saying && !(acting && only != null)) return null;
        double left = (saying ? sayFrom : only.Value.from) - cursor; if (saying && said != null) return $"●  Say it now  {(Now - startedAt) / 1000:0}   (Space = done)";
        return left > 0 ? $"Get ready  {Math.Ceiling(left):0}" : $"●  Act now  {only.Value.to - cursor:0.0}";
    }

    // ---------- say it again ----------
    double sayFrom, sayTo;
    void SayAgain()
    {
        if (saying) { EndSay(); return; }
        if (part is not { } p || voice == null || !Idle || acting) return;
        if (mic == null) { Note("No microphone. Plug one in, or pick it in Setup."); return; }
        if (film is { Done: false }) { Note("Your face is still being read. Try again when it is ready."); return; }
        chosen = typed = null; Hush(); trying = null; noteUntil = 0; (sayFrom, sayTo) = p; double from = Math.Max(0, p.from - LEAD); saying = true;
        if (p.from - from > 0.3) Talk(false, from); else BeginSay();
    }
    void BeginSay() // now it is your turn
    {
        voiceAt = double.NaN; if (speaker != null) speaker.Stop(); Stage(sayFrom);
        said = new(); micRead = MicAt; startedAt = heardAt = Now; take = new Timeline(); faces = set.follow && Live && CameraOn ? new() : null; state = Doings(); Say("say it now");
    }
    void EndSay()
    {
        var sound = said?.ToArray(); var (lines, seen) = (take, faces); saying = false; said = null; take = null; faces = null; Hush(); Stage(sayFrom);
        if (sound == null) { Note("Stopped before your turn. Nothing changed."); return; }
        var (a, b) = Splice.Spoken(sound); if (b - a < Recorder.RATE / 5) { Note("I heard nothing, so nothing changed. Test your microphone in the Talk tab."); return; }
        double skip = (double)a / Recorder.RATE, len = (double)(b - a) / Recorder.RATE;
        var mine = lines.list.Select(c => new Cue { at = Math.Max(0, c.at - skip), kind = c.kind, what = c.what }).ToList();
        Rewrite(sayFrom, sayTo, sound[a..b], Splice.Lines(cues.list, mine, sayFrom, sayTo, len, keepScript), seen?.Select(f => (f.at - skip, f.r)).ToList(), len);
    }

    // A new recording beside this one: from..to becomes this sound, len seconds long. script: all of the new timeline.
    void Rewrite(double begin, double end, float[] sound, List<Cue> script, List<(double at, Reading r)> seen, double len)
    {
        try
        {
            Directory.CreateDirectory(VoiceFolder); string stem = Path.Combine(VoiceFolder, Regex.Replace(Path.GetFileNameWithoutExtension(voiceFile), @"_r\d+$", "")); int n = 1; while (Voice.KINDS.Any(k => File.Exists($"{stem}_r{n}{k}"))) n++;
            stem += "_r" + n; string half = stem + ".wav.part"; var all = Splice.Sound(voice.samples, (int)(begin * Recorder.RATE), (int)(end * Recorder.RATE), sound);
            WriteSafe(stem + ".timeline.txt", new Timeline { list = script }.Write());
            var old = film; if (old == null && File.Exists(FaceFile)) try { old = FaceVideo.Open(FaceFile); } catch (Exception e) { Say("face file broken: " + e.Message); }
            if (old != null || seen != null && seen.Any(f => f.r.scores != null))
            {
                var was = old?.All() ?? new(); var calm = old?.Rest ?? rest; int from = FaceVideo.Slot(begin), to = FaceVideo.Slot(end), slots = FaceVideo.Slot(begin + len) - from; while (was.Count < to) was.Add(new Reading());
                var part = seen == null ? new List<Reading>() : FaceVideo.Grid(seen, 0, len); while (part.Count < slots) part.Add(new Reading());
                new FaceVideo(was.Take(from).Concat(part.Take(slots).Select(r => Fit(r, calm))).Concat(was.Skip(to)).ToList(), calm).Save(stem + ".face");
            }
            using (var w = new BinaryWriter(File.Create(half))) { Recorder.WavHead(w, (long)all.Length * 2); foreach (var v in all) w.Write((short)(Mathf.Clamp(v, -1, 1) * 32767)); }
            File.Move(half, stem + ".wav"); Say($"said again: {len:0.00} s instead of {end - begin:0.00} s, {stem}.wav"); voicesAt = -1e9; Read(stem + ".wav"); goAfter = Math.Max(0, begin - LEAD);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note("The new part could not be saved: " + e.Message + " The old recording is unchanged."); }
    }

    Reading Fit(Reading r, Reading calm) => r.scores == null ? r : new Reading { scores = r.scores, hands = r.hands, x = r.x - rest.x + calm.x, y = r.y - rest.y + calm.y, z = r.z - rest.z + calm.z, side = r.side - rest.side + calm.side }; // you may sit differently now
}
