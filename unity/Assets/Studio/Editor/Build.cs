// Menu "Studio": make the scene, run the checks, build Avatar.exe. From a terminal: Unity -batchmode -quit -executeMethod Build.App
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Build
{
    const string SCENE = "Assets/Studio/Studio.unity";

    public static void Setup()
    {
        PlayerSettings.productName = "Avatar"; PlayerSettings.companyName = "Studio";
        PlayerSettings.colorSpace = ColorSpace.Gamma; // same color math as the browser canvas
        PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true;
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 1500; PlayerSettings.defaultScreenHeight = 860;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
        if (!File.Exists(SCENE))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            new GameObject("Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>().cullingMask = 0;
            new GameObject("Studio", typeof(Studio));
            EditorSceneManager.SaveScene(scene, SCENE);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SCENE, true) };
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Studio/Build Avatar.exe")]
    public static void App()
    {
        Setup(); Check();
        var r = BuildPipeline.BuildPlayer(new[] { SCENE }, "Builds/Avatar.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (r.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Build failed");
        Debug.Log("[studio] built " + Path.GetFullPath("Builds/Avatar.exe"));
    }

    static void Assert(bool ok, string what) { if (!ok) throw new Exception("Check failed: " + what); }

    [MenuItem("Studio/Run checks")]
    public static void Check()
    {
        Scores S(params (string k, double v)[] x) { var s = new Scores(); foreach (var (k, v) in x) s[k] = (float)v; return s; }
        var none = new Scores();
        Assert(Mapping.Gaze(S(("eyeLookOutLeft", 1), ("eyeLookInRight", 1))).yaw > 0, "own left is positive");
        Assert(Mapping.Gaze(S(("eyeLookUpLeft", 1), ("eyeLookUpRight", 1))).pitch < 0, "up is negative");
        Assert(Math.Abs(Mapping.Ease(Mapping.Ease(0, 1, 1 / 60.0, 0.05), 1, 1 / 60.0, 0.05) - Mapping.Ease(0, 1, 1 / 30.0, 0.05)) < 1e-9, "same smoothing at 30 and 60 fps");
        var wink = Mapping.ToFace(S(("eyeBlinkLeft", 0.7), ("eyeBlinkRight", 0.1)));
        Assert(wink.blinkL == 1 && wink.blinkR == 0, "a wink stays on its own side");
        Assert(Mapping.ReadMood(none, none) == "calm", "calm");
        Assert(Mapping.ReadMood(S(("mouthSmileLeft", 0.8), ("mouthSmileRight", 0.8), ("jawOpen", 0.6)), none) == "joy", "joy");
        Assert(Mapping.ReadMood(S(("jawOpen", 0.6), ("browInnerUp", 0.7)), none) == "shock", "shock");
        var brow = S(("browDownLeft", 0.7), ("browDownRight", 0.7));
        Assert(Mapping.ReadMood(brow, none) == "rage" && Mapping.ReadMood(brow, S(("browDownLeft", 0.6), ("browDownRight", 0.6))) == "calm", "rage only against the resting face");

        // A 1000x1000 picture: face centred at 500,400 and 300 px tall = 1 unit per pixel
        var marks = new Dictionary<int, V> { [10] = (500, 250), [152] = (500, 550), [234] = (400, 400), [454] = (600, 400) };
        var frame = Hands.FaceFrame(i => marks[i]);
        Assert(Math.Abs(frame.unit - 1) < 1e-9, "unit");
        P3[] Hand(double x, double y) => Hands.Place(Enumerable.Range(0, 21).Select(i => new P3(x + i % 4 * 10, y - i * 2)).ToArray(), frame);
        P3[] far = Hand(950, 400), L = Hand(800, 700), R = Hand(200, 700);
        Assert(far[0].x > 200 && far[0].x < 450, "far hands are pulled in");
        List<FoundHand> One(P3[] p, bool left, string sign = null) => new() { new FoundHand { left = left, points = p, sign = sign } };
        var hands = new Hands();
        hands.See(One(R, true).Concat(One(L, true)).ToList(), 0);
        Assert(hands.left.goal == L && hands.right.goal == R, "two hands with one label");
        var one = new Hands(); one.See(One(L, false), 0);
        Assert(one.left.goal != null && one.right.goal == null, "a hand far on one side belongs there");
        var win = Hands.Window(default, (640, 200, 3), 1280, 720);
        Assert(win.x >= 0 && win.x + win.side <= 1280 && win.y == (720 - win.side) / 2 && Hands.Window(win, (650, 205, 3), 1280, 720) == win, "window");
        for (int i = 0; i < 9; i++) hands.Update(i * 33, 0.033);
        Assert(hands.left.up > 0.9, "arm comes up");
        for (int i = 0; i < 60; i++) hands.Update(1000 + i * 33, 0.033);
        Assert(hands.left.up < 0.01, "arm drops");
        // A held sign fires once, survives a dropped frame, and fires again only after a rest
        var h2 = new Hands(); var fired = new List<string>();
        void Show(string sign, int from, int to) { for (int t = from; t < to; t += 66) { h2.See(One(L, true, sign), t); fired.AddRange(h2.NewSigns(t).Select(m => m.sign)); } }
        Show("fist", 0, 200); Assert(fired.Count == 0, "too short");
        Show("fist", 200, 1500); Show(null, 1500, 1560); Show("fist", 1566, 2500); Assert(string.Join(",", fired) == "fist", "once");
        Show(null, 2500, 3300); Show("fist", 3300, 4000); Show("peace", 4000, 4600); Assert(string.Join(",", fired) == "fist,fist,peace", "again after a rest");
        // Speech: the shape that is on at a time
        var v = new Voice { samples = new float[Recorder.RATE * 2], cues = Voice.Parse("0.00\tX\r\n0.50\tD\r\n1.00\tA\r\n1.50\tF\r\n") };
        double Open(double t) { var f = new Face(); v.Speak(t, f); return f.open; }
        Assert(Open(0.2) == 0 && Open(0.5) > 0.9 && Open(0.99) > 0.9 && Open(1.2) == 0 && Open(1.7) > 0.1 && Open(5) == 0, "mouth follows the voice");

        var (_, pw, ph, px) = Pictures.Read("x", System.Text.Encoding.ASCII.GetBytes("P7\nWIDTH 2\nHEIGHT 1\nDEPTH 4\nMAXVAL 255\nTUPLTYPE RGB_ALPHA\nENDHDR\nabcdefgh"));
        Assert(pw == 2 && ph == 1 && px[0] == 'a' && px[7] == 'h', "picture pixels");

        // Gestures: words become poses, longer sayings win, not too many, every pose exists
        string Plan(string text, double each, double gap) => string.Join(",", Gestures.Plan(text.Split(' ').Select((w, i) => (1 + i * each, w)).ToList(), new(), gap).Select(p => p.pose));
        Assert(Plan("hello i made a mistake", 1, 3) == "wave,facepalm" && Plan("i have no idea", 1, 3) == "shrug" && Plan("i have an idea", 1, 3) == "idea", "words to poses");
        Assert(Plan("you three", 0.2, 3) == "three" && Plan("maybe think you", 1, 3) == "think" && Plan("love love love", 2, 1) == "blush" && Plan("first second", 2, 7) == "one,two", "gesture spacing");
        Assert(Gestures.Words("2 [Debug] ##word[0.07-0.10]: <s>\n2 [Debug] ##word[2.10-2.30]: will(2)\n1 [Debug] ##word[0.10-0.30]: don't\n") is { Count: 2 } heard && heard[0].word == "don't" && heard[1] == (2.1, "will"), "heard words");
        Assert(Gestures.Spans(v.cues, 2) is { Count: 1 } sp && sp[0] == (0.5, 2), "phrases");
        foreach (var r in Gestures.RULES) Assert(r.pose == "look" || Blocky.POSES.Any(p => p.name == r.pose), "gesture pose " + r.pose);

        // Timeline: text and back, a typing mistake is kept, and all that is filled in exists
        var line = Timeline.Parse("1:02.5 does code\n0:01.00 mood joy\nhello there\n12 bubble Two words: yes\n");
        Assert(line.Write() == "0:01.00 mood joy\n0:12.00 bubble Two words: yes\n1:02.50 does code\nhello there\n" && Timeline.Parse(line.Write()).Write() == line.Write(), "timeline text");
        var said = "so then my idea was good and my idea grew".Split(' ').Select((w, i) => (1.0 + i, w)).ToList();
        Assert(Timeline.Parse("```\n@\"My idea\" pose Idea\n@\"was good\" mood joy\n@\u201cmy idea\u201d effect stars\n@\"ideas grew\" bubble Big\n@\"nowhere\" pose wave\n```", said).Write() == "0:02.95 pose idea\n0:04.95 mood joy\n0:07.95 effect stars\n0:09.95 bubble Big\n@\"nowhere\" pose wave\n", "timeline by words");
        var ring = Enumerable.Range(0, 100 * 100).SelectMany(i => { byte c = (byte)(Math.Abs(Math.Sqrt(Math.Pow(i % 100 - 50, 2) + Math.Pow(i / 100 - 50, 2)) - 30) < 2 ? 0 : 255); return new[] { c, c, c, (byte)255 }; }).ToArray();
        Assert(Drawings.Crop(ring, 100, 100) is { w: > 66 and < 76, h: > 66 and < 76 }, "empty space is cut off");
        var round = new Drawing(Drawings.Trace(ring, 100, 100)); double around = 2 * Math.PI * 30 * 1.56; // one ring, as long as it should be
        Assert(round.lines.Length == 1 && round.long_ > around * 0.93 && round.long_ < around * 1.1, $"a ring is traced: {round.lines.Length} lines, {round.long_:0} of {around:0}");
        Assert(Drawings.Read("0,0 100,100 / #ff0000 0,0 50,0 50,50") is { lines: { Length: 2 } } two && two.lines[1].Length == 4 && two.fills[0] == null && two.fills[1] == Color.red && Drawings.Read("hello") == null, "a drawing from text");
        string guide = Resources.Load<TextAsset>("AI Guide").text; // the guide names everything there is
        foreach (var n in Scenes.NAMES.Concat(Moments.ALL.Select(m => m.name).Where(m => m != "shout")).Concat(Moments.SHOUTS).Concat(Moments.SEALS).Concat(Character.MOOD_NAMES).Concat(Timeline.DOES).Concat(Blocky.IDEAS.Select(d => "draw " + d.name)).Concat(Timeline.WEAR).Concat(Timeline.STAND).Concat(Blocky.POSES.Select(p => p.name)).Concat(Resources.LoadAll<ParticleSystem>("Effects").Select(p => p.name.Substring(2))).Concat(Cards.KEYS.Select(k => k.name).Where(k => k != "bubble")).Concat(Sounds.KEYS.Select(k => k.name)))
            Assert(guide.Contains("`" + n + "`"), "the AI guide misses " + n);
        Assert(Moments.Known("shout wow") && Moments.Word("shout wow") == "WOW" && !Moments.Known("shout") && !Moments.Known("shout ") && !Moments.Known("shout one that is too long") && Moments.Known("cut in"), "anime moments");
        Assert(line.At("mood", 0.5) == null && line.At("mood", 30) == "joy" && line.At("does", 62.5) == "code", "timeline at a time");
        Assert(Timeline.Clock(59.999) == "1:00.00", "timeline clock");
        var filled = Timeline.Fill("i was coding and coding was amazing now i am sad".Split(' ').Select((w, i) => (1.0 + i, w)).ToList(), new(), 2.5, 60);
        Assert(string.Join(",", filled.list.Where(c => c.kind != "pose").Select(c => $"{c.kind} {c.what}")) == "does code,mood joy,mood sad,does nothing,mood calm", "timeline filled in: " + filled.Write());
        foreach (var c in filled.list) Assert(c.kind == "mood" ? Character.MOODS.ContainsKey(c.what) : c.kind == "does" ? Timeline.DOES.Contains(c.what) : Blocky.POSES.Any(p => p.name == c.what), "timeline name " + c.what);
        foreach (var d in Blocky.DOINGS) Assert(Timeline.DOES.Contains(d.name), "timeline misses " + d.name);

        foreach (var n in Blocky.NINJA) Assert(Blocky.POSES.Any(p => p.name == n), "ninja " + n);
        foreach (var n in Blocky.PROPS) Assert(n is "desk" or "typing" || Blocky.POSES.Any(p => p.name == n), "prop " + n);

        // Sounds: all there, loud enough, no clipping. Words: cut at spaces only.
        var noises = Sounds.Built();
        foreach (var (name, s) in noises) { float peak = s.Max(x => Math.Abs(x)); Assert(peak > 0.5f && peak <= 0.81f && Math.Abs(s[^1]) < 0.05f, "sound " + name); }
        foreach (var n in Sounds.KEYS.Select(k => k.name).Concat(Sounds.FOR.Values)) Assert(noises.ContainsKey(n), "no sound " + n);
        foreach (var n in Sounds.FOR.Keys) Assert(Blocky.PROPS.Contains(n) || Blocky.POSES.Any(p => p.name == n) || Resources.LoadAll<ParticleSystem>("Effects").Any(p => p.name.EndsWith(" " + n)) || "lightning glitch burst punch".Contains(n) || n == "clan" || Moments.ALL.Any(m => m.name == n), "sound for nothing: " + n);
        Assert(string.Join("|", Cards.Wrap("one two  three extraordinarily", 8, t => t.Length)) == "one two|three|extraord|inarily", "wrap");

        // The blocky one: hand shapes, and keys that do not clash
        P3[] fist = Fake(1); foreach (int k in new[] { 8, 12, 16, 20 }) fist[k] = fist[k - 3];
        fist[4] = fist[5]; P3[] thumb = (P3[])fist.Clone(); thumb[4] = new P3(fist[5].x + 90, fist[5].y);
        Assert(Blocky.Kind(Fake(1)) == "open" && Blocky.Kind(fist) == "fist" && Blocky.Kind(thumb) == "thumb", "hand shapes");
        var effects = Resources.LoadAll<ParticleSystem>("Effects").Select(p => p.name.Substring(2)).ToArray();
        foreach (var p in Blocky.POSES) foreach (var fx in p.pose.fx) Assert(effects.Contains(fx), "effect " + fx);
        P3[] peace = Fake(1); foreach (int k in new[] { 16, 20 }) peace[k] = peace[k - 3];
        Assert(Blocky.Kind(peace) == "peace", "peace");
        var keys = "ctgfmvhnoqwer12345678" + string.Concat(Studio.PRESENT.Select(p => p.key)) + string.Concat(Cards.KEYS.Select(p => p.key)) + string.Concat(Sounds.KEYS.Select(p => p.key)) + string.Concat(Blocky.POSES.Select(p => p.key)) + string.Concat(Resources.LoadAll<ParticleSystem>("Effects").Select(p => p.name[0]));
        Assert(keys.Distinct().Count() == keys.Length, "one job per key: " + keys);
        var walker = new Blocky(); // there and back: every stop is reached, and the door is gone in the end
        foreach (var (place, side) in new[] { (Blocky.Spot.Peek, 1), (Blocky.Spot.Hide, 1), (Blocky.Spot.Peek, -1), (Blocky.Spot.Stage, -1) })
        {
            walker.Place = place; for (int i = 0; i < 120; i++) walker.Travel(1 / 30.0, side);
            if (!walker.Settled || walker.DoorSide != side || place == Blocky.Spot.Stage && walker.Door > 0 || walker.Seen == (place == Blocky.Spot.Hide)) throw new Exception("Check failed: door " + place + " " + side);
        }
        var shy = new Blocky { Social = true, Lasts = 25 }; var quiet = new Hands(); // drained by talking, full again after hiding
        void Live(double open, double sec) { for (int i = 0; i < sec * 30; i++) shy.Update(1 / 30.0, new Face { open = open }, "calm", 0, 0, 0, 0, quiet, true, false); }
        Live(0.5, 26); bool empty = shy.Drained && shy.Energy < 0.03; shy.Place = Blocky.Spot.Hide; Live(0, 3); bool still = shy.Drained; Live(0, 6);
        if (!empty || !still || shy.Drained || shy.Energy < 0.99) throw new Exception($"Check failed: battery {empty} {still} {shy.Energy}");
        // Videos: both kinds come out whole, as long as the pictures, also when the microphone stopped early; a second take never replaces the first
        string spot = Path.Combine(Path.GetTempPath(), "avatar_check_" + Guid.NewGuid().ToString("N"));
        try
        {
            var takes = new[] { false, true, false }.Select(clear => new Recorder(spot, 64, 64, clear, true)).ToArray(); var grey = new Unity.Collections.NativeArray<byte>(64 * 64 * 4, Unity.Collections.Allocator.Temp);
            for (int i = 0; i < 2; i++) { takes[i].Sound(new float[4800], 4800); takes[i].CatchUp(0.3); takes[i].CatchUp(1.5); takes[i].Frame(grey, 45); }
            var made = takes.Take(2).Select(r => r.Stop(80).Result).ToArray(); grey.Dispose();
            foreach (var f in Directory.GetFiles(spot, "*.mp4").Concat(Directory.GetFiles(spot, "*.mov")).Concat(Directory.GetFiles(spot, "*.webm"))) Assert(Math.Abs(Voice.Sound(f).Length / (double)Recorder.RATE - 1.45) < 0.1, "length of " + f);
            bool nothing = false; try { takes[2].Stop(0).Wait(); } catch (AggregateException) { nothing = true; }
            Assert(nothing && made[0] != made[1] && Directory.GetFiles(spot).Length == 3, "three takes in one second: " + string.Join(", ", Directory.GetFiles(spot).Select(Path.GetFileName)));
        }
        finally { Directory.Delete(spot, true); }
        Debug.Log("[studio] checks ok");
    }

    // Still pictures: every look plain, turned and talking, mask switched, every mood, and mixes. -out folder
    public static void Sheet()
    {
        Check();
        var a = Environment.GetCommandLineArgs(); string to = a[Array.IndexOf(a, "-out") + 1];
        var pen = new Pen(); var post = new Material(Resources.Load<Shader>("Post"));
        var rt = new RenderTexture(1080, 1080, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; var flat = new RenderTexture(1080, 1080, 0, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(1080, 1080, TextureFormat.RGBA32, false);
        var rgb = new Color(1, 43 / 255f, 64 / 255f);
        void Shot(string name, string mood, Gear gear, double yaw, double open, bool arms)
        {
            pen.Begin(1080, 1080); pen.SetTransform(1.3, 540, 440);
            new Effects().Room(pen, new Box { w = 415, top = -338, bottom = 492 }, rgb, 2.5);
            var (head, body) = Character.Draw(pen, new Face { open = open, smile = 0.1 }, Character.MOODS[mood], gear, gear.horns ? 1 : 0, gear.halo ? 1 : 0, yaw, yaw * 0.3, -yaw * 0.2, yaw, (yaw * 20, 0), 2.5, rgb);
            var hands = new Hands();
            if (arms) foreach (int d in new[] { -1, 1 }) { var h = d < 0 ? hands.right : hands.left; h.up = 1; h.pts = Fake(d); }
            hands.Draw(pen, head, body, Character.Looks[gear.outfit], Character.Looks[gear.look].s[0], rgb, 2.5);
            pen.End(rt, Color.clear); Graphics.Blit(rt, flat);
            RenderTexture.active = flat; tex.ReadPixels(new Rect(0, 0, 1080, 1080), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes($"{to}/{name}.png", tex.EncodeToPNG());
        }
        Gear Of(int i) { var l = Character.Looks[i]; return new Gear { look = i, outfit = i, maskOf = i, mask = l.mask > 0, hood = l.hood > 0, goggles = l.goggles }; }
        for (int i = 0; i < 8; i++)
        {
            Shot($"a{i}", "calm", Of(i), 0, 0, false);
            Shot($"b{i}", "calm", Of(i), i % 2 == 0 ? 0.45 : -0.45, 0.8, true);
            var off = Of(i); off.mask = !off.mask; Shot($"c{i}", "calm", off, 0.15, i % 3 * 0.3, false);
            Shot($"d{i}", Character.MOOD_NAMES[i], Of(0), 0.1, 0, false);
            Shot($"e{i}", Character.MOOD_NAMES[i], Of(2), 0.1, 0, false);
            var mix = new Gear { look = i, outfit = (i + 3) % 8, maskOf = (i + 5) % 8, goggles = i % 3, hood = i % 4 == 1, horns = i % 3 == 0, halo = i % 2 == 0 }; Shot($"f{i}", Character.MOOD_NAMES[i], mix, -0.2, 0.3, false);
        }
        Debug.Log("[studio] sheet done");
    }

    // Still pictures of the blocky one: every mood, then every pose. -out folder
    public static void SheetSmall()
    {
        Check();
        var a = Environment.GetCommandLineArgs(); string to = a[Array.IndexOf(a, "-out") + 1];
        var pen = new Pen(); var rt = new RenderTexture(960, 960, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 }; var flat = new RenderTexture(960, 960, 0, RenderTextureFormat.ARGB32);
        var tex = new Texture2D(960, 960, TextureFormat.RGBA32, false); var rgb = new Color(1, 43 / 255f, 64 / 255f);
        Face say = null; Texture2D held = null; bool desk = false, typing = false, hood = false, horns = false, halo = false, headset = false; bool music = false; double energy = -1; int frames = 60; string doing = null; double look = 0;
        void Shot(string name, string mood, string pose, double yaw, double open, bool arms)
        {
            var b = new Blocky { Held = held, Desk = desk, Typing = typing, HoodUp = hood, Horned = horns, Haloed = halo, Headset = headset, Doing = doing, LookX = look, Music = music, Social = energy >= 0, Energy = Math.Max(energy, 0) }; var hands = new Hands();
            if (arms) foreach (int d in new[] { -1, 1 }) { var h = d < 0 ? hands.right : hands.left; h.up = 1; h.pts = Fake(d); }
            for (int i = 0; i < (doing == "draw" ? 190 : frames); i++) { if (i == 30 && pose != null) b.Play(pose); b.Update(1 / 30.0, say ?? new Face { open = open }, mood, yaw, yaw * 0.3, -yaw * 0.2, 0, hands, true, false); b.Draw(pen, rgb); pen.Begin(960, 960); }
            Blocky.Room(pen, 960, 960, rgb, 2, yaw); double z = halo ? 1.36 : 1.42; pen.SetTransform(z, 480 + b.Shift * z, 480 - (halo ? 61 : 86) * z); b.Draw(pen, rgb); b.DrawBattery(pen, rgb);
            pen.End(rt, Color.clear); Graphics.Blit(rt, flat);
            RenderTexture.active = flat; tex.ReadPixels(new Rect(0, 0, 960, 960), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes($"{to}/{name}.png", tex.EncodeToPNG());
        }
        for (int i = 0; i < 8; i++) { Shot($"s{i}", Character.MOOD_NAMES[i], null, i % 2 == 0 ? 0.25 : -0.4, i % 3 * 0.35, i == 0); }
        for (int i = 0; i < Blocky.POSES.Length; i++) Shot($"s{8 + i}", "calm", Blocky.POSES[i].name, 0, 0.1, false);
        held = new Texture2D(320, 180); held.SetPixels(Enumerable.Range(0, 320 * 180).Select(i => i / 320 < 60 ? Color.blue : i % 320 < 160 ? Color.yellow : Color.green).ToArray()); held.Apply(); // first rows = top of the picture: blue
        Shot("held_plain", "joy", null, 0, 0.2, true); Shot("held_point", "calm", "point left", 0, 0.1, false); held = null;
        desk = true; Shot("desk_plain", "calm", null, 0, 0.2, false); Shot("desk_live", "joy", null, 0, 0.2, true); Shot("desk_coffee", "calm", "coffee", 0, 0, false); Shot("desk_wave", "calm", "wave", 0, 0, false); Shot("desk_bow", "calm", "bow", 0, 0, false);
        typing = true; Shot("desk_typing", "calm", null, 0, 0, false); desk = typing = false;
        horns = true; Shot("gear_0", "calm", null, 0, 0, false); Shot("gear_1", "rage", null, 0.4, 0.5, true); horns = false;
        halo = true; Shot("gear_2", "calm", null, 0, 0, false); Shot("gear_3", "joy", null, -0.4, 0.5, true); halo = false;
        hood = true; Shot("gear_4", "calm", null, 0, 0, false); Shot("gear_5", "smug", null, 0.45, 0.6, true); Shot("gear_6", "shock", null, -0.6, 0.6, false);
        int gi = 7; foreach (var n in new[] { "facepalm", "nap", "bow", "cool" }) Shot($"gear_{gi++}", "calm", n, 0, 0, false);
        horns = halo = true; Shot("gear_11", "void", null, 0, 0, false);
        hood = horns = halo = false; headset = true; Shot("do_0", "calm", null, 0, 0, false); Shot("do_1", "joy", null, 0.45, 0.6, true); hood = horns = true; Shot("do_2", "smug", null, -0.4, 0.3, false); hood = horns = false;
        doing = "draw"; Shot("do_3", "calm", null, 0, 0, false); headset = false; Shot("do_4", "calm", "thumbs", 0, 0.3, false);
        doing = "read"; Shot("do_5", "calm", null, 0, 0, false); Shot("do_6", "calm", "shock", 0, 0.3, false); desk = true; Shot("do_7", "calm", null, 0, 0.3, false); desk = false;
        doing = "watch"; Shot("do_8", "calm", null, 0, 0, false); look = 1; Shot("do_9", "shock", null, 0, 0.3, false); look = 0;
        doing = "code"; desk = typing = true; frames = 170; Shot("do_10", "calm", null, 0, 0, false); music = true; Shot("do_11", "joy", null, 0, 0.3, false); desk = typing = false;
        doing = null; frames = 60; Shot("do_12", "calm", null, 0, 0, false); music = false;
        doing = "overthink"; frames = 190; Shot("do_13", "calm", null, 0, 0, false); frames = 245; Shot("do_14", "calm", null, 0, 0, false);
        doing = "gloomy"; frames = 60; Shot("do_15", "calm", null, 0, 0, false); hood = true; Shot("do_16", "sad", null, 0, 0.3, false); hood = false; doing = null;
        energy = 0.7; Shot("do_17", "calm", null, 0, 0.3, false); hood = true; energy = 0; Shot("do_18", "calm", null, 0, 0, false); hood = false; energy = -1;
        foreach (var (letter, x) in Voice.SHAPES) { say = new Face { open = x.open, round = x.round, wide = x.wide, teeth = x.teeth, tongue = x.tongue }; Shot("mouth_" + letter, "calm", null, 0, 0, false); }
        Debug.Log("[studio] sheet done");
    }

    // A made-up open hand.
    static P3[] Fake(int d)
    {
        var p = new P3[21]; double x = d * 300, y = 330;
        p[0] = new P3(x, y);
        for (int f = 0; f < 5; f++) for (int j = 0; j < 4; j++)
        {
            double a = -Math.PI / 2 + (f - 2) * 0.28 * -d, r = f == 0 ? 45 + j * 27 : 90 + j * 27;
            p[1 + f * 4 + j] = new P3(x + Math.Cos(a) * r, y + Math.Sin(a) * r, f * 4);
        }
        return p;
    }
}
