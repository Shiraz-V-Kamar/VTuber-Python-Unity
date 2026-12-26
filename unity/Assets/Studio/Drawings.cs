// Your own drawings for his easel. Files in the Drawings folder:
//   a picture (cat.png)  -> its lines are found, he draws them one by one, then the colors come in
//   a text file (sun.txt) -> lines as numbers from 0 to 100: "10,90 50,10 90,90 / #ffcc00 40,40 60,40 60,60". An AI can write these.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using UnityEngine;

public class Drawing
{
    public V[][] lines; // on the paper: 0,0 is its middle
    public Color?[] fills; // color inside each line, null = none
    public double width = 5, long_; // how thick; all lines together
    public Texture2D color; public double w, h; // the picture itself, laid under the lines at the end
    public Drawing(V[][] l, Color?[] f = null) { lines = l; fills = f; foreach (var x in l) for (int i = 1; i < x.Length; i++) long_ += Drawings.Far(x[i - 1], x[i]); }
}

public class Drawings
{
    const double PAPER = 156; // the longer side of a drawing on the easel
    readonly Dictionary<string, (string file, DateTime at, Drawing it)> done = new();
    Task<(string name, string file, DateTime at, V[][] lines, int w, int h, byte[] pixels)> busy; string loading = "";
    public string Error; // the last one that did not work, for a note
    public string[] Names { get; private set; } = new string[0];
    public string Folder;

    public Drawing Get(string name) => name != null && done.TryGetValue(name, out var d) ? d.it : null;

    Dictionary<string, string> Files()
    {
        var all = new Dictionary<string, string>();
        if (Directory.Exists(Folder)) foreach (var f in Directory.GetFiles(Folder).OrderBy(f => f)) if (Path.GetExtension(f).ToLowerInvariant() is var e && (e == ".txt" || Pictures.KINDS.Contains(e))) all.TryAdd(Path.GetFileNameWithoutExtension(f).ToLowerInvariant().Trim(), f);
        foreach (var own in Blocky.IDEAS) all.Remove(own.name);
        return all;
    }

    // Look for new and changed files, one at a time.
    public void Update()
    {
        if (busy is { IsCompleted: true })
        {
            string name = loading;
            if (busy.IsFaulted) { Error = busy.Exception.InnerException.Message; Debug.LogException(busy.Exception); }
            else
            {
                var r = busy.Result; var d = new Drawing(r.lines) { width = 2.6 };
                if (r.pixels != null) { double k = PAPER / Math.Max(r.w, r.h); d.w = r.w * k; d.h = r.h * k; d.color = new Texture2D(r.w, r.h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp }; d.color.SetPixelData(r.pixels, 0); d.color.Apply(true); }
                Put(name, r.file, r.at, d);
            }
            busy = null;
        }
        if (busy != null) return;
        var files = Files(); Names = files.Keys.ToArray();
        foreach (var gone in done.Keys.Where(n => !files.ContainsKey(n)).ToArray()) { if (Get(gone)?.color is { } c) UnityEngine.Object.Destroy(c); done.Remove(gone); }
        foreach (var (name, file) in files)
        {
            var at = File.GetLastWriteTimeUtc(file);
            if (done.TryGetValue(name, out var had) && had.file == file && had.at == at) continue;
            if (file.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) { var d = Read(File.ReadAllText(file)); if (d == null) Error = Path.GetFileName(file) + " is not a drawing. Look in the AI Guide how to write one."; Put(name, file, at, d); continue; }
            Put(name, file, at, null); loading = name; // a broken one is not tried again until it changes
            busy = Pictures.Load(file, 1000).ContinueWith(t => { var (_, w, h, px) = t.GetAwaiter().GetResult(); (px, w, h) = Crop(px, w, h); return (name, file, at, Trace(px, w, h), w, h, Colorful(px) ? px : null); });
            return;
        }
    }
    void Put(string name, string file, DateTime at, Drawing d) { if (Get(name)?.color is { } c) UnityEngine.Object.Destroy(c); done[name] = (file, at, d); }

    // ---------- from text ----------
    static readonly Regex SAID = new(@"^\s*drawing\s+([a-z0-9][a-z0-9 ]{0,29}?)\s*:\s*(.+)$", RegexOptions.IgnoreCase | RegexOptions.Multiline);

    // "drawing sun: ..." lines in an answer of an AI become files. An older one with that name is kept as .bak.
    public List<string> Keep(string text)
    {
        var kept = new List<string>();
        foreach (Match m in SAID.Matches(text))
        {
            string name = m.Groups[1].Value.ToLowerInvariant().Trim(), said = m.Groups[2].Value.Trim(), file = Path.Combine(Folder, name + ".txt");
            if (Read(said) == null || Blocky.IDEAS.Any(i => i.name == name) || Files().TryGetValue(name, out var had) && !had.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) continue; // your own picture goes first
            Directory.CreateDirectory(Folder);
            if (File.Exists(file) && File.ReadAllText(file).Trim() != said) File.Copy(file, file + ".bak", true);
            File.WriteAllText(file, said); kept.Add(name);
        }
        if (kept.Count > 0) Update();
        return kept;
    }

