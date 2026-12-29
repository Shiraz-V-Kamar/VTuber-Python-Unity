// Other ways to draw the blocky one: manga, pixels, clay and more. He is drawn as always, then Resources/Looks.shader makes a new picture from that. So every pose, prop and effect works in every style.
// Backgrounds: StreamingAssets/styles, "<name> wide.jpg" and "<name> tall.jpg". A new style = a line in ALL, a part in the shader, two pictures.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class Looks : IDisposable
{
    public const string BLOCKY = "blocky", PAPER = "paper puppet";
    // the order is the number in the shader. Colors and tones: one for each part below. other: what happens to everything else, 0 keeps its color, 1 dark = much, 2 bright = much.
    public static readonly (string name, string colors, int other, double[] tones)[] ALL =
    {
        ("manga", "00ff00 000000 00ff00 9e0000 a80000 700000 e80000 000000 000000 1f0000 0000ff", 1, null),
        ("pixel", "3b2a5c 6b4a8f a02c5a 2a1c44 3c3e48 646775 22232a fff6e8 e8a06c b8623f ff3b52", 0, null),
        ("clay", "5a4170 6c5085 c8485c 6e4862 4a4b50 66686e 2f3034 fbf3ea e2a077 cc8259 f0384e", 0, null),
        ("watercolor", "4b3f86 8f86c8 d0507a 6a4a86 5d6066 8b8f96 3e4045 fdfaf2 f0b48c d98a68 e83a50", 0, null),
        ("ink", "ed0000 8c0000 bf0000 cc0000 b80000 800000 e00000 000000 1a0000 470000 0000ff", 1, null),
        ("chalk", "d9b8ff ffffff ff8fa8 b79be0 c4c8c8 f0f2f2 9a9fa0 ffffff ffcf9a ffb070 ff6d7d", 0, new[] { 1, 0.6, 1, 1, 1, 1, 0.8, 0.5, 0.8, 1, 0.6, 1 }),
        ("blueprint", "800000 000000 800000 006600 006600 000000 800000 000000 000000 000000 0000ff", 2, new[] { 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1.0 }),
        ("film", "120000 730000 290000 330000 480000 700000 1a0000 fa0000 db0000 ad0000 520000", 2, null),
        ("code", "2c9c4a 7dffa0 c03050 1f7a3c 7c8682 c4ccc8 4a524f ffffff ffc070 d08040 ff3048", 0, null),
        ("sunset", "2c2038 6a5578 b02a4a 3a2838 44424a 67636c 26252b fffaf2 dc9a6e b06a4c ff3048", 0, null),
        ("noir", "000000 ff0000 000000 000000 000000 ff0000 000000 ff0000 ffff00 000000 0000ff", 2, null),
        ("synthwave", "2a1458 7a5ae0 ff3a90 3a1a60 3c3a46 625f70 1a1922 f4f0ff f08a8a b04a80 ff2a6a", 0, null),
        ("hologram", "290000 990000 4d0000 3d0000 5c0000 990000 240000 ff0000 6b0000 4d0000 cc0000", 2, null),
        ("bricks", "3a2a4e 7c62a0 b01e40 4a2e40 4a4c52 767980 26272b f8f8f4 eaa868 c07a40 e01e28", 0, null),
        ("patch", "3a2852 75609a c02c50 5a3648 505258 7e8188 2c2d31 fff8ec eeb084 cc8058 f0304a", 0, new[] { 1.1, 0.4, 1.3, -0.7, 0.25, -0.35, 1.5, 0, 0.6, -0.6, 1.57, 0.9 }),
        ("doodle", "8c9ae6 ffffff ff8aa0 a9b2ea a4a8b0 d3d6db 868a92 ffffff ffdcbd ffc79e ff5a70", 0, new[] { 1, 0, 0.5, 0.5, 0.5, 0, 1, 0, 0, 0, 0, 0 }),
        ("glass", "3a2a9a 8a80ff d0206a 5a1e8a 3a3f4a 606773 1e2026 fff6d8 ffb050 e87028 ff1c30", 0, new[] { 1, 0, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0.0 }),
        ("gold", "0d0000 330000 170000 130000 1f0000 330000 0a0000 ed0000 db0000 b80000 0000ff", 2, null),
        ("heat", "000000 000000 000000 000000 000000 000000 000000 000000 000000 000000 000000", 2, new[] { 0.4, 0.46, 0.5, 0.62, 0.5, 0.55, 0.42, 0.58, 0.9, 0.84, 0.95, 0.7 }),
    };
    public static readonly string[] NAMES = new[] { BLOCKY, PAPER }.Concat(ALL.Select(a => a.name)).ToArray();
    public static int Number(string name) => Array.FindIndex(ALL, a => a.name == name); // -1: not one of these

    // The colors Blocky.cs draws his parts with.
    static readonly (string part, string colors)[] PARTS =
    {
        ("hair", "1c1220 150d18 1a0f19 22111e 100d15"), ("shine", "35222f"), ("red ends", "2d0f1a 250f1b 330f19 3a0f18 4a1018 5a121c 7a1626"), ("beard", "271823"), ("coat", "2b2b2f 1c1c1f 222226 26262a"), ("coat, light", "414146 4f4f56 3b3b41 34343a"),
        ("dark", "131316 121119 18181c 120b14"), ("white", "f7ecee ece6f2 e2d3d8"), ("skin", "bd7d55 cb8c63 cf8f66 a96a48 c3967f"), ("skin, dark", "96573c 995743"), ("red", "ff2b40 b01e30 e0586a"),
    };
    const int OTHER = 12, STEPS = 64;
    const string WORDS = "if (people > 2) { leave(); } while (awake) { think(); overthink(); } const mood = await self; return null; ";

    static Color Hex(string s) => ColorUtility.TryParseHtmlString("#" + s, out var c) ? c : Color.magenta;
    static readonly (Vector3 at, byte part)[] KNOWN = PARTS.SelectMany((p, i) => p.colors.Split(' ').Select(s => { var c = Hex(s); return (new Vector3(Mathf.Sqrt(c.r), Mathf.Sqrt(c.g), Mathf.Sqrt(c.b)), (byte)(i + 1)); })).ToArray();
    static byte PartOf(Vector3 root)
    {
        float best = 9; byte part = OTHER; foreach (var (at, k) in KNOWN) { float d = (at - root).sqrMagnitude; if (d < best) { best = d; part = k; } }
        return best <= 0.03f ? part : root.x < 0.45f && Mathf.Max(root.y, root.z) < 0.45f && root.x > root.z ? (byte)1 : (byte)OTHER;
    }
    public static string PartName(string color) { var c = Hex(color); int k = PartOf(new Vector3(Mathf.Sqrt(c.r), Mathf.Sqrt(c.g), Mathf.Sqrt(c.b))); return k == OTHER ? "other" : PARTS[k - 1].part; }

    readonly Material mat = new(Resources.Load<Shader>("Looks"));
    readonly string folder; readonly Texture3D parts; readonly Texture2D words;
    readonly RenderTexture[] kept = new RenderTexture[8];
    const int TEXTS = 12; readonly Vector4[] boxes = new Vector4[TEXTS], inks = new Vector4[TEXTS]; // the same number is in the shader
    Texture2D back; string backName; int now = -1;

    public Looks(string assets)
    {
        folder = Path.Combine(assets, "styles");
        parts = new Texture3D(STEPS, STEPS, STEPS, TextureFormat.R8, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp }; var all = new byte[STEPS * STEPS * STEPS];
        for (int i = 0; i < all.Length; i++) all[i] = PartOf(new Vector3(i % STEPS, i / STEPS % STEPS, i / STEPS / STEPS) / (STEPS - 1));
        parts.SetPixelData(all, 0); parts.Apply(false, true);
        words = new Texture2D(WORDS.Length, 1, TextureFormat.R8, false, true) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat }; words.SetPixelData(WORDS.Select(c => (byte)c).ToArray(), 0); words.Apply();
        mat.SetTexture("_Parts", parts); mat.SetTexture("_Words", words); mat.SetTexture("_Noise", Picture("noise.png", TextureWrapMode.Repeat)); mat.SetTexture("_Cells", Picture("cells.png", TextureWrapMode.Repeat)); mat.SetTexture("_Letters", Picture("letters.png", TextureWrapMode.Clamp));
    }

    Texture2D Picture(string file, TextureWrapMode wrap)
    {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { wrapMode = wrap, filterMode = FilterMode.Bilinear }; string path = Path.Combine(folder, file);
        if (File.Exists(path)) t.LoadImage(File.ReadAllBytes(path)); else Debug.LogError("Missing picture " + path); return t;
    }

    RenderTexture Room(int i, int w, int h)
    {
        if (kept[i] != null && (kept[i].width != w || kept[i].height != h)) { kept[i].Release(); UnityEngine.Object.Destroy(kept[i]); kept[i] = null; }
        return kept[i] ??= new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { filterMode = i < 2 ? FilterMode.Point : FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
    }
    RenderTexture Blur(Texture from, int i, int part, float spread, bool first) // part 2 = half the size
    {
        int w = from.width / part, h = from.height / part; var half = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32); var to = Room(i, w, h); half.filterMode = FilterMode.Bilinear;
        mat.SetVector("_Blur", new Vector4(1f / w, 0, spread, first ? 1 : 0)); Graphics.Blit(from, half, mat, 3); mat.SetVector("_Blur", new Vector4(0, 1f / h, spread, 0)); Graphics.Blit(half, to, mat, 3); RenderTexture.ReleaseTemporary(half); return to;
    }

    // canvas: him alone, see-through. behind: the place; null = the style's own. at, size: where he is.
    public RenderTexture Draw(string name, RenderTexture canvas, Texture behind, bool frame, bool green, double t, double x, double y, double size, List<(Vector4 box, Color ink)> written, Texture board)
    {
        int w = canvas.width, h = canvas.height, n = Number(name); bool tall = h > w; var look = ALL[n];
        if (n != now)
        {
            now = n; var colors = new Vector4[13]; var tones = new float[13]; int i = 1; foreach (var c in look.colors.Split(' ')) colors[i++] = Hex(c); if (look.tones != null) for (i = 1; i < 13; i++) tones[i] = (float)look.tones[i - 1];
            mat.SetVectorArray("_Colors", colors); mat.SetFloatArray("_Tone", tones); mat.SetInt("_Style", n); mat.SetInt("_Other", look.other); mat.SetFloat("_Many", name == "code" ? WORDS.Length : 1.1f);
        }
        if (behind == null && name != "code") { string file = $"{name} {(tall ? "tall" : "wide")}.jpg"; if (backName != file) { if (back != null) UnityEngine.Object.Destroy(back); back = Picture(backName = file, TextureWrapMode.Clamp); } }
        mat.SetVector("_Size", new Vector4(w, h)); mat.SetVector("_Him", new Vector4((float)x, (float)y, (float)(size / 1.6))); mat.SetVector("_Ground", new Vector4(tall ? 1604 : 998, tall ? 1.4f : 1, frame ? 1 : 0, green ? 1 : 0)); mat.SetInt("_Own", behind == null ? 1 : 0); mat.SetFloat("_T", (float)(t % 3600));
        for (int i = 0; i < TEXTS; i++) (boxes[i], inks[i]) = i < written.Count ? (written[i].box, (Vector4)written[i].ink) : (Vector4.zero, Vector4.zero); mat.SetVectorArray("_Boxes", boxes); mat.SetVectorArray("_Inks", inks);
        mat.SetTexture("_Board", board); mat.SetTexture("_Told", canvas); if (written.Count > 0) { var clean = Room(7, w, h); Graphics.Blit(canvas, clean, mat, 5); canvas = clean; }
        mat.SetTexture("_Canvas", canvas); var raw = Room(0, w, h); Graphics.Blit(canvas, raw, mat, 0); var info = Room(1, w, h); Graphics.Blit(raw, info, mat, 1); mat.SetTexture("_Info", info); var paint = Room(2, w, h); Graphics.Blit(raw, paint, mat, 2);
        var soft = Blur(info, 3, 1, 1.1f, true); var mid = Blur(soft, 4, 2, 3, false); var wide = Blur(mid, 5, 2, 5.5f, false);
        mat.SetTexture("_Paint", paint); mat.SetTexture("_Soft", soft); mat.SetTexture("_Mid", mid); mat.SetTexture("_Wide", wide); mat.SetTexture("_Base", behind != null ? behind : name == "code" ? Texture2D.blackTexture : back);
        var done = Room(6, w, h); Graphics.Blit(canvas, done, mat, 4); return done;
    }

    public void Dispose() { foreach (var r in kept) if (r != null) r.Release(); }
}
