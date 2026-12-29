// Your own videos in the picture: Videos/Avatar/Clips. Each one is a block on the timeline that you move, cut, crop and size; the text line says it all.
// ffmpeg first makes a copy that is quick to jump around in (Clips/ready), so every phone and camera file works. Your file itself is never changed.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Video;
using static Mapping;

// video "trip.mp4" from 2 to 6.5 at 0.5 0.5 size 1 crop 0 0 0 0 sound 1 behind
// from, to: seconds in the file. at: where its middle is, 0..1 of the picture. size 1: just fits. crop: cut off left, top, right, bottom, 0..1. What is as usual may be left out.
public class ClipKey
{
    public string file; public double from, x = 0.5, y = 0.5, size = 1, l, t, r, b, sound = 1; public double? to; public bool behind;
    static readonly Regex NAME = new("^(?:\"([^\"]+)\"|(\\S+))\\s*(.*)$");
    static readonly (string word, int count)[] WORDS = { ("from", 1), ("to", 1), ("at", 2), ("size", 1), ("crop", 4), ("sound", 1), ("behind", 0) };

    public static ClipKey Read(string what) // null = not to be understood
    {
        var m = NAME.Match(what); if (!m.Success) return null;
        var k = new ClipKey { file = m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value }; var p = m.Groups[3].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < p.Length;)
        {
            var (word, count) = Array.Find(WORDS, w => w.word == p[i]); if (word == null || i + count >= p.Length + (count == 0 ? 1 : 0)) return null;
            var v = new double[count]; for (int n = 0; n < count; n++) if (!double.TryParse(p[i + 1 + n], NumberStyles.Float, CultureInfo.InvariantCulture, out v[n]) || double.IsNaN(v[n]) || double.IsInfinity(v[n])) return null;
            i += count + 1;
            if (word == "from") k.from = Math.Max(0, v[0]); else if (word == "to") k.to = v[0]; else if (word == "at") (k.x, k.y) = (Clamp(v[0], -1, 2), Clamp(v[1], -1, 2)); else if (word == "size") k.size = Clamp(v[0], 0.05, 10);
            else if (word == "crop") (k.l, k.t, k.r, k.b) = (Clamp(v[0], 0, 0.95), Clamp(v[1], 0, 0.95), Clamp(v[2], 0, 0.95), Clamp(v[3], 0, 0.95)); else if (word == "sound") k.sound = Clamp(v[0], 0, 2); else k.behind = true;
        }
        if (k.l + k.r > 0.95) k.r = 0.95 - k.l; if (k.t + k.b > 0.95) k.b = 0.95 - k.t; if (k.to <= k.from) k.to = k.from + 0.1; return k;
    }
    public string Write()
    {
        static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        return $"\"{file}\"" + (from > 0 ? " from " + N(from) : "") + (to is { } e ? " to " + N(e) : "") + (x != 0.5 || y != 0.5 ? $" at {N(x)} {N(y)}" : "") + (size != 1 ? " size " + N(size) : "")
            + (l + t + r + b > 0 ? $" crop {N(l)} {N(t)} {N(r)} {N(b)}" : "") + (sound != 1 ? " sound " + N(sound) : "") + (behind ? " behind" : "");
    }
    public ClipKey Copy() => (ClipKey)MemberwiseClone();
    public double Length(double whole) => Math.Max(0.1, Math.Min(to ?? whole, whole) - from);

    // Where the whole film would be in a picture of w x h, and what is left of it after cropping. shape: its width / height
    public Rect Whole(double w, double h, double shape) { double wide = Math.Min(w, h * shape) * size, high = wide / shape; return new Rect((float)(x * w - wide / 2), (float)(y * h - high / 2), (float)wide, (float)high); }
    public Rect Seen(double w, double h, double shape) { var a = Whole(w, h, shape); return new Rect(a.x + (float)l * a.width, a.y + (float)t * a.height, a.width * (float)(1 - l - r), a.height * (float)(1 - t - b)); }
    public void Into(Rect box, bool fill, double w, double h, double shape) // what is left of it goes into this box, 0..1 of the picture
    {
        double vw = 1 - l - r, vh = 1 - t - b, a = box.width * w / vw, c = box.height * h / vh * shape, wide = fill ? Math.Max(a, c) : Math.Min(a, c);
        size = Clamp(wide / Math.Min(w, h * shape), 0.05, 10); x = box.center.x - (l + vw / 2 - 0.5) * wide / w; y = box.center.y - (t + vh / 2 - 0.5) * wide / shape / h;
    }
}

