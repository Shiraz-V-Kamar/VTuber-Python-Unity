// The whole app: camera -> tracking -> character -> screen and video file. Open Studio.unity and press Play.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;
using static Mapping;

public class Studio : MonoBehaviour
{
    // ---------- settings, kept after a restart ----------
    [Serializable]
    class Settings
    {
        public bool hands = true, signs = true, auto = false, mirror = true;
        public float amount = 1, zoom = 1, strength = 1.2f, delay = 80;
        public string accent = "ff2b40", plain = "3a4a63", camera = "", mic = "", background = "room";
        public bool tall, small = true, react = true, moves = true; // small: the blocky character
        public Gear worn = new();
    }
    Settings set = new();
    void Keep() { if (clip == null) PlayerPrefs.SetString("studio", JsonUtility.ToJson(set)); }

    static readonly Dictionary<char, string> TOGGLES = new() { ['m'] = "mask", ['v'] = "goggles", ['h'] = "hood", ['n'] = "horns", ['o'] = "halo" };
    static readonly Dictionary<char, string> SHOTS = new() { ['q'] = "lightning", ['w'] = "glitch", ['e'] = "burst", ['r'] = "punch" };
    static readonly Dictionary<string, string[]> SIGNS = new() { ["fist"] = new[] { "burst", "punch" }, ["palm"] = new[] { "lightning" }, ["peace"] = new[] { "hearts" } }; // hand sign -> effects

    static readonly Dictionary<string, string> SMALL_SIGNS = new() { ["fist"] = "fire", ["palm"] = "confetti", ["peace"] = "stars" }; // hand sign -> particle effect
    static readonly Dictionary<string, string> REACTS = new() { ["joy"] = "cheer", ["shock"] = "shock", ["rage"] = "angry" }; // your face -> pose
    static readonly Dictionary<string, string> MOOD_PARTICLES = new() { ["joy"] = "stars", ["rage"] = "fire", ["love"] = "hearts", ["sad"] = "rain" };

    readonly Blocky blocky = new();
    Particles particles;
    double reactedAt = double.NegativeInfinity;
    Pen pen;
    RenderTexture canvas, shown, export;
    Material post;
    readonly Vector4[] strips = new Vector4[16];
    readonly Effects effects = new();
    readonly Hands hands = new();
    string mood = "calm", wanted = "calm";
    double wantedAt;
    Mood look = Character.MOODS["calm"]; // blended face, eases from mood to mood
    double horn, ring; // horns and halo grow in and out, 0..1
    readonly Face face = new();
    Reading raw = new(), rest = new(); // last camera reading; what "looking straight" is for this person
    double px, py, pz, pside; // smoothed head
    double swayX, swayY, swayVx, swayVy; // hair spring
    double lastSeen = double.NegativeInfinity;
    bool needRest = true;
    Scores scores = new();

    static double Now => Time.realtimeSinceStartupAsDouble * 1000;

