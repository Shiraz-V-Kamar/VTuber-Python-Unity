// Who gets how much of the picture: he and your videos. One line on the timeline, "layout explain": in a tall video he has the lower half, in a wide one he is in a box.
// While no video plays he has the whole picture. Everything is worked out from the time alone, so a jump, playing and the export look the same.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using static Mapping;

// layout explain him 0.5 at 0.86 0.75 size 0.42
// him: his part when the picture is divided. at, size: the middle of his box, 0..1 of the picture, and its side, 0..1 of the shorter side of the picture
public class LayoutKey
{
    public static readonly string[] NAMES = { "full", "explain", "split", "box" };
    public string how = "full"; public double him = 0.5, x = 0.86, y = 0.75, size = 0.42;
    public static LayoutKey Read(string what) // null = not to be understood
    {
        var p = (what ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries); if (p.Length == 0 || !NAMES.Contains(p[0])) return null; var k = new LayoutKey { how = p[0] };
        for (int i = 1; i < p.Length;)
        {
            int n = p[i] switch { "him" or "size" => 1, "at" => 2, _ => 0 }; if (n == 0 || i + n >= p.Length) return null;
            var v = new double[n]; for (int j = 0; j < n; j++) if (!double.TryParse(p[i + 1 + j], NumberStyles.Float, CultureInfo.InvariantCulture, out v[j]) || double.IsNaN(v[j]) || double.IsInfinity(v[j])) return null;
            if (p[i] == "him") k.him = Clamp(v[0], 0.15, 0.85); else if (p[i] == "size") k.size = Clamp(v[0], 0.15, 1); else (k.x, k.y) = (Clamp(v[0], 0, 1), Clamp(v[1], 0, 1));
            i += n + 1;
        }
        return k;
    }
    public string Write()
    {
        static string N(double v) => v.ToString("0.###", CultureInfo.InvariantCulture); var d = new LayoutKey();
        return how + (him != d.him ? " him " + N(him) : "") + (x != d.x || y != d.y ? $" at {N(x)} {N(y)}" : "") + (size != d.size ? " size " + N(size) : "");
    }
    public LayoutKey Copy() => (LayoutKey)MemberwiseClone();
    public string Shape(bool tall) => how != "explain" ? how : tall ? "split" : "box";
    public Rect His(double w, double h) // in a picture of w x h
    {
        bool tall = h > w; string s = Shape(tall); if (s == "full") return new Rect(0, 0, (float)w, (float)h);
        if (s == "split") return tall ? new Rect(0, (float)(h * (1 - him)), (float)w, (float)(h * him)) : new Rect((float)(w * (1 - him)), 0, (float)(w * him), (float)h);
        double a = size * Math.Min(w, h); return new Rect((float)Clamp(x * w - a / 2, 0, w - a), (float)Clamp(y * h - a / 2, 0, h - a), (float)a, (float)a);
    }
    public Rect Films(double w, double h) // where the videos are
    {
        bool tall = h > w; if (Shape(tall) != "split") return new Rect(0, 0, (float)w, (float)h);
        return tall ? new Rect(0, 0, (float)w, (float)(h * (1 - him))) : new Rect(0, 0, (float)(w * (1 - him)), (float)h);
    }
}

public partial class Studio
{
    const double ROOM = 0.4; // seconds to make room before a video begins, and to come back after it
    int PW => set.tall ? 1080 : 1920; int PH => set.tall ? 1920 : 1080; // the picture
    int W = 1920, H = 1080; // his part of it: everything about him is drawn in this size
    bool High => H > W;
    Rect hisPart = new(0, 0, 1920, 1080), filmPart = new(0, 0, 1920, 1080); double boxed, near = 1; // boxed: 0..1, he is in a box
    double given; // 0..1: how much of the room for the videos is taken right now
    bool Whole => given <= 0;
    RenderTexture stage, top;

