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
        var v = Hands.Window(default, (640, 200, 3), 1280, 720);
        Assert(v.x >= 0 && v.x + v.side <= 1280 && v.y == (720 - v.side) / 2 && Hands.Window(v, (650, 205, 3), 1280, 720) == v, "window");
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
        // The blocky one: hand shapes, and keys that do not clash
        P3[] fist = Fake(1); foreach (int k in new[] { 8, 12, 16, 20 }) fist[k] = fist[k - 3];
        Assert(Blocky.Kind(Fake(1)) == "open" && Blocky.Kind(fist) == "fist", "hand shapes");
        P3[] peace = Fake(1); foreach (int k in new[] { 16, 20 }) peace[k] = peace[k - 3];
        Assert(Blocky.Kind(peace) == "peace", "peace");
        var keys = "ctgfmvhnoqwer12345678" + string.Concat(Blocky.POSES.Select(p => p.key)) + string.Concat(Resources.LoadAll<ParticleSystem>("Effects").Select(p => p.name[0]));
        Assert(keys.Distinct().Count() == keys.Length, "one job per key: " + keys);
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
        void Shot(string name, string mood, string pose, double yaw, double open, bool arms)
        {
            var b = new Blocky(); var hands = new Hands();
            if (arms) foreach (int d in new[] { -1, 1 }) { var h = d < 0 ? hands.right : hands.left; h.up = 1; h.pts = Fake(d); }
            for (int i = 0; i < 60; i++) { if (i == 30 && pose != null) b.Play(pose); b.Update(1 / 30.0, new Face { open = open }, mood, yaw, yaw * 0.3, -yaw * 0.2, 0, hands, true, false); b.Draw(pen, rgb); pen.Begin(960, 960); }
            Blocky.Room(pen, 960, 960, rgb, 2, yaw); pen.SetTransform(1.42, 480, 480 - 86 * 1.42); b.Draw(pen, rgb);
            pen.End(rt, Color.clear); Graphics.Blit(rt, flat);
            RenderTexture.active = flat; tex.ReadPixels(new Rect(0, 0, 960, 960), 0, 0); RenderTexture.active = null;
            File.WriteAllBytes($"{to}/{name}.png", tex.EncodeToPNG());
        }
        for (int i = 0; i < 8; i++) { Shot($"s{i}", Character.MOOD_NAMES[i], null, i % 2 == 0 ? 0.25 : -0.4, i % 3 * 0.35, i == 0); Shot($"s{8 + i}", "calm", Blocky.POSES[i].name, 0, 0.1, false); }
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
