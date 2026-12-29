// How the panel looks: flat buttons, blue = picked, red = recording only, bold headings. Sizes stay as Unity has them.
using System;
using UnityEngine;

public static class Skin
{
    public static readonly Color PICKED = new(0.2f, 0.44f, 0.82f), RED = new(0.86f, 0.16f, 0.2f), GOOD = new(0.35f, 0.85f, 0.45f);
    static readonly Color FLAT = new(0.215f, 0.23f, 0.275f), OVER = new(0.29f, 0.31f, 0.37f), DOWN = new(0.15f, 0.16f, 0.195f), WORDS = new(0.9f, 0.91f, 0.94f), DEEP = new(0.075f, 0.08f, 0.1f);
    public static GUIStyle Head, Record, Export, Big, Small;

    // A small picture made of one shape: how far inside (x, y) is, in pixels. Edges are smooth.
    static Texture2D Made(int w, int h, Func<float, float, float> inside, Color fill, Func<float, float, float> mark = null)
    {
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            float px = x + 0.5f, py = h - y - 0.5f; var c = fill; if (mark != null) c = Color.Lerp(c, Color.white, Mathf.Clamp01(mark(px, py) + 0.5f));
            c.a *= Mathf.Clamp01(inside(px, py) + 0.5f); t.SetPixel(x, y, c);
        }
        t.Apply(); return t;
    }
    static float Box(float x, float y, float l, float t, float r, float b, float round) // rounded rectangle
    {
        float dx = Mathf.Abs(x - (l + r) / 2) - (r - l) / 2 + round, dy = Mathf.Abs(y - (t + b) / 2) - (b - t) / 2 + round;
        return round - new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude - Mathf.Min(Mathf.Max(dx, dy), 0);
    }
    static float Line(float x, float y, Vector2 a, Vector2 b) { var p = new Vector2(x, y); float k = Mathf.Clamp01(Vector2.Dot(p - a, b - a) / (b - a).sqrMagnitude); return 1 - (p - Vector2.Lerp(a, b, k)).magnitude; }

    static Texture2D Plate(Color c) => Made(16, 16, (x, y) => Box(x, y, 0, 0, 16, 16, 4), c);
    static void Set(GUIStyle s, Texture2D rest, Texture2D over, Texture2D down, Texture2D on, Texture2D onOver)
    {
        s.normal.background = s.focused.background = rest; s.hover.background = over; s.active.background = down; s.onNormal.background = s.onFocused.background = on; s.onHover.background = onOver; s.onActive.background = down;
        foreach (var x in new[] { s.normal, s.focused, s.hover, s.active }) x.textColor = WORDS; foreach (var x in new[] { s.onNormal, s.onFocused, s.onHover, s.onActive }) x.textColor = Color.white;
    }

    public static void Use() // call it inside OnGUI
    {
        if (Head != null) return;
        var g = GUI.skin; g.button.border = new RectOffset(5, 5, 5, 5);
        Set(g.button, Plate(FLAT), Plate(OVER), Plate(DOWN), Plate(PICKED), Plate(Color.Lerp(PICKED, Color.white, 0.12f)));
        Small = new GUIStyle(g.button) { fontSize = 11, padding = new RectOffset(3, 3, 3, 3) };
        Big = new GUIStyle(g.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false }; Big.normal.textColor = Color.white;
        Export = new GUIStyle(g.button) { fontSize = 13, fontStyle = FontStyle.Bold }; var blue = Plate(PICKED); Set(Export, blue, Plate(Color.Lerp(PICKED, Color.white, 0.12f)), Plate(Color.Lerp(PICKED, Color.black, 0.3f)), blue, blue);
        Record = new GUIStyle(g.button) { fontSize = 17, fontStyle = FontStyle.Bold }; var red = Plate(RED); Set(Record, red, Plate(Color.Lerp(RED, Color.white, 0.12f)), Plate(Color.Lerp(RED, Color.black, 0.3f)), red, red);

        Texture2D Tick(Color c, bool on) => Made(18, 18, (x, y) => Box(x, y, 1, 2, 14, 15, 3), c, on ? (x, y) => Mathf.Max(Line(x, y, new(4, 8.5f), new(6.6f, 11)), Line(x, y, new(6.6f, 11), new(11, 5.8f))) : null);
        g.toggle.border = new RectOffset(16, 1, 16, 1); g.toggle.overflow = new RectOffset(); g.toggle.padding.left = 17;
        Set(g.toggle, Tick(FLAT, false), Tick(OVER, false), Tick(DOWN, false), Tick(PICKED, true), Tick(Color.Lerp(PICKED, Color.white, 0.12f), true));

        g.label.normal.textColor = g.label.hover.textColor = new Color(0.8f, 0.82f, 0.86f);
        Head = new GUIStyle(g.label) { fontStyle = FontStyle.Bold, margin = new RectOffset(4, 4, 9, 3) }; Head.normal.textColor = Head.hover.textColor = Color.white;

        var line = Made(12, 12, (x, y) => Box(x, y, 0, 4, 12, 8, 2), new Color(0.36f, 0.38f, 0.45f)); Texture2D Dot(Color c) => Made(12, 12, (x, y) => 5.5f - new Vector2(x - 6, y - 6).magnitude, c);
        g.horizontalSlider.border = new RectOffset(4, 4, 0, 0); g.horizontalSlider.fixedHeight = 12; g.horizontalSlider.normal.background = line;
        var th = g.horizontalSliderThumb; th.border = new RectOffset(); th.overflow = new RectOffset(); th.fixedWidth = th.fixedHeight = 12; Set(th, Dot(WORDS), Dot(Color.white), Dot(PICKED), Dot(WORDS), Dot(WORDS));

        Texture2D Field(Color edge) => Made(16, 16, (x, y) => Box(x, y, 0, 0, 16, 16, 3), DEEP, null) is var t && Edge(t, edge) ? t : null;
        foreach (var f in new[] { g.textField, g.textArea }) { f.border = new RectOffset(4, 4, 4, 4); Set(f, Field(OVER), Field(new Color(0.45f, 0.48f, 0.56f)), Field(PICKED), Field(PICKED), Field(PICKED)); f.focused.background = f.onNormal.background; }

        Texture2D Bar(Color c) => Made(12, 12, (x, y) => Box(x, y, 2, 2, 10, 10, 4), c);
        foreach (var b in new[] { g.verticalScrollbar, g.horizontalScrollbar }) { b.border = new RectOffset(5, 5, 5, 5); b.normal.background = Bar(DEEP); }
        foreach (var b in new[] { g.verticalScrollbarThumb, g.horizontalScrollbarThumb }) { b.border = new RectOffset(5, 5, 5, 5); b.overflow = new RectOffset(); Set(b, Bar(new Color(0.36f, 0.38f, 0.45f)), Bar(new Color(0.48f, 0.5f, 0.58f)), Bar(PICKED), null, null); }
    }
    public static GUIStyle Tiny() { var s = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = false, clipping = TextClipping.Clip, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(3, 2, 0, 0), margin = new RectOffset() }; s.normal.textColor = s.hover.textColor = Color.white; return s; }
    static bool Edge(Texture2D t, Color c) { for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { float d = Box(x + 0.5f, y + 0.5f, 0, 0, 16, 16, 3); if (d < 1.2f) { c.a = t.GetPixel(x, y).a; t.SetPixel(x, y, c); } } t.Apply(); return true; }

    public static void Title(string text) => GUILayout.Label(text, Head);
    public static void Meter(float level, bool dead) // how loud, as a bar: red = no sound at all
    {
        var r = GUILayoutUtility.GetRect(100, 12); r = new Rect(r.x + 4, r.y + 3, r.width - 8, 7); if (Event.current.type != EventType.Repaint) return;
        void Fill(Rect q, Color c) { var was = GUI.color; GUI.color = c; GUI.DrawTexture(q, Texture2D.whiteTexture); GUI.color = was; }
        float db = Mathf.Clamp01(1 + Mathf.Log10(Mathf.Max(level, 1e-4f)) / 3); // -60 dB to 0: even quiet speech shows
        Fill(r, dead ? new Color(0.45f, 0.13f, 0.15f) : DEEP); Fill(new Rect(r.x, r.y, r.width * db, r.height), level > 0.98f ? RED : GOOD);
    }
}
