// A small copy of the browser's 2D canvas, so the character can be drawn with curves and strokes.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

public struct V
{
    public double x, y;
    public V(double x, double y) { this.x = x; this.y = y; }
    public static implicit operator V((double x, double y) p) => new V(p.x, p.y);
}

// Nothing, one color, or a straight fade of 2-3 colors.
public struct Brush
{
    public Color a, b, c;
    public bool on, fade;
    public float mid; // where b sits, 0..1
    public V from, to; // picture pixels

    static readonly Dictionary<string, Color> parsed = new();
    public static implicit operator Brush(Color c) => new Brush { a = c, on = true };
    public static implicit operator Brush(string hex)
    {
        if (hex == null) return default;
        if (!parsed.TryGetValue(hex, out var c))
        {
            int n = int.Parse(hex.Substring(1), NumberStyles.HexNumber);
            parsed[hex] = c = new Color((n >> 16) / 255f, (n >> 8 & 255) / 255f, (n & 255) / 255f);
        }
        return c;
    }
}

public class Pen : IDisposable
{
    struct Vert { public Vector2 pos, uv; public Color col; }
    struct Op { public int pass, start, count; public bool clip; }
    struct State { public double a, b, c, d, e, f, alpha; public bool add, clip; }
    const int FILL = 0, STROKE = 1, COVER = 2, SOFT = 4, CLIP = 6, UNCLIP = 7, TEXT = 8, IMAGE = 9, FIRE = 10, MARKER = 11; // passes of Pen.shader; +1 = add light

    Vert[] verts = new Vert[1 << 17];
    int count;
    readonly List<Op> ops = new();
    readonly List<V> pts = new();
    readonly List<(int start, bool closed)> subs = new();
    readonly Stack<State> saved = new();
    State s;
    V last; // last point before the transform
    GraphicsBuffer buffer;
    readonly Material open = new(Resources.Load<Shader>("Pen")), clipped = new(Resources.Load<Shader>("Pen"));
    readonly CommandBuffer cmd = new();
    static readonly int StartId = Shader.PropertyToID("_Start");
    public int Width, Height;
    public List<(Vector4 box, Color ink)> Written = new(); // where small text is, so that the looks keep it readable

    public double Alpha { get => s.alpha; set => s.alpha = value; }
    public bool Add { get => s.add; set => s.add = value; }
    public bool Multiply; // felt marker: the next fills make what is there darker. Only over something solid
    public double Wobble; // 0..1: lines get thicker and thinner, like drawn by hand
    public bool Butt; // flat line ends instead of round
    public (double on, double off, double shift)? Dash;

    public Pen() { clipped.SetInteger("_Clip", 128); clipped.SetInt("_Clip", 128); }

    public void Begin(int w, int h)
    {
        Width = w; Height = h; Written = new(); count = 0; ops.Clear(); saved.Clear();
        s = new State { a = 1, d = 1, alpha = 1 }; Butt = Loud = Hand = Multiply = false; Wobble = 0; Dash = null; Face = null;
    }