public class ClipFile
{
    public static readonly string[] KINDS = { ".mp4", ".mov", ".mkv", ".webm", ".avi", ".m4v", ".wmv", ".mts", ".3gp", ".gif" };
    public string path, error; public double seconds; public int w = 16, h = 9; public float[] sound = new float[0]; public AudioClip heard;
    public Task task; public bool Done => task is { IsCompleted: true }; public bool Ok => Done && error == null; public double Shape => (double)w / h;

    public ClipFile(string file, string into, Task after) => task = Task.Run(() => // one after the other: they need the whole computer
    {
        try { after?.Wait(); } catch (AggregateException) { }
        try { Make(file, into); } catch (Exception e) { error = e is Voice.NoFfmpeg ? e.Message : e is IOException or UnauthorizedAccessException ? "It could not be opened: " + e.Message : "This is not a video that can be read."; }
    });
    void Make(string file, string into)
    {
        var info = new FileInfo(file); if (!info.Exists) throw new FileNotFoundException(Path.GetFileName(file) + " is gone."); Directory.CreateDirectory(into);
        string stem = Path.Combine(into, $"{info.Name}.{info.Length:x}{info.LastWriteTimeUtc.Ticks:x}"), film = stem + ".mp4", wav = stem + ".wav", half = stem + ".part";
        if (!File.Exists(film)) // ponytail: HDR phone films look a bit pale; add a tone map when that is a problem
        {
            Voice.Run("ffmpeg", $"-hide_banner -loglevel error -y -i \"{file}\" -map 0:v:0 -an -vf \"scale=w='min(1920,iw)':h='min(1920,ih)':force_original_aspect_ratio=decrease:force_divisible_by=2:out_color_matrix=bt709:out_range=tv,setsar=1,fps={Recorder.FPS},format=yuv420p\" -c:v libx264 -preset veryfast -crf 18 -g 10 -bf 0 -colorspace bt709 -color_primaries bt709 -color_trc bt709 -movflags +faststart -f mp4 \"{half}\"");
            File.Move(half, film);
        }
        if (!File.Exists(wav))
        {
            try { Voice.Run("ffmpeg", $"-hide_banner -loglevel error -y -i \"{file}\" -vn -map 0:a:0 -af aresample=async=1:first_pts=0 -ac 1 -ar {Recorder.RATE} -c:a pcm_s16le -map_metadata -1 -fflags +bitexact -f wav \"{half}\""); }
            catch (Exception e) when (e is not Voice.NoFfmpeg) { File.WriteAllBytes(half, new byte[0]); } // a film without sound
            File.Move(half, wav);
        }
        string said = Voice.Run("ffmpeg", $"-hide_banner -i \"{film}\" -map 0:v -c copy -f null -"); var d = Regex.Match(said, @"Duration: (\d+):(\d+):([\d.]+)"); var s = Regex.Match(said, @"Video: .*?, (\d{2,5})x(\d{2,5})");
        if (!d.Success || !s.Success) throw new Exception("no picture");
        (w, h) = (int.Parse(s.Groups[1].Value), int.Parse(s.Groups[2].Value)); seconds = int.Parse(d.Groups[1].Value) * 3600 + int.Parse(d.Groups[2].Value) * 60 + double.Parse(d.Groups[3].Value, CultureInfo.InvariantCulture);
        var bytes = File.ReadAllBytes(wav); if (bytes.Length > 44) { sound = new float[(bytes.Length - 44) / 2]; for (int i = 0; i < sound.Length; i++) sound[i] = BitConverter.ToInt16(bytes, 44 + i * 2) / 32768f; } // ponytail: all of it in memory, 11 MB a minute
        path = film;
    }
}