    LayoutKey LayoutAt(double t) => LayoutKey.Read(cues.At("layout", t)) ?? new LayoutKey();
    bool Shares(double t) => LayoutAt(t).how != "full";
    static double Soft(double x) { x = Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    static Rect Between(Rect a, Rect b, double k) => new(Mathf.Lerp(a.x, b.x, (float)k), Mathf.Lerp(a.y, b.y, (float)k), Mathf.Lerp(a.width, b.width, (float)k), Mathf.Lerp(a.height, b.height, (float)k));

    void Arrange() // once for every picture, before anything is drawn
    {
        var all = new Rect(0, 0, PW, PH); hisPart = filmPart = all; boxed = 0;
        if (!Whole)
        {
            double t = ShowTime; if (onScreen.Count > 0 && onScreen[^1].c.at > t) t = onScreen[^1].c.at; // he makes room already
            var now = LayoutAt(t); Rect his = now.His(PW, PH), films = now.Films(PW, PH); double b = now.Shape(set.tall) == "box" ? 1 : 0;
            var next = cues.list.FirstOrDefault(c => c.kind == "layout" && c.at > t && c.at < t + ROOM);
            if (next != null && LayoutKey.Read(next.what) is { } n) { double k = Soft(1 - (next.at - t) / ROOM); his = Between(his, n.His(PW, PH), k); films = Between(films, n.Films(PW, PH), k); b = Mix(b, n.Shape(set.tall) == "box" ? 1 : 0, k); }
            his = Between(all, his, given); hisPart = Rect.MinMaxRect(Mathf.Round(his.xMin), Mathf.Round(his.yMin), Mathf.Round(his.xMax), Mathf.Round(his.yMax)); filmPart = films; boxed = b * given;
        }
        W = Math.Max(16, (int)hisPart.width); H = Math.Max(16, (int)hisPart.height);
    }

    static void DrawPart(Rect to, Rect uv, Texture tex, Rect within, Color c) // only what is inside "within"
    {
        var a = Rect.MinMaxRect(Mathf.Max(to.xMin, within.xMin), Mathf.Max(to.yMin, within.yMin), Mathf.Min(to.xMax, within.xMax), Mathf.Min(to.yMax, within.yMax)); if (a.width <= 0 || a.height <= 0) return;
        float u = uv.width / to.width, v = uv.height / to.height;
        Graphics.DrawTexture(a, tex, new Rect(uv.x + (a.x - to.x) * u, uv.y + (to.yMax - a.yMax) * v, a.width * u, a.height * v), 0, 0, 0, 0, c);
    }
    static RenderTexture Blurred(Texture from) // give it back with ReleaseTemporary
    {
        static RenderTexture Step(Texture a, int w, int h) { var b = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32); b.filterMode = FilterMode.Bilinear; b.wrapMode = TextureWrapMode.Clamp; Graphics.Blit(a, b); return b; }
        var made = new List<RenderTexture>(); int w = from.width, h = from.height; Texture now = from;
        while (Math.Max(w, h) > 40) { w = Math.Max(1, w / 2); h = Math.Max(1, h / 2); made.Add(Step(now, w, h)); now = made[^1]; }
        for (int i = 0; i < 4; i++) { w *= 2; h *= 2; made.Add(Step(now, w, h)); now = made[^1]; } // back up in steps: soft, no squares
        foreach (var m in made.SkipLast(1)) RenderTexture.ReleaseTemporary(m); return made[^1];
    }