    public void End(RenderTexture target, Color clear, bool over = false) // over: draw on top of what is there
    {
        if (buffer == null || buffer.count < count) { buffer?.Dispose(); buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, verts.Length, 32); }
        buffer.SetData(verts, 0, 0, count);
        cmd.Clear();
        cmd.SetRenderTarget(target);
        cmd.ClearRenderTarget(true, !over, clear);
        cmd.SetGlobalBuffer("_Verts", buffer);
        if (picture != null) cmd.SetGlobalTexture("_Picture", picture);
        cmd.SetGlobalTexture("_Letters", Type.material.mainTexture);
        cmd.SetGlobalVector("_Size", new Vector4(Width, Height));
        foreach (var o in ops)
        {
            cmd.SetGlobalInteger(StartId, o.start); cmd.SetGlobalInt(StartId, o.start);
            cmd.DrawProcedural(Matrix4x4.identity, o.clip ? clipped : open, o.pass, MeshTopology.Triangles, o.count);
        }
        Graphics.ExecuteCommandBuffer(cmd);
    }

    public void Dispose() { buffer?.Dispose(); cmd.Dispose(); UnityEngine.Object.Destroy(open); UnityEngine.Object.Destroy(clipped); }

    // ---------- place ----------
    public void Save() => saved.Push(s);
    public void Restore()
    {
        bool was = s.clip;
        s = saved.Pop();
        if (was && !s.clip) { int at = count; Quad((0, 0), (Width, 0), (Width, Height), (0, Height), default); Op_(UNCLIP, at); }
    }
    public void SetTransform(double scale, double x, double y) { s.a = s.d = scale; s.b = s.c = 0; s.e = x; s.f = y; }
    public void Translate(double x, double y) { s.e += s.a * x + s.c * y; s.f += s.b * x + s.d * y; }
    public void Scale(double x, double y) { s.a *= x; s.b *= x; s.c *= y; s.d *= y; }
    public void Rotate(double r)
    {
        double c = Math.Cos(r), n = Math.Sin(r), a = s.a, b = s.b;
        s.a = a * c + s.c * n; s.b = b * c + s.d * n; s.c = s.c * c - a * n; s.d = s.d * c - b * n;
    }
    V T(V p) => new(s.a * p.x + s.c * p.y + s.e, s.b * p.x + s.d * p.y + s.f);

    // ---------- path ----------
    public Pen New() { pts.Clear(); subs.Clear(); return this; }
    public Pen Move(V p) { subs.Add((pts.Count, false)); pts.Add(T(p)); last = p; return this; }
    public Pen M(V p) => New().Move(p);
    public Pen L(V p) { if (subs.Count == 0) return Move(p); pts.Add(T(p)); last = p; return this; }
    public Pen Q(V c, V p) => C((last.x + (c.x - last.x) * 2 / 3, last.y + (c.y - last.y) * 2 / 3), (p.x + (c.x - p.x) * 2 / 3, p.y + (c.y - p.y) * 2 / 3), p);
    public Pen C(V c1, V c2, V p)
    {
        V a = pts[pts.Count - 1], b = T(c1), c = T(c2), d = T(p);
        int n = Math.Clamp((int)(Math.Sqrt(Len(a, b) + Len(b, c) + Len(c, d)) * 0.9), 4, 28);
        for (int i = 1; i <= n; i++)
        {
            double t = (double)i / n, u = 1 - t, k0 = u * u * u, k1 = 3 * u * u * t, k2 = 3 * u * t * t, k3 = t * t * t;
            pts.Add(new V(a.x * k0 + b.x * k1 + c.x * k2 + d.x * k3, a.y * k0 + b.y * k1 + c.y * k2 + d.y * k3));
        }
        last = p;
        return this;
    }
    public Pen Z() { if (subs.Count > 0) subs[subs.Count - 1] = (subs[subs.Count - 1].start, true); return this; }
    public Pen Ellipse(V o, double rx, double ry, double rot = 0)
    {
        New();
        double c = Math.Cos(rot), n = Math.Sin(rot);
        int k = Math.Clamp((int)(Math.Sqrt(Math.Max(rx, ry) * Unit) * 5), 12, 120);
        for (int i = 0; i < k; i++) { double a = i * Math.PI * 2 / k, x = Math.Cos(a) * rx, y = Math.Sin(a) * ry; L((o.x + x * c - y * n, o.y + x * n + y * c)); }
        return Z();
    }
    public Pen Arc(V o, double r) => Ellipse(o, r, r);
    public Pen Rect(double x, double y, double w, double h) => M((x, y)).L((x + w, y)).L((x + w, y + h)).L((x, y + h)).Z();

    // Corners cut round by r.
    public void Soft(IReadOnlyList<V> p, double r)
    {
        New();
        for (int i = 0, n = p.Count; i < n; i++)
        {
            V o = p[(i + n - 1) % n], a = p[i], b = p[(i + 1) % n];
            double ux = o.x - a.x, uy = o.y - a.y, vx = b.x - a.x, vy = b.y - a.y, lu = Math.Max(Math.Sqrt(ux * ux + uy * uy), 1e-6), lv = Math.Max(Math.Sqrt(vx * vx + vy * vy), 1e-6);
            double half = Math.Acos(Math.Clamp((ux * vx + uy * vy) / (lu * lv), -1, 1)) / 2, cut = Math.Min(r / Math.Max(Math.Tan(half), 1e-3), Math.Min(lu, lv) * 0.48);
            L((a.x + ux / lu * cut, a.y + uy / lu * cut)).Q(a, (a.x + vx / lv * cut, a.y + vy / lv * cut));
        }
        Z();
    }

    // ---------- text ----------
    const int INK = 64; // letter size in the font picture
    static Font font, big, hand;
    public bool Loud; // the heavy letters; one kind per picture, set it before the first Text
    bool twice; public bool Hand; // handwriting, for the paper puppet
    public string Face; static readonly Dictionary<string, Font> faces = new(); // letters by name, one kind per picture
    Font Face_() => faces.TryGetValue(Face, out var f) && f != null ? f : faces[Face] = Font.CreateDynamicFontFromOSFont(new[] { Face, "Segoe UI", "Arial" }, INK);
    Font Type => Face != null ? Face_() : Hand ? hand != null ? hand : hand = Font.CreateDynamicFontFromOSFont(new[] { "Ink Free", "Segoe Print", "Comic Sans MS", "Segoe UI" }, INK) : Loud ? big != null ? big : big = Font.CreateDynamicFontFromOSFont(new[] { "Impact", "Arial Black", "Arial" }, INK) : font != null ? font : font = Font.CreateDynamicFontFromOSFont(new[] { "Segoe UI", "Arial" }, INK);
    public void Ready(string all) => Type.RequestCharactersInTexture(all, INK, FontStyle.Bold); // before the first Text of a picture: new letters may move the old ones
    public double Wide(string t, double size)
    {
        Ready(t); double w = 0;
        foreach (char c in t) if (Type.GetCharacterInfo(c, out var g, INK, FontStyle.Bold)) w += g.advance;
        return w * size / INK;
    }
    public void Text(string t, double x, double y, double size, Color c) // x = left, y = the line it stands on
    {
        Ready(t); double k = size / INK, x0 = x; int at = count; c.a *= (float)s.alpha;
        foreach (char ch in t)
        {
            if (!Type.GetCharacterInfo(ch, out var g, INK, FontStyle.Bold)) continue;
            double l = x + g.minX * k, r = x + g.maxX * k, top = y - g.maxY * k, low = y - g.minY * k;
            int i = count; Quad(T((l, top)), T((r, top)), T((r, low)), T((l, low)), c);
            verts[i].uv = verts[i + 3].uv = g.uvTopLeft; verts[i + 1].uv = g.uvTopRight; verts[i + 2].uv = verts[i + 4].uv = g.uvBottomRight; verts[i + 5].uv = g.uvBottomLeft;
            x += g.advance * k;
        }
        if (Hand && !twice) { twice = true; Text(t, x0 + size * 0.035, y, size, new Color(c.r, c.g, c.b, c.a / (float)Math.Max(1e-3, s.alpha))); twice = false; } // a thicker pen
        Op_(TEXT, at); if (twice || size > 40 || c.a < 0.3f) return;
        V a = T((x0, y - size * 0.95)), b = T((x, y - size * 0.95)), d = T((x, y + size * 0.3)), e = T((x0, y + size * 0.3));
        Written.Add((new Vector4((float)Math.Min(Math.Min(a.x, b.x), Math.Min(d.x, e.x)), (float)Math.Min(Math.Min(a.y, b.y), Math.Min(d.y, e.y)), (float)Math.Max(Math.Max(a.x, b.x), Math.Max(d.x, e.x)), (float)Math.Max(Math.Max(a.y, b.y), Math.Max(d.y, e.y))), c));
    }

    // ---------- picture ----------
    Texture picture; // ponytail: one picture per drawing is all the app needs
    public void Image(Texture t, double x, double y, double w, double h)
    {
        picture = t; int at = count; var c = new Color(1, 1, 1, (float)s.alpha);
        Quad(T((x, y)), T((x + w, y)), T((x + w, y + h)), T((x, y + h)), c);
        for (int i = at; i < count; i++) { int k = (i - at) switch { 0 or 3 => 0, 1 => 1, 2 or 4 => 2, _ => 3 }; verts[i].uv = new Vector2(k is 1 or 2 ? 1 : 0, k >= 2 ? 1 : 0); }
        Op_(IMAGE, at);
    }

    // Four corners cut out of another drawing of the same size: each spot shows what is at that spot there, moved by "by".
    public void Cutout(Texture t, V a, V b, V c, V d, V by)
    {
        picture = t; int at = count; Quad(T(a), T(b), T(c), T(d), Color.white);
        for (int i = at; i < count; i++) verts[i].uv = new Vector2((verts[i].pos.x - (float)by.x) / Width, 1 - (verts[i].pos.y - (float)by.y) / Height);
        Op_(IMAGE, at);
    }

    // ---------- color ----------
    public Brush Fade(double y0, double y1, Brush a, Brush b) => Linear((0, y0), (0, y1), a, b, b, 1);
    public Brush Fade(double y0, double y1, Brush a, Brush b, Brush c) => Linear((0, y0), (0, y1), a, b, c, 0.5);
    public Brush Linear(V p, V q, Brush a, Brush b, Brush c, double mid) => new() { on = true, fade = true, a = a.a, b = b.a, c = c.a, mid = (float)mid, from = T(p), to = T(q) };

    public void Paint(Brush fill, Brush stroke = default, double width = 3) { if (fill.on) Fill(fill); if (stroke.on) Stroke(stroke, width); }

    public void Fill(Brush b)
    {
        if (!Fan(FILL)) return;
        Cover(b, 1);
    }

    public void Clip()
    {
        Fan(FILL);
        int at = count;
        Quad((0, 0), (Width, 0), (Width, Height), (0, Height), default);
        Op_(CLIP, at);
        s.clip = true;
    }

    // Soft round light.
    public void Glow(V o, double r, Color c, double alpha)
    {
        if (alpha <= 0.004 || r <= 0) return;
        c.a = (float)(s.alpha * Math.Min(1, alpha));
        int at = count;
        Quad(T((o.x - r, o.y - r)), T((o.x + r, o.y - r)), T((o.x + r, o.y + r)), T((o.x - r, o.y + r)), c);
        for (int i = at; i < count; i++) { int k = (i - at) switch { 0 or 3 => 0, 1 => 1, 2 or 4 => 2, _ => 3 }; verts[i].uv = new Vector2(k is 1 or 2 ? 1 : -1, k >= 2 ? 1 : -1); }
        Op_(s.add ? SOFT + 1 : SOFT, at);
    }

    // Fire that burns by itself, see "fire" in Pen.shader. foot: middle of its foot; one: size of one tongue; half, high: its size in tongues; lean: how far the top blows to the side.
    public void Flames(V foot, double one, double half, double high, double t, double lean = 0) => Fire(foot, one, half * 1.02, -0.8, high * 1.35, half, high, t, lean);
    // The same round a head, with a tall tip. r: from the middle of the head to its edge.
    public void Mane(V o, double r, double high, double t, double lean = 0) => Fire(o, r, 2.6, -2.1, high * 1.2, -1, high, t, lean);
    void Fire(V o, double one, double side, double low, double top, double half, double high, double t, double lean)
    {
        if (one <= 0 || high < 0.05) return;
        V P(double x, double y) => T((o.x + x * one + lean * Math.Max(0, y) / high, o.y - y * one)); var c = new Color((float)(t % 600), (float)half, (float)high, (float)s.alpha); int at = count;
        foreach (var (y0, y1) in new[] { (low, 0.0), (0.0, top) })
        {
            int i = count; Quad(P(-side, y1), P(side, y1), P(side, y0), P(-side, y0), c);
            verts[i].uv = verts[i + 3].uv = new Vector2(-(float)side, (float)y1); verts[i + 1].uv = new Vector2((float)side, (float)y1); verts[i + 2].uv = verts[i + 4].uv = new Vector2((float)side, (float)y0); verts[i + 5].uv = new Vector2(-(float)side, (float)y0);
        }
        Op_(FIRE, at);
    }

    // Round fade of three colors that also fills everything outside.
    public void Radial(V o, double r0, double r1, Brush a, Brush b, Brush c)
    {
        int at = count;
        (double r, Color c)[] rings = { (0, a.a), (r0, a.a), ((r0 + r1) / 2, b.a), (r1, c.a), (r1 * 9, c.a) };
        const int N = 90;
        for (int k = 0; k < 4; k++) for (int i = 0; i < N; i++)
        {
            V P(int j, double r) => T((o.x + Math.Cos(j * Math.PI * 2 / N) * r, o.y + Math.Sin(j * Math.PI * 2 / N) * r));
            V p = P(i, rings[k].r), q = P(i + 1, rings[k].r), u = P(i, rings[k + 1].r), v = P(i + 1, rings[k + 1].r);
            Tri(p, u, v, rings[k].c, rings[k + 1].c, rings[k + 1].c); Tri(p, v, q, rings[k].c, rings[k + 1].c, rings[k].c);
        }
        Op_(SOFT, at);
    }

    // ---------- insides ----------
    double Unit => Math.Sqrt(Math.Abs(s.a * s.d - s.b * s.c));
    static double Len(V a, V b) => Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));

    void Op_(int pass, int start)
    {
        if (count == start) return;
        if (ops.Count > 0 && pass >= SOFT && pass < CLIP && ops[^1].pass == pass) { var o = ops[^1]; o.count += count - start; ops[^1] = o; }
        else ops.Add(new Op { pass = pass, start = start, count = count - start, clip = s.clip });
    }
    void Put(V p, Color c)
    {
        if (count == verts.Length) Array.Resize(ref verts, count * 2);
        verts[count++] = new Vert { pos = new Vector2((float)p.x, (float)p.y), col = c };
    }
    void Tri(V a, V b, V c, Color ca, Color cb, Color cc) { Put(a, ca); Put(b, cb); Put(c, cc); }
    void Tri(V a, V b, V c) => Tri(a, b, c, default, default, default);
    void Quad(V a, V b, V c, V d, Color k) { Tri(a, b, c, k, k, k); Tri(a, c, d, k, k, k); }

    bool Fan(int pass)
    {
        int at = count;
        for (int k = 0; k < subs.Count; k++)
        {
            int a = subs[k].start, z = k + 1 < subs.Count ? subs[k + 1].start : pts.Count;
            for (int i = a + 1; i < z - 1; i++) Tri(pts[a], pts[i], pts[i + 1]);
        }
        Op_(pass, at);
        return count > at;
    }

    // Paint the marked pixels: a box over the path, cut into bands where the fade has a stop.
    void Cover(Brush b, double grow)
    {
        double x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
        foreach (var p in pts) { x0 = Math.Min(x0, p.x); y0 = Math.Min(y0, p.y); x1 = Math.Max(x1, p.x); y1 = Math.Max(y1, p.y); }
        x0 -= grow; y0 -= grow; x1 += grow; y1 += grow;
        float alpha = (float)s.alpha;
        b.a.a *= alpha; b.b.a *= alpha; b.c.a *= alpha;
        int at = count;
        double dx = b.to.x - b.from.x, dy = b.to.y - b.from.y, len2 = dx * dx + dy * dy;
        if (!b.fade || len2 < 1e-9) Quad((x0, y0), (x1, y0), (x1, y1), (x0, y1), b.a);
        else
        {
            double t0 = 1e9, t1 = -1e9, n0 = 1e9, n1 = -1e9;
            foreach (var p in new ReadOnlySpan<V>(new V[] { (x0, y0), (x1, y0), (x1, y1), (x0, y1) }))
            {
                double px = p.x - b.from.x, py = p.y - b.from.y, t = (px * dx + py * dy) / len2, n = (py * dx - px * dy) / len2;
                t0 = Math.Min(t0, t); t1 = Math.Max(t1, t); n0 = Math.Min(n0, n); n1 = Math.Max(n1, n);
            }
            V At(double t, double n) => (b.from.x + dx * t - dy * n, b.from.y + dy * t + dx * n);
            void Band(double p, double q, Color cp, Color cq)
            {
                if (q <= p) return;
                Tri(At(p, n0), At(p, n1), At(q, n1), cp, cp, cq); Tri(At(p, n0), At(q, n1), At(q, n0), cp, cq, cq);
            }
            Band(Math.Min(t0, 0), 0, b.a, b.a); Band(0, b.mid, b.a, b.b); Band(b.mid, 1, b.b, b.c); Band(1, Math.Max(t1, 1), b.c, b.c);
        }
        Op_(Multiply ? MARKER : s.add ? COVER + 1 : COVER, at);
    }

    readonly List<V> run = new();
    public void Stroke(Brush b, double width)
    {
        double r = width * Unit / 2 * (1 + Wobble);
        int at = count;
        for (int k = 0; k < subs.Count; k++)
        {
            int a = subs[k].start, z = k + 1 < subs.Count ? subs[k + 1].start : pts.Count;
            run.Clear();
            for (int i = a; i < z; i++) if (run.Count == 0 || Len(run[^1], pts[i]) > 0.01) run.Add(pts[i]);
            bool closed = subs[k].closed;
            if (closed && run.Count > 1 && Len(run[0], run[^1]) <= 0.01) run.RemoveAt(run.Count - 1);
            if (Dash is { } d) Dashes(run, closed, d.on * Unit, d.off * Unit, d.shift * Unit, r); else Line(run, closed, width * Unit / 2);
        }
        Op_(STROKE, at);
        if (count > at) Cover(b, r + 1);
    }

    readonly List<V> piece = new();
    void Dashes(List<V> p, bool closed, double on, double off, double shift, double r)
    {
        if (closed && p.Count > 0) p.Add(p[0]);
        double at = ((shift % (on + off)) + on + off) % (on + off);
        bool ink = at < on;
        double left = ink ? on - at : on + off - at;
        piece.Clear();
        if (ink && p.Count > 0) piece.Add(p[0]);
        for (int i = 0; i + 1 < p.Count; i++)
        {
            V a = p[i], b = p[i + 1];
            double len = Len(a, b), go = 0;
            while (len - go > left)
            {
                go += left;
                V m = (a.x + (b.x - a.x) * go / len, a.y + (b.y - a.y) * go / len);
                if (ink) { piece.Add(m); Line(piece, false, r); piece.Clear(); } else piece.Add(m);
                ink = !ink; left = ink ? on : off;
            }
            left -= len - go;
            if (ink) piece.Add(b);
        }
        if (ink && piece.Count > 1) Line(piece, false, r);
    }

    void Line(List<V> p, bool closed, double w)
    {
        int n = p.Count; double R(int i) => Wobble == 0 ? w : w * (1 + Wobble * Math.Sin(i * 0.33 + n));
        if (n == 0) return;
        if (n == 1) { if (!Butt) Pie(p[0], 0, Math.PI * 2, w); return; }
        int segs = closed ? n : n - 1;
        for (int i = 0; i < segs; i++)
        {
            V a = p[i], b = p[(i + 1) % n];
            double l = Len(a, b), nx = -(b.y - a.y) / l, ny = (b.x - a.x) / l, r = R(i), q = R((i + 1) % n);
            Quad((a.x + nx * r, a.y + ny * r), (b.x + nx * q, b.y + ny * q), (b.x - nx * q, b.y - ny * q), (a.x - nx * r, a.y - ny * r), default);
            if (i + 1 < segs || closed) // round corner on the outer side
            {
                V c = p[(i + 2) % n];
                double a0 = Math.Atan2(b.y - a.y, b.x - a.x), turn = Math.IEEERemainder(Math.Atan2(c.y - b.y, c.x - b.x) - a0, Math.PI * 2);
                Pie(b, a0 - Math.Sign(turn) * Math.PI / 2, turn, q);
            }
        }
        if (closed || Butt) return;
        Pie(p[0], Math.Atan2(p[1].y - p[0].y, p[1].x - p[0].x) + Math.PI / 2, Math.PI, R(0));
        Pie(p[n - 1], Math.Atan2(p[n - 1].y - p[n - 2].y, p[n - 1].x - p[n - 2].x) - Math.PI / 2, Math.PI, R(n - 1));
    }

    void Pie(V o, double from, double sweep, double r)
    {
        int n = Math.Max(1, (int)Math.Ceiling(Math.Abs(sweep) * Math.Sqrt(r) * 1.1));
        V prev = (o.x + Math.Cos(from) * r, o.y + Math.Sin(from) * r);
        for (int i = 1; i <= n; i++)
        {
            double a = from + sweep * i / n;
            V next = (o.x + Math.Cos(a) * r, o.y + Math.Sin(a) * r);
            Tri(o, prev, next); prev = next;
        }
    }
}