public partial class Studio
{
    class Running { public VideoPlayer film; public AudioSource sound; public double asked = -1, soughtAt = -1e9; public bool begun, right; public bool Ready => right && film.texture != null; } // right: it has shown the picture it should
    readonly Dictionary<string, ClipFile> clipFiles = new(); readonly Dictionary<Cue, Running> running = new();
    string[] clipNames = new string[0]; double clipsAt = -1e9; Task clipLast; bool exportAsked;
    string ClipFolder => Path.Combine(outFolder ?? Folder, "Clips");
    string[] ClipNames
    {
        get
        {
            if (Now - clipsAt > 2000) { clipsAt = Now; try { clipNames = Directory.Exists(ClipFolder) ? Directory.GetFiles(ClipFolder).Where(f => ClipFile.KINDS.Contains(Path.GetExtension(f).ToLowerInvariant())).Select(f => Path.GetFileName(f).ToLowerInvariant()).OrderBy(f => f).ToArray() : new string[0]; } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } } // next time
            return clipNames;
        }
    }
    ClipFile FileOf(string name)
    {
        if (clipFiles.TryGetValue(name, out var f)) return f; if (!ClipNames.Contains(name)) return null;
        f = clipFiles[name] = new ClipFile(Path.Combine(ClipFolder, name), Path.Combine(ClipFolder, "ready"), clipLast); clipLast = f.task; Say("prepares " + name); return f;
    }
    IEnumerable<(Cue c, ClipKey k, ClipFile f)> Films => cues.list.Where(c => c.kind == "video").Select(c => { var k = ClipKey.Read(c.what); return (c, k, k == null ? null : FileOf(k.file)); }).Where(x => x.Item3 != null);
    double ClipLength(Cue c) => ClipKey.Read(c.what) is { } k ? FileOf(k.file) is { Ok: true } f ? k.Length(f.seconds) : k.to is { } e ? e - k.from : 1 : 1;
    double ShowTime => Talking ? (Now - voiceAt) / 1000 : cursor;
    bool FilmChosen => chosen is { kind: "video" } && Frozen;
    List<(Cue c, ClipKey k, ClipFile f)> onScreen = new(); // now, the lowest first
    bool FilmBehind => onScreen.Any(x => x.k.behind);

    void RunClips() // every film is where the voice is
    {
        double t = ShowTime; onScreen.Clear(); double room = 0; var used = new HashSet<Cue>();
        if (voice != null && cues.Has("video")) foreach (var (c, k, f) in Films.ToList())
        {
            if (!f.Ok || !staged) continue;
            double len = k.Length(f.seconds), lead = !k.behind && (Shares(c.at) || Shares(t) || Shares(t + ROOM)) ? ROOM : 0; if (t < c.at - 3 || t >= c.at + len + lead || used.Count >= 4) continue; // ponytail: four films at a time, a laptop cannot do more
            used.Add(c); bool now = t >= c.at - lead, live = t >= c.at && t < c.at + len && Talking; double want = k.from + Clamp(t - c.at, 0, len - 1.0 / Recorder.FPS); if (lead > 0) room = Math.Max(room, Soft(Math.Min(t - c.at + lead, c.at + len + lead - t) / lead)); // he makes room before it, and comes back after it
            if (!running.TryGetValue(c, out var r) || r.film.url != f.path) { if (r != null) Destroy(r.film.gameObject); running[c] = r = Open(f); }
            if (now) onScreen.Add((c, k, f));
            if (!r.film.isPrepared) continue;
            if (!r.begun) { r.begun = true; r.film.Play(); } if (r.film.frame < 0) continue; // it shows nothing before it has played a moment
            double off = want - r.film.time; if (Math.Abs(r.film.frame - want * Recorder.FPS) < 3) r.right = true;
            if (live) { if (!r.film.isPlaying) r.film.Play(); if (Math.Abs(off) > 0.3 && Now - r.soughtAt > 500) { r.film.time = want; r.soughtAt = Now; } r.film.playbackSpeed = (float)(1 + Clamp(off, -0.2, 0.2)); r.asked = -1; }
            else { if (r.film.isPlaying) r.film.Pause(); if (Math.Abs(want - r.asked) > 0.01 && Now - r.soughtAt > 80) { r.film.frame = (long)Math.Round(want * Recorder.FPS); r.asked = want; r.soughtAt = Now; } }
            if (f.sound.Length > 0)
            {
                if (f.heard == null) { f.heard = AudioClip.Create(k.file, f.sound.Length, 1, Recorder.RATE, false); f.heard.SetData(f.sound, 0); }
                if (r.sound.clip != f.heard) r.sound.clip = f.heard; r.sound.volume = (float)Math.Min(1, k.sound); bool on = live && k.sound > 0 && want < f.heard.length - 0.05;
                if (on && (!r.sound.isPlaying || Math.Abs(r.sound.time - want) > 0.12)) { r.sound.time = (float)want; if (!r.sound.isPlaying) r.sound.Play(); } else if (!on && r.sound.isPlaying) r.sound.Stop();
            }
        }
        bool Plays((Cue c, ClipKey k, ClipFile f) x) => t >= x.c.at && t < x.c.at + x.k.Length(x.f.seconds);
        if (onScreen.Any(x => !x.k.behind && Plays(x))) onScreen.RemoveAll(x => !Plays(x)); given = room;
        foreach (var c in running.Keys.Where(c => !used.Contains(c)).ToList()) { Destroy(running[c].film.gameObject); running.Remove(c); }
        if (exportAsked && (voice == null || Films.All(x => x.f.Done && (!x.f.Ok || x.c.at > 1 || running.TryGetValue(x.c, out var r) && r.Ready)))) { exportAsked = false; Talk(true); }
    }
    Running Open(ClipFile f)
    {
        var o = new GameObject("film"); var p = o.AddComponent<VideoPlayer>(); p.playOnAwake = false; p.source = VideoSource.Url; p.url = f.path; p.renderMode = VideoRenderMode.APIOnly; p.audioOutputMode = VideoAudioOutputMode.None; p.isLooping = false; p.skipOnDrop = true; p.Prepare();
        var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; return new Running { film = p, sound = s };
    }
    bool WaitForClips() // the export begins when all films can be shown
    {
        if (exportAsked || !cues.Has("video") || Films.All(x => x.f.Done && (!x.f.Ok || x.c.at > 1 || running.TryGetValue(x.c, out var r) && r.Ready))) return false;
        Hush(); Stage(0); exportAsked = true; Note("Your videos are being prepared. The export starts by itself."); return true;
    }
    void ClipSounds() // into the file that is being made
    {
        foreach (var (c, k, f) in Films) if (f.Ok && f.sound.Length > 0 && k.sound > 0)
        {
            int a = Math.Min(f.sound.Length, (int)(k.from * Recorder.RATE)), n = Math.Min(f.sound.Length - a, (int)(Math.Min(k.Length(f.seconds), Math.Max(0, voice.Seconds + 0.5 - c.at)) * Recorder.RATE)); if (n <= 0) continue;
            var s = new float[n]; Array.Copy(f.sound, a, s, 0, n); int soft = Math.Min(n / 2, Recorder.RATE / 200); for (int i = 0; i < soft; i++) { s[i] *= (float)i / soft; s[n - 1 - i] *= (float)i / soft; } // no click at a cut
            recorder.Effect(c.at, s, (float)k.sound);
        }
    }
    void ForgetClipSounds() { foreach (var f in clipFiles.Values) if (f.heard != null) { Destroy(f.heard); f.heard = null; } }

    void DrawClips(RenderTexture to, bool behind)
    {
        if (!onScreen.Any(x => x.k.behind == behind)) return;
        RenderTexture.active = to; GL.PushMatrix(); int w = behind ? W : PW, h = behind ? H : PH; GL.LoadPixelMatrix(0, w, h, 0);
        foreach (var (c, k, f) in onScreen) if (k.behind == behind && running.TryGetValue(c, out var r) && r.Ready)
            Graphics.DrawTexture(k.Seen(w, h, f.Shape), r.film.texture, new Rect((float)k.l, (float)k.b, (float)(1 - k.l - k.r), (float)(1 - k.t - k.b)), 0, 0, 0, 0);
        GL.PopMatrix(); RenderTexture.active = null;
    }

    // ---------- with the mouse, in the picture ----------
    int clipHold = -1; ClipKey clipWas; Vector2 clipFrom; // 0..3 corners, 4..7 sides: left, top, right, bottom; 8 all of it
    void GrabClip(Rect view)
    {
        var e = Event.current; int id = GUIUtility.GetControlID("film".GetHashCode(), FocusType.Passive); if (!Frozen || Shaping || !Idle) { clipHold = -1; return; }
        float px = view.width / PW; Rect On(ClipKey k, ClipFile f) { var o = PartOf(k); var s = k.Seen(o.width, o.height, f.Shape); return new Rect(view.x + (o.x + s.x) * px, view.y + (o.y + s.y) * px, s.width * px, s.height * px); }
        var mine = onScreen.Find(x => x.c == chosen); var type = e.GetTypeForControl(id); var spots = new Vector2[0];
        if (mine.c != null)
        {
            var b = On(mine.k, mine.f); spots = new Vector2[] { new(b.x, b.y), new(b.xMax, b.y), new(b.xMax, b.yMax), new(b.x, b.yMax), new(b.x, b.center.y), new(b.center.x, b.y), new(b.xMax, b.center.y), new(b.center.x, b.yMax) };
            for (int i = 0; i < 8; i++) spots[i] = new Vector2(Mathf.Clamp(spots[i].x, view.x + 6, view.xMax - 6), Mathf.Clamp(spots[i].y, view.y + 6, view.yMax - 6));
            if (type == EventType.Repaint)
            {
                Rect v = Rect.MinMaxRect(Mathf.Max(b.x, view.x), Mathf.Max(b.y, view.y), Mathf.Min(b.xMax, view.xMax), Mathf.Min(b.yMax, view.yMax)); var line = new Color(1, 0.85f, 0.2f);
                Block(new Rect(v.x, v.y, v.width, 2), line); Block(new Rect(v.x, v.yMax - 2, v.width, 2), line); Block(new Rect(v.x, v.y, 2, v.height), line); Block(new Rect(v.xMax - 2, v.y, 2, v.height), line);
                for (int i = 0; i < 8; i++) { var s = i < 4 ? new Vector2(12, 12) : i % 2 == 0 ? new Vector2(6, 22) : new Vector2(22, 6); Block(new Rect(spots[i] - s / 2 - Vector2.one, s + Vector2.one * 2), Color.black); Block(new Rect(spots[i] - s / 2, s), i < 4 ? Color.white : line); }
            }
        }
        bool onHim = !Whole && !(mine.c != null && mine.k.behind) && hisPart.Contains((e.mousePosition - view.position) / px); // his part is his
        if (type == EventType.MouseDown && e.button == 0 && view.Contains(e.mousePosition) && !onHim)
        {
            int hit = -1; float best = 12; for (int i = 0; i < spots.Length; i++) { float far = Vector2.Distance(spots[i], e.mousePosition); if (far < best) { best = far; hit = i; } }
            if (hit < 0 && mine.c != null) // anywhere along a side crops
            {
                var b = On(mine.k, mine.f); var m = e.mousePosition; bool high = m.y > b.y && m.y < b.yMax, wide = m.x > b.x && m.x < b.xMax; float near = Mathf.Min(8, Mathf.Min(b.width, b.height) / 4);
                hit = high && Math.Abs(m.x - spots[4].x) < near ? 4 : wide && Math.Abs(m.y - spots[5].y) < near ? 5 : high && Math.Abs(m.x - spots[6].x) < near ? 6 : wide && Math.Abs(m.y - spots[7].y) < near ? 7 : b.Contains(m) ? 8 : -1;
            }
            if (hit < 0) { mine = onScreen.LastOrDefault(x => !x.k.behind && On(x.k, x.f).Contains(e.mousePosition)); if (mine.c != null) hit = 8; else if (chosen is { kind: "video" }) chosen = null; }
            if (hit >= 0) { chosen = mine.c; typed = null; clipHold = hit; clipWas = mine.k.Copy(); clipFrom = e.mousePosition; GUIUtility.hotControl = id; e.Use(); }
        }
        else if (GUIUtility.hotControl == id && type == EventType.MouseDrag && clipHold >= 0 && mine.c != null)
        {
            var d = (e.mousePosition - clipFrom) / px; var k = clipWas.Copy(); double shape = mine.f.Shape; var o = PartOf(clipWas); double w = o.width, h = o.height; var all = clipWas.Whole(w, h, shape); var s = clipWas.Seen(w, h, shape);
            if (clipHold == 8) { k.x += d.x / w; k.y += d.y / h; }
            else if (clipHold < 4) // the corner across stays where it is
            {
                var corner = new Vector2(clipHold is 1 or 2 ? s.xMax : s.x, clipHold >= 2 ? s.yMax : s.y); var still = s.center * 2 - corner; var arm = corner - still;
                k.size = Clamp(clipWas.size * Math.Max(0.02, Vector2.Dot(corner + d - still, arm) / arm.sqrMagnitude), 0.05, 10); double by = k.size / clipWas.size; k.x = (still.x + (clipWas.x * w - still.x) * by) / w; k.y = (still.y + (clipWas.y * h - still.y) * by) / h;
            }
            else if (clipHold == 4) k.l = Clamp(k.l + d.x / all.width, 0, 0.95 - k.r); else if (clipHold == 6) k.r = Clamp(k.r - d.x / all.width, 0, 0.95 - k.l);
            else if (clipHold == 5) k.t = Clamp(k.t + d.y / all.height, 0, 0.95 - k.b); else k.b = Clamp(k.b - d.y / all.height, 0, 0.95 - k.t);
            SetClip(k); e.Use();
        }
        else if (GUIUtility.hotControl == id && type == EventType.MouseUp) { GUIUtility.hotControl = 0; clipHold = -1; typed = null; e.Use(); }
    }
    Rect PartOf(ClipKey k) => Whole ? new Rect(0, 0, PW, PH) : k.behind ? hisPart : filmPart;
    void SetClip(ClipKey k) { string what = k.Write(); if (chosen == null || what == chosen.what) return; if (typed != chosen) { Remember(); typed = chosen; } chosen.what = what; SaveCues(); }

    // ---------- under the timeline ----------
    void AddClip()
    {
        clipsAt = -1e9; var names = ClipNames;
        if (names.Length == 0) { Note("Drag a video from a folder onto the timeline. Or put it into the folder that opens now and press Video again."); try { Directory.CreateDirectory(ClipFolder); if (clip == null) Application.OpenURL("file:///" + ClipFolder.Replace('\\', '/')); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Note("The folder could not be made: " + e.Message); } return; }
        var next = names.FirstOrDefault(n => !cues.list.Any(c => c.kind == "video" && ClipKey.Read(c.what)?.file == n)) ?? names[0]; // the one you have not used yet
        PutClip(next, cursor);
    }
    void CutClip()
    {
        if (chosen is not { kind: "video" } c || ClipKey.Read(c.what) is not { } k || FileOf(k.file) is not { Ok: true } f) return;
        double len = k.Length(f.seconds), at = cursor - c.at; if (at < 0.1 || at > len - 0.1) { Note("Click the video's block where you want the cut, then press Cut here."); return; }
        var second = k.Copy(); second.from = k.from + at; second.to = k.from + len; k.to = k.from + at; var made = new Cue { at = cursor, kind = "video", what = second.Write() };
        Change(() => { c.what = k.Write(); cues.list.Add(made); }); chosen = made; Note("Cut in two. Move or delete each piece by itself.");
    }
    void PlaceClip(string how)
    {
        if (chosen is not { kind: "video" } c || ClipKey.Read(c.what) is not { } k || FileOf(k.file) is not { Ok: true } f) return; double len = k.Length(f.seconds); var o = PartOf(k); double w = o.width, h = o.height;
        if (how == "fit") k.Into(new Rect(0, 0, 1, 1), false, w, h, f.Shape); else if (how == "fill") k.Into(new Rect(0, 0, 1, 1), true, w, h, f.Shape);
        else if (how == "corner") k.Into(set.tall ? new Rect(0.5f, 0.73f, 0.46f, 0.24f) : new Rect(cues.At("stand", c.at) == "right" ? 0.02f : 0.66f, 0.04f, 0.32f, 0.36f), false, w, h, f.Shape); else if (how == "beside") k.Into(set.tall ? new Rect(0.04f, 0.6f, 0.92f, 0.37f) : new Rect(0.03f, 0.08f, 0.54f, 0.84f), false, w, h, f.Shape); else k.behind = !k.behind;
        Change(() =>
        {
            c.what = k.Write(); if (how != "beside" || set.tall || cues.list.Any(x => x.kind == "stand" && x.at >= c.at - 0.01 && x.at < c.at + len)) return; // he makes room, unless you already said where he stands
            string was = cues.At("stand", c.at) ?? "middle"; if (was != "right") { cues.list.Add(new Cue { at = c.at, kind = "stand", what = "right" }); if (c.at + len < voice.Seconds) cues.list.Add(new Cue { at = c.at + len, kind = "stand", what = was }); }
        });
    }
    void RoomForClip() // the voice waits while the film plays. A new recording, like a retake
    {
        if (chosen is not { kind: "video" } c || ClipKey.Read(c.what) is not { } k || FileOf(k.file) is not { Ok: true } f || !Idle || Talking) return;
        if (film is { Done: false }) { Note("Your face is still being read. Try again when it is ready."); return; }
        double len = k.Length(f.seconds), at = c.at; var stay = cues.list.Where(x => x == c || x.kind == "stand" && (Math.Abs(x.at - at) < 0.02 || Math.Abs(x.at - at - len) < 0.02)).ToList(); // where he stands beside it goes with it
        var list = Splice.Lines(cues.list.Except(stay).ToList(), new(), at, at, len, true); list.AddRange(stay); chosen = null;
        Rewrite(at, at, new float[(int)(len * Recorder.RATE)], list.OrderBy(x => x.at).ToList(), null, len);
    }
    void ClipButtons()
    {
        var k = ClipKey.Read(chosen.what); var f = k == null ? null : FileOf(k.file);
        if (f is not { Ok: true }) { GUILayout.Label(f == null ? "This file is not in the clips folder." : f.Done ? f.error : "Being prepared..."); GUILayout.FlexibleSpace(); return; }
        void B(string says, float w, Action does) { if (GUILayout.Button(says, Skin.Small, GUILayout.Width(w))) later = does; }
        B("Cut here", 58, CutClip); B("Fit", 30, () => PlaceClip("fit")); B("Fill", 32, () => PlaceClip("fill")); B("Beside him", 68, () => PlaceClip("beside")); B("Corner", 48, () => PlaceClip("corner")); B(k.behind ? "In front of him" : "Behind him", 84, () => PlaceClip("behind")); GUILayout.FlexibleSpace();
    }
    void ClipRow()
    {
        var k = ClipKey.Read(chosen.what); GUILayout.BeginHorizontal();
        if (k != null && FileOf(k.file) is { Ok: true } f)
        {
            GUILayout.Label($"Sound {k.sound * 100:0}%", GUILayout.Width(80)); double s = Math.Round(GUILayout.HorizontalSlider((float)k.sound, 0, 1, GUILayout.Width(80)), 2); if (Math.Abs(s - k.sound) > 0.009) { k.sound = s; SetClip(k); }
            if (GUILayout.Button("Voice waits for it", Skin.Small, GUILayout.Width(100))) later = RoomForClip;
            if (k.l + k.t + k.r + k.b > 0 && GUILayout.Button("No crop", Skin.Small, GUILayout.Width(52))) { k.l = k.t = k.r = k.b = 0; SetClip(k); }
            if (chosen.at + k.Length(f.seconds) > voice.Seconds + 0.55) GUILayout.Label("Longer than your voice."); // the export ends with the voice
        }
        GUILayout.FlexibleSpace(); if (GUILayout.Button("Open folder", Skin.Small, GUILayout.Width(74))) Application.OpenURL("file:///" + ClipFolder.Replace('\\', '/'));
        GUILayout.EndHorizontal();
    }
}