    public static Drawing Read(string text)
    {
        var lines = new List<V[]>(); var fills = new List<Color?>();
        foreach (var part in text.Split('/', '\n').Take(300))
        {
            var pts = new List<V>(); Color? fill = null;
            foreach (var word in part.Split(new[] { ' ', '\t', '\r' }, StringSplitOptions.RemoveEmptyEntries).Take(500))
            {
                if (word[0] == '#') { if (ColorUtility.TryParseHtmlString(word, out var c)) fill = c; continue; }
                var p = word.Split(',');
                if (p.Length != 2 || !Num(p[0], out var x) || !Num(p[1], out var y)) return null;
                pts.Add(((Math.Clamp(x, 0, 100) - 50) * PAPER / 100, (Math.Clamp(y, 0, 100) - 50) * PAPER / 100));
            }
            if (pts.Count < 2) continue;
            if (fill != null) pts.Add(pts[0]); // a colored shape is closed
            lines.Add(pts.ToArray()); fills.Add(fill);
        }
        return lines.Count == 0 ? null : new Drawing(lines.ToArray(), fills.ToArray()) { width = 3.4 };
        static bool Num(string s, out double n) => double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out n) && !double.IsNaN(n);
    }

    // ---------- from a picture ----------
    static bool Colorful(byte[] px)
    {
        int n = 0; for (int i = 0; i < px.Length; i += 4) if (px[i + 3] > 40 && Math.Max(px[i], Math.Max(px[i + 1], px[i + 2])) - Math.Min(px[i], Math.Min(px[i + 1], px[i + 2])) > 50) n++;
        return n > px.Length / 4 * 0.02;
    }

    // Without the empty space around it: everything like the corner of the picture.
    public static (byte[] px, int w, int h) Crop(byte[] px, int w, int h)
    {
        int l = w, r = -1, u = h, d = -1;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = (y * w + x) * 4, off = 0; for (int c = 0; c < 4; c++) off = Math.Max(off, Math.Abs(px[i + c] - px[c])); if (off > 40) { l = Math.Min(l, x); r = Math.Max(r, x); u = Math.Min(u, y); d = Math.Max(d, y); } }
        if (r < 0) return (px, w, h);
        int air = Math.Max(4, Math.Max(r - l, d - u) / 40); l = Math.Max(0, l - air); u = Math.Max(0, u - air); r = Math.Min(w - 1, r + air); d = Math.Min(h - 1, d + air);
        int nw = r - l + 1, nh = d - u + 1; var cut = new byte[nw * nh * 4]; for (int y = 0; y < nh; y++) Buffer.BlockCopy(px, ((u + y) * w + l) * 4, cut, y * nw * 4, nw * 4);
        return (cut, nw, nh);
    }

    // Where the picture is darker than around it there is a line. Those places are thinned to one pixel and followed.
    public static V[][] Trace(byte[] px, int pw, int ph)
    {
        double k = Math.Min(1, 240.0 / Math.Max(pw, ph)); int w = Math.Max(3, (int)(pw * k)), h = Math.Max(3, (int)(ph * k));
        var light = new double[w * h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) // smaller, on white paper
        {
            double sum = 0; int n = 0;
            for (int b = y * ph / h; b < Math.Max(y * ph / h + 1, (y + 1) * ph / h); b++) for (int a = x * pw / w; a < Math.Max(x * pw / w + 1, (x + 1) * pw / w); a++) { int i = (b * pw + a) * 4; double al = px[i + 3] / 255.0; sum += (px[i] * 0.3 + px[i + 1] * 0.59 + px[i + 2] * 0.11) / 255 * al + 1 - al; n++; }
            light[y * w + x] = sum / n;
        }
        var add = new double[(w + 1) * (h + 1)]; // sums, for the mean of any box
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) add[(y + 1) * (w + 1) + x + 1] = light[y * w + x] + add[y * (w + 1) + x + 1] + add[(y + 1) * (w + 1) + x] - add[y * (w + 1) + x];
        var on = new bool[w * h]; int R = Math.Max(4, Math.Max(w, h) / 24);
        for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++)
        {
            int l = Math.Max(0, x - R), r = Math.Min(w, x + R + 1), u = Math.Max(0, y - R), d = Math.Min(h, y + R + 1);
            on[y * w + x] = (add[d * (w + 1) + r] - add[u * (w + 1) + r] - add[d * (w + 1) + l] + add[u * (w + 1) + l]) / ((r - l) * (d - u)) - light[y * w + x] > 0.07;
        }
        Thin(on, w, h);

        int[] dx = { 1, 1, 0, -1, -1, -1, 0, 1 }, dy = { 0, 1, 1, 1, 0, -1, -1, -1 };
        int Near(int i) { int n = 0; for (int d = 0; d < 8; d++) if (on[i + dy[d] * w + dx[d]]) n++; return n; }
        List<V> Follow(int i)
        {
            var line = new List<V>(); int way = -1;
            while (true)
            {
                on[i] = false; line.Add((i % w, i / w)); int best = -1, turn = 9;
                for (int d = 0; d < 8; d++) if (on[i + dy[d] * w + dx[d]]) { int c = way < 0 ? d % 2 : Math.Min((d - way + 8) % 8, (way - d + 8) % 8); if (c < turn) { turn = c; best = d; } } // as straight on as possible
                if (best < 0) return line;
                way = best; i += dy[best] * w + dx[best];
            }
        }
        var found = new List<List<V>>();
        for (int pass = 0; pass < 2; pass++) for (int i = w + 1; i < w * (h - 1) - 1; i++) if (on[i] && (pass == 1 || Near(i) == 1)) { var line = Follow(i); if (line.Count > 1 && Far(line[0], line[^1]) < 2.9) line.Add(line[0]); found.Add(line); } // open ends first, then the rings

        double to = PAPER / Math.Max(w, h), room = 3600; // units of line he can draw in good time: the longest ones win
        var good = new List<V[]>();
        foreach (var line in found.Where(l => l.Count >= 6).OrderByDescending(l => l.Count)) { if (room < 0) break; room -= line.Count * to; good.Add(Simple(Smooth(line), 0.45).Select(p => new V((p.x + 0.5 - w / 2.0) * to, (p.y + 0.5 - h / 2.0) * to)).ToArray()); }
        if (good.Count == 0) throw new Exception("No lines found in a drawing. Try one with darker lines.");
        return Order(good);
    }

    static void Thin(bool[] on, int w, int h) // Zhang and Suen
    {
        var off = new List<int>(); bool more = true; int[] at = { -w, -w + 1, 1, w + 1, w, w - 1, -1, -w - 1 }; var p = new bool[8];
        while (more)
        {
            more = false;
            for (int step = 0; step < 2; step++)
            {
                off.Clear();
                for (int i = w + 1; i < w * (h - 1) - 1; i++)
                {
                    if (!on[i]) continue; int n = 0, c = 0;
                    for (int j = 0; j < 8; j++) if (p[j] = on[i + at[j]]) n++;
                    for (int j = 0; j < 8; j++) if (!p[j] && p[(j + 1) % 8]) c++;
                    if (n is >= 2 and <= 6 && c == 1 && (step == 0 ? !(p[0] && p[2] && p[4]) && !(p[2] && p[4] && p[6]) : !(p[0] && p[2] && p[6]) && !(p[0] && p[4] && p[6]))) off.Add(i);
                }
                foreach (int i in off) on[i] = false; more |= off.Count > 0;
            }
        }
    }

    static List<V> Smooth(List<V> p) => p.Select((q, i) => i == 0 || i == p.Count - 1 ? q : new V((p[i - 1].x + q.x * 2 + p[i + 1].x) / 4, (p[i - 1].y + q.y * 2 + p[i + 1].y) / 4)).ToList();
    static List<V> Simple(List<V> p, double off) // fewer points, same line (Douglas and Peucker)
    {
        var keep = new bool[p.Count]; keep[0] = keep[^1] = true; var todo = new Stack<(int, int)>(); todo.Push((0, p.Count - 1));
        while (todo.Count > 0)
        {
            var (a, b) = todo.Pop(); double far = off; int at = -1; double l = Far(p[a], p[b]);
            for (int i = a + 1; i < b; i++) { double d = l < 1e-6 ? Far(p[a], p[i]) : Math.Abs((p[b].x - p[a].x) * (p[a].y - p[i].y) - (p[a].x - p[i].x) * (p[b].y - p[a].y)) / l; if (d > far) { far = d; at = i; } }
            if (at >= 0) { keep[at] = true; todo.Push((a, at)); todo.Push((at, b)); }
        }
        return p.Where((_, i) => keep[i]).ToList();
    }
    static V[][] Order(List<V[]> left) // always go on with the nearest one, from either end
    {
        var all = new List<V[]>(); V at = (-PAPER / 2, -PAPER / 2);
        while (left.Count > 0)
        {
            var next = left.OrderBy(l => Math.Min(Far(at, l[0]), Far(at, l[^1]))).First(); left.Remove(next);
            if (Far(at, next[^1]) < Far(at, next[0])) Array.Reverse(next);
            all.Add(next); at = next[^1];
        }
        return all.ToArray();
    }
    public static double Far(V a, V b) => Math.Sqrt((a.x - b.x) * (a.x - b.x) + (a.y - b.y) * (a.y - b.y));
}