    void Compose(RenderTexture his, RenderTexture to) // the videos in their part, he in his
    {
        var blurs = new List<RenderTexture>(); var films = onScreen.Where(x => !x.k.behind && running.TryGetValue(x.c, out var r) && r.Ready).Select(x => (x.k, x.f, tex: running[x.c].film.texture)).ToList();
        var soft = films.Count > 0 ? Blurred(films[0].tex) : null;
        RenderTexture.active = to; GL.PushMatrix(); GL.LoadPixelMatrix(0, PW, PH, 0); GL.Clear(true, true, new Color(0.09f, 0.09f, 0.1f)); var part = filmPart; var plain = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        if (soft != null) { double s = films[0].f.Shape; float wide = Mathf.Max(PW, PH * (float)s) * 1.1f, high = wide / (float)s; DrawPart(new Rect((PW - wide) / 2, (PH - high) / 2, wide, high), new Rect(0, 0, 1, 1), soft, new Rect(0, 0, PW, PH), new Color(0.27f, 0.27f, 0.27f, 0.5f)); } // empty sides: the same video, blurred and darker
        foreach (var (k, f, tex) in films) { var seen = k.Seen(part.width, part.height, f.Shape); seen.position += part.position; DrawPart(seen, new Rect((float)k.l, (float)k.b, (float)(1 - k.l - k.r), (float)(1 - k.t - k.b)), tex, part, plain); }
        post.SetVector("_Box", new Vector4(hisPart.width, hisPart.height, (float)(boxed * 0.09 * hisPart.width), (float)(boxed * 6)));
        Graphics.DrawTexture(hisPart, his, post, 3);
        GL.PopMatrix(); RenderTexture.active = null; if (soft != null) RenderTexture.ReleaseTemporary(soft);
    }

    // ---------- with the mouse, in the picture ----------
    int shareHold = -1; LayoutKey shareWas; Vector2 shareFrom; // 0..3 corners of the box, 4 the box, 5 the line between him and the video
    void GrabLayout(Rect view)
    {
        var e = Event.current; int id = GUIUtility.GetControlID("layout".GetHashCode(), FocusType.Passive); var type = e.GetTypeForControl(id);
        if (!Frozen || !Idle || Shaping || given < 1) { if (GUIUtility.hotControl == id) GUIUtility.hotControl = 0; shareHold = -1; return; }
        float px = view.width / PW; var now = LayoutAt(cursor); string shape = now.Shape(set.tall); var b = new Rect(view.x + hisPart.x * px, view.y + hisPart.y * px, hisPart.width * px, hisPart.height * px); var m = e.mousePosition;
        var corners = new Vector2[] { new(b.x, b.y), new(b.xMax, b.y), new(b.xMax, b.yMax), new(b.x, b.yMax) }; int hit = -1;
        if (shape == "split") { if (view.Contains(m) && Math.Abs(set.tall ? m.y - b.y : m.x - b.x) < 9) hit = 5; }
        else if (shape == "box") { for (int i = 0; i < 4; i++) if (Vector2.Distance(corners[i], m) < 12) hit = i; if (hit < 0 && b.Contains(m) && !OnHand(b, m)) hit = 4; }
        if (type == EventType.Repaint)
        {
            bool lit = shareHold >= 0 || hit >= 0 && GUIUtility.hotControl == 0; var ink = lit ? new Color(1, 0.85f, 0.2f) : Color.white;
            if (shape == "split")
            {
                var line = set.tall ? new Rect(b.x, b.y - 1, b.width, 2) : new Rect(b.x - 1, b.y, 2, b.height); Block(line, ink); var knob = set.tall ? new Vector2(44, 8) : new Vector2(8, 44); Block(new Rect(line.center - knob / 2 - Vector2.one, knob + Vector2.one * 2), Color.black); Block(new Rect(line.center - knob / 2, knob), ink);
                if (lit) { var says = new GUIContent($"He {now.him * 100:0}%"); var size = GUI.skin.label.CalcSize(says); var at = new Rect(line.center.x + 28, line.center.y - size.y - 6, size.x + 8, size.y); Block(at, new Color(0, 0, 0, 0.7f)); GUI.Label(new Rect(at.x + 4, at.y, size.x + 4, size.y), says); }
            }
            else if (shape == "box") foreach (var c in corners) { Block(new Rect(c.x - 6, c.y - 6, 12, 12), Color.black); Block(new Rect(c.x - 5, c.y - 5, 10, 10), ink); }
        }
        else if (type == EventType.MouseDown && e.button == 0 && hit >= 0) { shareHold = hit; shareWas = now; shareFrom = m; GUIUtility.hotControl = id; e.Use(); }
        else if (GUIUtility.hotControl == id && type == EventType.MouseDrag && shareHold >= 0)
        {
            var k = shareWas.Copy(); var d = (m - shareFrom) / px;
            if (shareHold == 5) { k.him = Clamp(shareWas.him - (set.tall ? d.y / PH : d.x / PW), 0.15, 0.85); if (Math.Abs(k.him - 0.5) < 0.012) k.him = 0.5; }
            else
            {
                var r = shareWas.His(PW, PH); double side = Math.Min(PW, PH);
                if (shareHold < 4) { bool right = shareHold is 1 or 2, low = shareHold >= 2; double a = Clamp(r.width + ((right ? d.x : -d.x) + (low ? d.y : -d.y)) / 2, 0.15 * side, Math.Min(right ? PW - r.x : r.xMax, low ? PH - r.y : r.yMax)); r = new Rect(right ? r.x : r.xMax - (float)a, low ? r.y : r.yMax - (float)a, (float)a, (float)a); } // the corner across stays
                else { r.x = Mathf.Clamp(r.x + d.x, 0, PW - r.width); r.y = Mathf.Clamp(r.y + d.y, 0, PH - r.height); }
                (k.x, k.y, k.size) = (r.center.x / PW, r.center.y / PH, r.width / side);
            }
            SetLayout(k); e.Use();
        }
        else if (GUIUtility.hotControl == id && type == EventType.MouseUp) { GUIUtility.hotControl = 0; shareHold = -1; typed = null; e.Use(); }
    }
    bool OnHand(Rect box, Vector2 m) { float px = box.width / W; return blocky.OnStage && blocky.Seen && blocky.Handles.Any(h => { if (!h.part.EndsWith("hand")) return false; var p = blocky.Placed(h.at); return Vector2.Distance(new Vector2(box.x + (float)(him.x + p.x * him.scale) * px, box.y + (float)(him.y + p.y * him.scale) * px), m) < 12; }); }