    void Awake()
    {
        Application.runInBackground = true; // keep going when another window is in front
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = 60;
        ReadArgs();
        if (clip == null) JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString("studio", "{}"), set);
        var g = set.worn; g.look = Math.Clamp(g.look, 0, 7); g.outfit = Math.Clamp(g.outfit, 0, 7); g.maskOf = Math.Clamp(g.maskOf, 0, 7);
        pen = new Pen();
        post = new Material(Resources.Load<Shader>("Post")); particles = new Particles();
        try { tracker = new Tracker(Application.streamingAssetsPath); }
        catch (Exception e) { Debug.LogException(e); blocked = "Face tracker did not start: " + e.Message + " Run unity/setup.py first."; }
        OpenCamera(); OpenMic();
    }

    // ---------- drawing ----------
    int W => set.tall ? 1080 : 1920;
    int H => set.tall ? 1920 : 1080;

    void Surfaces()
    {
        if (canvas != null && canvas.width == W && canvas.height == H) return;
        foreach (var old in new[] { canvas, shown, export }) if (old != null) old.Release();
        canvas = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
        shown = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32); export = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32);
    }

    static Color Hex(string s) => ColorUtility.TryParseHtmlString("#" + s, out var c) ? c : Color.gray;

    void Frame(double now, double dt)
    {
        bool seen = now - lastSeen < 500; // face lost: drift back to rest
        double t = now / 1000;
        var s = seen ? scores : new Scores();
        double bx = px, by = py, bz = pz, bs = pside, tau = seen ? 0.06 : 0.4;
        px = Ease(px, seen ? raw.x - rest.x : 0, dt, tau); py = Ease(py, seen ? raw.y - rest.y : 0, dt, tau);
        pz = Ease(pz, seen ? raw.z - rest.z : 0, dt, tau); pside = Ease(pside, seen ? raw.side - rest.side : 0, dt, tau);
        Follow(face, ToFace(s, set.strength), dt);

        if (set.auto) // a new mood must hold a moment, so talking does not flicker it
        {
            string m = ReadMood(s, rest.scores ?? new Scores());
            if (m != wanted) { wanted = m; wantedAt = now; }
            if (wanted != mood && now - wantedAt > (wanted == "calm" ? 900 : 300))
            {
                mood = wanted;
                if (set.small && set.react && REACTS.TryGetValue(mood, out var act) && now - reactedAt > 5000) { blocky.Play(act); reactedAt = now; Say("face plays " + act); }
            }
        }
        look.Follow(Character.MOODS[mood], dt, 0.09);
        var gear = set.worn;
        horn = Ease(horn, gear.horns ? 1 : 0, dt, 0.15); ring = Ease(ring, gear.halo ? 1 : 0, dt, 0.15);

        // Hair lags behind the head, then swings back.
        double st = Math.Min(dt, 1 / 30.0);
        swayVx += -((py - by) * 420 + (pside - bs) * 500 - (pz - bz) * 260) * 9 - (swayX * 90 + swayVx * 9) * st; swayX = Clamp(swayX + swayVx * st, -60, 60);
        swayVy += -(px - bx) * 260 * 9 - (swayY * 90 + swayVy * 9) * st; swayY = Clamp(swayY + swayVy * st, -60, 60);

        if (set.small) { Small(dt, t, seen); return; }

        // Stage units: head centre = 0,0 and 900 units top to bottom at zoom 1.
        Surfaces();
        double punch = effects.Pulse("punch", 0.45), scale = H / 900.0 * set.zoom * (1 + 0.22 * punch * punch);
        double jolt = look.shake * 2.5 + punch * 16 + effects.Pulse("burst", 0.4) * 9, cx = W / 2.0, cy = H * 0.42;
        var box = new Box { w = cx / scale, top = -cy / scale, bottom = (H - cy) / scale };
        effects.Update(dt, mood, set.amount, box);
        Color rgb = Hex(set.accent);
        string bg = set.background;

        pen.Begin(W, H);
        pen.SetTransform(scale, cx + (UnityEngine.Random.value - 0.5) * jolt * scale, cy + (UnityEngine.Random.value - 0.5) * jolt * scale);
        if (bg == "room") effects.Room(pen, box, rgb, t);
        if (mood == "shock") effects.Lines(pen, Clamp(look.wide / 0.3), box, t);
        effects.Draw(pen, false, rgb);
        var (head, body) = Character.Draw(pen, face, look, gear, horn, ring, Clamp(py * 1.1, -0.6, 0.6), Clamp(px, -0.45, 0.45), Clamp(-pz, -0.5, 0.5), Clamp(pside * 12, -2, 2), (swayX, swayY), t, rgb);
        hands.Update(now, dt);
        foreach (var (sign, at) in hands.NewSigns(now)) // read even when switched off, so an old sign cannot fire on switching on
            if (set.signs) { Say("sign " + sign); foreach (var name in SIGNS[sign]) effects.Fire(name, (at.x + head.x, at.y + head.y)); }
        hands.Draw(pen, head, body, Character.Looks[gear.outfit], Character.Looks[gear.look].s[0], rgb, t);
        effects.Draw(pen, true, rgb);
        pen.End(canvas, Clear);
        particles.Draw(canvas, true, scale, cx, cy);
        Finish(t);
    }

    Color Clear => set.background == "green" ? Color.green : set.background == "plain" ? Hex(set.plain) : Color.clear;

    void Small(double dt, double t, bool seen)
    {
        Surfaces();
        hands.Update(Now, dt);
        foreach (var (sign, _) in hands.NewSigns(Now)) if (set.signs) { Say("sign " + sign); particles.Fire(SMALL_SIGNS[sign]); }
        if (set.amount > 0 && MOOD_PARTICLES.TryGetValue(mood, out var fx)) particles.Keep(fx);
        effects.Update(dt, "shock", 0, default); // only the one-shot effects; the soft mood ones do not suit flat art
        blocky.Update(dt, face, mood, Clamp(py * 1.1, -0.6, 0.6), Clamp(px, -0.45, 0.45), Clamp(-pz, -0.5, 0.5), Clamp(pside * 12, -2, 2), hands, seen, set.moves);
        double punch = effects.Pulse("punch", 0.45), zoom = set.zoom * blocky.Zoom, scale = Math.Min(H / 675.0, W / 520.0) * zoom * (1 + 0.22 * punch * punch), jolt = punch * 16 + effects.Pulse("burst", 0.4) * 9;
        double cx = W / 2.0 + (UnityEngine.Random.value - 0.5) * jolt * scale, cy = H / 2.0 - Mapping.Mix(86, 6, Clamp((zoom - 1) / 0.45)) * scale + (UnityEngine.Random.value - 0.5) * jolt * scale; // closer: look at the head
        Color rgb = Hex(set.accent);
        pen.Begin(W, H);
        if (set.background == "room") Blocky.Room(pen, W, H, rgb, t, py);
        pen.SetTransform(scale, cx, cy);
        effects.Draw(pen, false, rgb);
        pen.End(canvas, Clear);
        particles.Draw(canvas, false, scale, cx, cy);
        pen.Begin(W, H); pen.SetTransform(scale, cx, cy);
        blocky.Draw(pen, rgb); effects.Draw(pen, true, rgb);
        pen.End(canvas, Clear, true);
        particles.Draw(canvas, true, scale, cx, cy);
        Finish(t);
    }

    void Finish(double t)
    {

        // Void crackles by itself now and then.
        double crackle = !set.small && mood == "void" && Math.Sin(t * 2.3) + Math.Sin(t * 5.1) > 1.45 ? 0.5 * Math.Min(1, set.amount) : 0;
        post.SetInt("_Count", Effects.Glitch(strips, Math.Max(effects.Pulse("glitch", 0.6), crackle)));
        post.SetInt("_Solid", set.background == "clear" ? 0 : 1);
        post.SetVectorArray("_Strips", strips);
        Graphics.Blit(canvas, shown, post, 0);
    }

    void Puff() { effects.Fire("glitch"); effects.Fire("burst"); } // hides the moment of change

    void Wear(string name)
    {
        var w = set.worn;
        if (name == "horns") w.horns = !w.horns; else if (name == "halo") w.halo = !w.halo;
        else if (name == "goggles") { w.goggles = (w.goggles + 1) % 3; effects.Fire("glitch"); }
        else { Puff(); if (name == "hood") w.hood = !w.hood; else w.mask = !w.mask; }
        Keep();
    }

    void Dress(int i) // a whole look; the horns and halo stay as they are
    {
        set.small = i == 8;
        if (set.small) { set.auto = true; Puff(); Say("look Blocky"); Keep(); return; }
        var l = Character.Looks[i]; var w = set.worn;
        w.look = w.outfit = w.maskOf = i; w.mask = l.mask > 0; w.hood = l.hood > 0; w.goggles = l.goggles;
        Puff(); Say("look " + l.name); Keep();
    }

    // ---------- camera and mic ----------
    Tracker tracker;
    WebCamTexture webcam;
    AudioClip mic;
    string micName;
    int micRead;
    Color32[] pixels;
    string blocked = "";

    void OpenCamera()
    {
        if (clip != null) { OpenClip(); return; }
        if (webcam != null) { webcam.Stop(); Destroy(webcam); webcam = null; }
        var names = WebCamTexture.devices.Select(d => d.name).ToArray();
        if (names.Length == 0) { blocked = "No camera found. Plug one in, then restart."; return; }
        webcam = new WebCamTexture(names.Contains(set.camera) ? set.camera : names[0], 1280, 720, 30);
        webcam.Play();
        needRest = true;
    }

    void OpenMic()
    {
        if (clip != null) { if (beep) { mic = AudioClip.Create("beep", Recorder.RATE, 1, Recorder.RATE, false); mic.SetData(Enumerable.Range(0, Recorder.RATE).Select(i => i < 4800 ? Mathf.Sin(i * 0.13f) * 0.5f : 0).ToArray(), 0); } return; }
        if (micName != null) Microphone.End(micName);
        mic = null; micName = null;
        if (Microphone.devices.Length == 0) return; // records without sound; the panel says so
        micName = Microphone.devices.Contains(set.mic) ? set.mic : Microphone.devices[0];
        mic = Microphone.Start(micName, true, 5, Recorder.RATE);
        micRead = 0;
    }

    int MicAt => clip != null ? (int)(Now / 1000 * Recorder.RATE % mic.samples) : Microphone.GetPosition(micName);

    float level;
    float[] heard = new float[Recorder.RATE];
    void Listen()
    {
        if (mic == null) return;
        int at = MicAt, n = (at - micRead + mic.samples) % mic.samples;
        if (n == 0) return;
        if (mic.channels != 1) { mic = null; return; }
        if (heard.Length < n) heard = new float[n];
        var buf = new float[n];
        mic.GetData(buf, micRead); // wraps around by itself
        micRead = at;
        level = Mathf.Max(level * 0.9f, buf.Max(v => Mathf.Abs(v)));
        recorder?.Sound(buf, n);
    }

    void Track(double now)
    {
        if (tracker == null) return;
        var r = tracker.Take();
        if (r?.scores != null)
        {
            raw = r; scores = r.scores; lastSeen = now; seenCount++;
            if (r.hands != null) hands.See(r.hands, now);
            if (needRest) { rest = r; needRest = false; }
        }
        if (tracker.Busy) return;
        if (player != null) { ReadClip(now); return; }
        if (webcam == null || !webcam.didUpdateThisFrame || webcam.width < 64) return;
        if (pixels == null || pixels.Length != webcam.width * webcam.height) pixels = new Color32[webcam.width * webcam.height];
        webcam.GetPixels32(pixels);
        tracker.Send(pixels, webcam.width, webcam.height, now, set.hands);
    }

    // ---------- recording ----------
    Recorder recorder;
    Task<string> saving;
    double startedAt;
    int waiting; // pictures on their way from the graphics card
    static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Avatar");

    void ToggleRecord()
    {
        if (saving != null) return;
        if (recorder != null)
        {
            AsyncGPUReadback.WaitAllRequests();
            saving = recorder.Stop(set.delay); recorder = null;
            return;
        }
        try { recorder = new Recorder(outFolder ?? Folder, W, H, set.background == "clear", mic != null); }
        catch (System.ComponentModel.Win32Exception) { Note("ffmpeg is missing. Install it (winget install Gyan.FFmpeg), then restart."); return; }
        if (mic != null) micRead = MicAt;
        startedAt = Now;
    }

    void Capture(double now)
    {
        if (recorder == null) return;
        // Every file frame has its own time slot. A late picture fills the slots it missed, so voice and lips stay together.
        int due = (int)Math.Round((now - startedAt) / 1000 * Recorder.FPS) + 1, times = due - recorder.Asked;
        if (times <= 0) return;
        recorder.Asked = due;
        Graphics.Blit(shown, export, post, 1);
        var to = recorder; waiting++;
        AsyncGPUReadback.Request(export, 0, TextureFormat.RGBA32, r => { waiting--; if (r.hasError) Note("A frame was lost."); else to.Frame(r.GetData<byte>(), times); });
    }

    // ---------- main loop ----------
    double last, next, drawMs = 33;
    void Update()
    {
        double now = Now;
        Track(now); Listen();
        if (saving is { IsCompleted: true })
        {
            if (saving.IsFaulted) { Debug.LogException(saving.Exception); Note(saving.Exception.InnerException.Message); } else { Note("Saved " + saving.Result); Say("saved " + saving.Result); }
            saving = null;
        }
        Script(now);
        if (now < next - 4) return; // draw 30 times a second: every drawn picture is one video frame
        next = Math.Max(next + 1000.0 / Recorder.FPS, now - 1000.0 / Recorder.FPS);
        double dt = Math.Min((now - last) / 1000, 0.1);
        if (last > 0) { drawMs = Ease(drawMs, now - last, dt, 2); if (recorder != null) worst = Math.Max(worst, now - last); }
        last = now;
        Frame(now, dt); Capture(now); drawn++;
    }

    void OnDestroy()
    {
        if (recorder != null) { AsyncGPUReadback.WaitAllRequests(); recorder.Stop(set.delay).Wait(20000); } // closing mid-take still saves it
        saving?.Wait(20000);
        tracker?.Dispose(); pen?.Dispose();
        if (webcam != null) webcam.Stop();
    }

    // ---------- panel ----------
    // ponytail: Unity's plain built-in controls. Move to UI Toolkit if the panel ever needs to be pretty.
    string note = "";
    double noteUntil;
    void Note(string text) { note = text; noteUntil = Now + 8000; }
    Vector2 scroll;
    static Texture2D dark;

    string Status()
    {
        double now = Now;
        if (blocked != "") return blocked;
        if (saving != null) return "Saving the video...";
        if (now < noteUntil) return note;
        bool seen = now - lastSeen < 500;
        string slow = drawMs > 40 ? $" Slow: {1000 / drawMs:0} fps. Close other apps." : "";
        if (recorder != null) { int t = (int)((now - startedAt) / 1000); return $"Recording {t / 60}:{t % 60:00}" + (seen ? "" : ". No face in view.") + slow; }
        return (seen ? "Tracking your face. Ready." : "No face in view. Look at the camera.") + (mic == null ? " No mic: video will have no sound." : "") + slow;
    }

    void OnGUI()
    {
        if (Event.current.type == EventType.KeyDown && Event.current.character != 0 && !Event.current.control && !Event.current.alt) { Key(char.ToLowerInvariant(Event.current.character)); Event.current.Use(); }
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode >= KeyCode.F1 && Event.current.keyCode <= KeyCode.F9) { Dress(Event.current.keyCode - KeyCode.F1); Event.current.Use(); }
        float k = Math.Max(1, Screen.height / 900f), w = Screen.width / k, h = Screen.height / k;
        GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
        if (dark == null) { dark = new Texture2D(1, 1); dark.SetPixel(0, 0, new Color(0.125f, 0.133f, 0.157f)); dark.Apply(); }
        GUI.DrawTexture(new Rect(0, 0, w, h), dark);
        const float PANEL = 310;
        if (shown != null)
        {
            float vw = w - PANEL - 32, vh = h - 32, fit = Math.Min(vw / W, vh / H), dw = W * fit, dh = H * fit;
            GUI.DrawTextureWithTexCoords(new Rect(16 + (vw - dw) / 2, 16 + (vh - dh) / 2, dw, dh), shown, set.mirror ? new Rect(1, 0, -1, 1) : new Rect(0, 0, 1, 1), set.background == "clear");
        }
        GUILayout.BeginArea(new Rect(w - PANEL, 12, PANEL - 12, h - 24));
        bool busy = recorder != null || saving != null;
        GUI.enabled = saving == null && blocked == "";
        GUI.backgroundColor = new Color(1, 0.3f, 0.3f);
        if (GUILayout.Button(recorder != null ? "Stop" : "Record", GUILayout.Height(44))) ToggleRecord();
        GUI.backgroundColor = Color.white; GUI.enabled = true;
        GUILayout.Label(Status(), GUILayout.Height(40));
        scroll = GUILayout.BeginScrollView(scroll);
        Texture cam = webcam != null ? webcam : player != null ? player.targetTexture : null;
        if (cam != null) { var r = GUILayoutUtility.GetRect(100, 160); GUI.DrawTextureWithTexCoords(new Rect(r.x, r.y, Math.Min(r.width, 284), 160), cam, new Rect(1, 0, -1, 1)); }
        GUILayout.HorizontalSlider(level, 0, 1);
        GUI.changed = false;

        GUILayout.Label("Mood");
        int m = Array.IndexOf(Character.MOOD_NAMES, mood), pick = GUILayout.SelectionGrid(m, Character.MOOD_NAMES.Select((x, i) => $"{Cap(x)}  {i + 1}").ToArray(), 2);
        if (pick != m) Key((char)('1' + pick));
        var worn = set.worn; var names = Character.Looks.Take(8).Select(l => l.name).ToArray();
        if (GUILayout.Toggle(set.small, "Blocky you  F9", "Button") && !set.small) Dress(8);
        if (set.small)
        {
            GUILayout.Label("Poses (press the key)");
            int hit = GUILayout.SelectionGrid(-1, Blocky.POSES.Select(p => $"{Cap(p.name)}  {char.ToUpper(p.key)}").ToArray(), 4);
            if (hit >= 0) Act(Blocky.POSES[hit].name);
            set.react = GUILayout.Toggle(set.react, " Big smile, shock or anger plays a pose");
            set.moves = GUILayout.Toggle(set.moves, " Camera moves in on poses");
        }
        GUILayout.Label("Character (F1 to F8, T = next)");
        int whole = set.small ? -1 : worn.look == worn.outfit && worn.look == worn.maskOf ? worn.look : -1, to = GUILayout.SelectionGrid(whole, names.Select((x, i) => $"{x}  F{i + 1}").ToArray(), 2);
        if (to != whole && to >= 0) Dress(to);
        if (!set.small) GUILayout.Label("Switch on and off");
        string[] glasses = { "off", "up", "down" };
        if (!set.small) {
        GUILayout.BeginHorizontal(); foreach (var (key, name) in TOGGLES.Take(3)) Switch(key, name); GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal(); foreach (var (key, name) in TOGGLES.Skip(3)) Switch(key, name); GUILayout.EndHorizontal();
        void Switch(char key, string name) { bool on = Worn(name); if (GUILayout.Toggle(on, $"{Cap(name)}{(name == "goggles" ? " " + glasses[worn.goggles] : "")} {char.ToUpper(key)}", "Button") != on) Wear(name); }
        Mix("Mix: head from", ref worn.look); Mix("Mix: mask from", ref worn.maskOf); Mix("Mix: outfit from", ref worn.outfit); }
        void Mix(string label, ref int part) { GUILayout.Label($"{label} {names[part]}"); int p = GUILayout.SelectionGrid(part, Digits, 8); if (p != part) { part = p; Puff(); Keep(); } }
        GUILayout.Label("Effects");
        GUILayout.BeginHorizontal(); foreach (var (key, name) in SHOTS) if (GUILayout.Button($"{Cap(name)} {char.ToUpper(key)}")) effects.Fire(name); GUILayout.EndHorizontal();
        int fired = GUILayout.SelectionGrid(-1, particles.Names.Select(p => $"{Cap(p.name)}  {char.ToUpper(p.key)}").ToArray(), 3);
        if (fired >= 0) particles.Fire(particles.Names[fired].name);
        set.hands = GUILayout.Toggle(set.hands, " Move hands and arms (G)");
        set.signs = GUILayout.Toggle(set.signs, " Hand signs set off effects (F)");
        GUILayout.Label("Hold your hand up: fist, open palm or peace sign");
        set.auto = GUILayout.Toggle(set.auto, " Pick mood from my face");
        if (GUILayout.Button("Set my resting pose (C)")) needRest = true;
        set.mirror = GUILayout.Toggle(set.mirror, " Mirror my view (not the video)");
        set.amount = Slide("Mood effects amount", set.amount, 0, 2);
        set.zoom = Slide("Zoom", set.zoom, 0.6f, 2);
        set.strength = Slide("Expression strength", set.strength, 0.5f, 2);
        set.delay = Slide("Voice delay, ms", set.delay, 0, 300, "0");
        set.accent = Swatch("Glow color", set.accent);
        GUI.enabled = !busy;
        GUILayout.Label("Shape");
        set.tall = GUILayout.SelectionGrid(set.tall ? 1 : 0, new[] { "Wide 16:9", "Tall 9:16" }, 2) == 1;
        GUILayout.Label("Background");
        string[] kinds = { "room", "green", "plain", "clear" };
        set.background = kinds[GUILayout.SelectionGrid(Math.Max(0, Array.IndexOf(kinds, set.background)), new[] { "Dark room", "Green screen", "Plain color", "See-through" }, 2)];
        if (set.background == "plain") set.plain = Swatch("Plain color", set.plain);
        if (GUI.changed) Keep();
        if (clip == null)
        {
            foreach (var d in Pick("Camera", WebCamTexture.devices.Select(x => x.name).ToArray(), webcam != null ? webcam.deviceName : "")) { set.camera = d; Keep(); blocked = ""; OpenCamera(); }
            foreach (var d in Pick("Microphone", Microphone.devices, micName ?? "")) { set.mic = d; Keep(); OpenMic(); }
        }
        if (GUILayout.Button("Open video folder")) { Directory.CreateDirectory(Folder); Application.OpenURL("file:///" + Folder.Replace('\\', '/')); }
        GUI.enabled = true;
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    static readonly string[] Digits = Enumerable.Range(1, 8).Select(i => i.ToString()).ToArray();
    static string Cap(string s) => char.ToUpper(s[0]) + s.Substring(1);
    bool Worn(string n) => n == "hood" ? set.worn.hood : n == "horns" ? set.worn.horns : n == "halo" ? set.worn.halo : n == "goggles" ? set.worn.goggles > 0 : set.worn.mask;
    static float Slide(string label, float v, float lo, float hi, string f = "0.00") { GUILayout.Label($"{label}: {v.ToString(f)}"); return GUILayout.HorizontalSlider(v, lo, hi); }
    static IEnumerable<string> Pick(string label, string[] names, string now)
    {
        GUILayout.Label(label);
        int at = Array.IndexOf(names, now), to = GUILayout.SelectionGrid(at, names, 1);
        if (to != at && to >= 0) yield return names[to];
    }
    static string Swatch(string label, string hex)
    {
        var c = Hex(hex);
        GUILayout.Label($"{label}: #{hex}");
        var r = GUILayoutUtility.GetRect(100, 8); var was = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = was;
        c.r = GUILayout.HorizontalSlider(c.r, 0, 1); c.g = GUILayout.HorizontalSlider(c.g, 0, 1); c.b = GUILayout.HorizontalSlider(c.b, 0, 1);
        return ColorUtility.ToHtmlStringRGB(c).ToLowerInvariant();
    }

    void Act(string name) { blocky.Play(name); reactedAt = Now; Say("pose " + name); } // asked for by hand: the face may not replace it for a while

    void Key(char key)
    {
        if (key == 'c') needRest = true;
        else if (key == 't') Dress((set.worn.look + 1) % 8);
        else if (key == 'g') { set.hands = !set.hands; Keep(); }
        else if (key == 'f') { set.signs = !set.signs; Keep(); }
        else if (TOGGLES.TryGetValue(key, out var thing)) { if (!set.small) Wear(thing); }
        else if (SHOTS.TryGetValue(key, out var shot)) effects.Fire(shot);
        else if (set.small && Array.Find(Blocky.POSES, p => p.key == key).name is { } act) Act(act);
        else if (particles.Names.Find(p => p.key == key).name is { } fx) particles.Fire(fx);
        else if (key >= '1' && key <= '8') { set.auto = false; mood = Character.MOOD_NAMES[key - '1']; Keep(); } // by hand: stop following the face
    }

    // ---------- test runs: Avatar.exe -clip face.mp4 -out folder -do "1:4 3:rec 8:rec 9:shot 10:quit" ----------
    // A clip stands in for the camera, no mic is opened and no settings are saved. -beep adds a test tone, -zoom/-bg/-look set the start.
    string clip, outFolder;
    bool beep;
    readonly Queue<(double at, string what)> todo = new();
    VideoPlayer player;
    Texture2D reader;
    long lastFrame = -1;
    double beganAt, worst;
    int seenCount, drawn;

    void ReadArgs()
    {
        var a = Environment.GetCommandLineArgs();
        string Arg(string n) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        clip = Arg("-clip"); outFolder = Arg("-out"); beep = a.Contains("-beep");
        if (clip == null) return;
        if (Arg("-zoom") is { } z) set.zoom = float.Parse(z, CultureInfo.InvariantCulture);
        if (Arg("-bg") is { } b) set.background = b;
        if (Arg("-look") is { } o) { int i = int.Parse(o) - 1; set.small = i == 8; set.auto = set.small; i = Math.Min(i, 7); set.worn.look = set.worn.outfit = set.worn.maskOf = i; var l = Character.Looks[i]; set.worn.mask = l.mask > 0; set.worn.hood = l.hood > 0; set.worn.goggles = l.goggles; }
        set.tall = a.Contains("-tall");
        foreach (var x in (Arg("-do") ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)) { var p = x.Split(':'); todo.Enqueue((double.Parse(p[0], CultureInfo.InvariantCulture), p[1])); }
    }

    void Say(string text) { if (clip != null) Debug.Log($"[studio] {(Now - beganAt) / 1000:0.0}s {text}"); }

    void OpenClip()
    {
        player = gameObject.AddComponent<VideoPlayer>();
        player.source = VideoSource.Url; player.url = clip; player.isLooping = true; player.audioOutputMode = VideoAudioOutputMode.None;
        player.renderMode = VideoRenderMode.RenderTexture; player.targetTexture = new RenderTexture(1280, 720, 0); player.aspectRatio = VideoAspectRatio.FitInside;
        player.Play();
    }

    void ReadClip(double now)
    {
        if (player.frame < 1 || player.frame == lastFrame) return;
        lastFrame = player.frame;
        if (beganAt == 0) beganAt = now;
        var t = player.targetTexture;
        reader ??= new Texture2D(t.width, t.height, TextureFormat.RGBA32, false);
        RenderTexture.active = t; reader.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); RenderTexture.active = null;
        pixels = reader.GetPixels32();
        tracker.Send(pixels, t.width, t.height, now, set.hands);
    }

    void Script(double now)
    {
        while (beganAt > 0 && todo.Count > 0 && (now - beganAt) / 1000 >= todo.Peek().at)
        {
            string what = todo.Dequeue().what;
            if (what == "rec") { if (recorder != null) Say($"stop: {recorder.Asked} frames, worst gap {worst:0} ms, {1000 / drawMs:0.0} fps, tracker {tracker?.Ms:0} ms"); worst = 0; ToggleRecord(); }
            else if (what == "shot") Shot($"shot_{drawn}");
            else if (what == "ui") ScreenCapture.CaptureScreenshot(Path.Combine(outFolder, "ui.png"));
            else if (what == "quit") { Say($"faces read {seenCount}, drawn {drawn}"); Application.Quit(); }
            else if (what[0] == 'F') Dress(what[1] - '1');
            else Key(what[0]);
        }
    }

    void Shot(string name)
    {
        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        RenderTexture.active = shown; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(outFolder, name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
    }
}