    void SetLayout(LayoutKey k) // the block you picked or stand on changes; later than that, a new one begins here
    {
        if (voice == null) return; var on = cues.list.LastOrDefault(c => c.kind == "layout" && c.at <= cursor + 0.001); string what = k.Write(); if (on != null && on.what == what) return;
        if (on == null || on != chosen && cursor - on.at > 0.3) { Remember(); on = new Cue { at = cursor, kind = "layout" }; cues.list.Add(on); cues.Sort(); typed = on; Note($"New from {Timeline.Clock(cursor)} on. To change it from the beginning, click the first Layout block, then drag."); }
        else if (typed != on) { Remember(); typed = on; }
        chosen = on; on.what = what; SaveCues(); Replan();
    }
    void LayoutRow()
    {
        if (LayoutKey.Read(chosen.what) is not { } k || k.how == "full") { GUILayout.Label("He has the whole picture. A video that begins here lies on top of him."); GUILayout.FlexibleSpace(); return; }
        bool split = k.Shape(set.tall) == "split"; double was = split ? k.him : k.size;
        GUILayout.Label(split ? $"His part: {was * 100:0}%" : $"His box: {was * 100:0}%", GUILayout.Width(96)); double to = Math.Round(GUILayout.HorizontalSlider((float)was, 0.15f, split ? 0.85f : 1, GUILayout.MinWidth(80)), 2);
        if (Math.Abs(to - was) > 0.006) { if (split) k.him = to; else k.size = to; if (typed != chosen) { Remember(); typed = chosen; } chosen.what = k.Write(); SaveCues(); }
        GUILayout.FlexibleSpace();
    }
}
