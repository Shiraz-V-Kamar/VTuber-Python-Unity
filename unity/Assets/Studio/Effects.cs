// Backdrop, particles and one-shot effects. Same units as Character.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

public struct Box { public double w, top, bottom; } // edges of the picture

public class Effects
{
    class Part { public string kind; public double x, y, vx, vy, life, r, age, spin; public bool front; }

    // What each mood adds on its own: particles per second, by kind.
    static readonly Dictionary<string, (string kind, double rate)[]> MOOD_FX = new()
    {
        ["calm"] = new[] { ("ember", 5.0), ("smoke", 2.0) }, ["joy"] = new[] { ("spark", 16.0) },
        ["smug"] = new[] { ("ember", 9.0), ("smoke", 4.0) }, ["rage"] = new[] { ("flame", 75.0), ("ember", 45.0) },
        ["sad"] = new[] { ("rain", 70.0), ("smoke", 3.0) }, ["shock"] = new (string, double)[0],
        ["love"] = new[] { ("heart", 9.0), ("spark", 4.0) }, ["void"] = new[] { ("shadow", 26.0), ("ember", 12.0) },
    };

    const double TAU = Math.PI * 2;
    static double Rand(double a, double b) => a + UnityEngine.Random.value * (b - a);
    static bool Chance(double p) => UnityEngine.Random.value < p;

    static Part Make(string kind, Box b)
    {
        double a = Rand(0, TAU), x = Rand(-260, 260);
        return kind switch
        {
            "ember" => new Part { x = Rand(-b.w, b.w), y = b.bottom, vx = Rand(-15, 15), vy = Rand(-150, -60), life = Rand(3, 6), r = Rand(2, 5), front = Chance(0.35) },
            "smoke" => new Part { x = Rand(-b.w, b.w), y = Rand(b.bottom - 260, b.bottom), vx = Rand(-22, 22), vy = Rand(-40, -12), life = Rand(4, 7), r = Rand(120, 240) },
            "shadow" => new Part { x = Math.Cos(a) * 170, y = Math.Sin(a) * 200 + 60, vx = Math.Cos(a) * 60, vy = Math.Sin(a) * 40 - 90, life = Rand(1, 2.2), r = Rand(50, 120) },
            "flame" => new Part { x = x, y = Rand(200, 480), vx = -x * 0.25, vy = Rand(-430, -230), life = Rand(0.6, 1.3), r = Rand(45, 100) },
            "spark" => new Part { x = Rand(-b.w, b.w), y = Rand(b.top, 300), vy = Rand(-25, -5), life = Rand(0.8, 1.8), r = Rand(6, 17), front = Chance(0.4) },
            "rain" => new Part { x = Rand(-b.w - 150, b.w), y = b.top - 30, vx = 90, vy = Rand(1100, 1500), life = 1.2, r = Rand(18, 38), front = Chance(0.25) },
            _ => new Part { x = Rand(-330, 330), y = Rand(80, 420), vx = Rand(-20, 20), vy = Rand(-140, -70), life = Rand(1.8, 3), r = Rand(9, 24), front = Chance(0.5), spin = a },
        };
    }

    List<Part> parts = new();
    readonly Dictionary<string, double> debt = new(), shots = new(); // shots: name -> seconds since it fired
    List<V[]> bolts = new();
    V? from;

    static V[] Bolt(double x, double y, double angle, double length)
    {
        var p = new List<V> { (x, y) };
        double c = Math.Cos(angle), s = Math.Sin(angle);
        for (double go = 0; go < length;) { double f = Rand(35, 80), o = Rand(-55, 55); go += f; x += c * f - s * o; y += s * f + c * o; p.Add((x, y)); }
        return p.ToArray();
    }

    // at: where it starts, e.g. a hand. Without it, effects start at the head.
    public void Fire(string name, V? at = null)
    {
        double x = at?.x ?? 0, y = at?.y ?? 0;
        shots[name] = 0;
        if (name == "lightning")
        {
            from = at;
            bolts = (at != null ? new[] { -2.8, -2.2, -1.57, -0.94, -0.34 }.Select(a => Bolt(x, y, a + Rand(-0.2, 0.2), Rand(300, 620)))
                : new[] { -1, 1 }.Select(d => Bolt(d * Rand(230, 420), -420, Math.PI / 2, 920))).ToList();
        }
        if (name == "hearts") for (int i = 0; i < 34; i++)
        {
            double a = Rand(-Math.PI, 0), v = Rand(90, 420); bool heart = i % 2 == 1;
            parts.Add(new Part { kind = heart ? "heart" : "spark", x = x, y = y, vx = Math.Cos(a) * v, vy = Math.Sin(a) * v, r = heart ? Rand(10, 24) : Rand(8, 20), life = Rand(0.8, 1.8), front = true, spin = Rand(0, TAU) });
        }
        if (name == "burst") for (int i = 0; i < 46; i++)
        {
            double a = Rand(0, TAU), v = Rand(200, 620); bool ember = i % 3 == 0;
            parts.Add(new Part { kind = ember ? "ember" : "shadow", x = x + Math.Cos(a) * (at != null ? 30 : 90), y = y + Math.Sin(a) * (at != null ? 30 : 110), vx = Math.Cos(a) * v, vy = Math.Sin(a) * v, r = ember ? Rand(3, 7) : Rand(70, 160), life = Rand(0.6, 1.5), front = ember });
        }
    }

    // 1 when fired, falling to 0 after `sec`
    public double Pulse(string name, double sec) => shots.TryGetValue(name, out var a) && a < sec ? 1 - a / sec : 0;

    public double Since(string name) => shots.GetValueOrDefault(name, 1e9);

    public void Update(double dt, string mood, double amount, Box box)
    {
        foreach (var k in shots.Keys.ToArray()) shots[k] += dt;
        foreach (var (kind, rate) in MOOD_FX[mood])
        {
            double d = debt.GetValueOrDefault(kind) + rate * amount * dt;
            for (; d >= 1; d--) { var p = Make(kind, box); p.kind = kind; parts.Add(p); }
            debt[kind] = d;
        }
        foreach (var p in parts) { p.age += dt; p.x += p.vx * dt; p.y += p.vy * dt; }
        parts.RemoveAll(p => p.age >= p.life);
    }

    // Dark room: soft light, a ring behind the head.
    public void Room(Pen pen, Box box, Color rgb, double t)
    {
        pen.Radial((0, 20), 60, Math.Max(box.w, 560) * 1.15, "#2c2236", "#15101c", "#060509");
        pen.Glow((0, -40), 430, rgb, 0.2 + Math.Sin(t * 0.9) * 0.03);
        pen.Arc((0, -40), 292); pen.Stroke(Character.With(rgb, 0.5), 3);
        pen.Arc((0, -40), 314); pen.Dash = (2, 21, t * 9); pen.Stroke(Character.With(rgb, 0.22), 12); pen.Dash = null;
    }

    static readonly Color WARM = new(1, 225 / 255f, 215 / 255f), FIRE = new(1, 190 / 255f, 120 / 255f), SMOKE = new(92 / 255f, 78 / 255f, 112 / 255f), SHADOW = new(8 / 255f, 3 / 255f, 14 / 255f);

    public void Draw(Pen pen, bool front, Color rgb)
    {
        pen.Save();
        foreach (var p in parts)
        {
            if (p.front != front) continue;
            double k = p.age / p.life, a = Math.Min(1, k * 5) * (1 - k);
            pen.Add = p.kind != "smoke" && p.kind != "shadow";
            if (p.kind == "ember") { double x = p.x + Math.Sin(p.age * 3 + p.r) * 12; pen.Glow((x, p.y), p.r * 5, rgb, a * 0.7); pen.Glow((x, p.y), p.r * 1.4, WARM, a); }
            else if (p.kind == "smoke") pen.Glow((p.x, p.y), p.r * (0.7 + k), SMOKE, a * 0.2);
            else if (p.kind == "shadow") pen.Glow((p.x, p.y), p.r * (0.6 + k), SHADOW, a * 0.85);
            else if (p.kind == "flame") { pen.Glow((p.x, p.y), p.r * (1.1 - k * 0.7), rgb, a * 0.5); pen.Glow((p.x, p.y), p.r * 0.4 * (1 - k), FIRE, a * 0.5); }
            else if (p.kind == "rain") { pen.M((p.x, p.y)).L((p.x + p.r * 0.07, p.y + p.r)); pen.Stroke(new Color(150 / 255f, 175 / 255f, 220 / 255f, (float)(0.4 * Math.Min(1, p.age * 9))), 2); }
            else if (p.kind == "heart") { pen.Add = false; pen.Alpha = Math.Min(1, a * 2); Character.HeartPath(pen, (p.x + Math.Sin(p.age * 3 + p.spin) * 14, p.y), p.r); pen.Paint(rgb, "#1a0610", 2.5); pen.Alpha = 1; }
            else if (p.kind == "spark")
            {
                double r = p.r * Math.Sin(k * Math.PI);
                pen.New();
                for (int i = 0; i < 8; i++) { double q = i % 2 == 1 ? r * 0.2 : r, an = i * Math.PI / 4; pen.L((p.x + Math.Cos(an) * q, p.y + Math.Sin(an) * q)); }
                pen.Fill(new Color(1, 235 / 255f, 225 / 255f, (float)Math.Min(1, a * 1.4))); pen.Glow((p.x, p.y), r * 2.4, rgb, a * 0.6);
            }
        }
        double z = Pulse("lightning", 0.7);
        if (front == (from != null) && z > 0 && (z > 0.75 || Chance(z))) // from a hand: in front of the body
        {
            pen.Add = true;
            pen.Glow(from ?? (0, -40), from != null ? 330 : 640, rgb, z * 0.65);
            foreach (var bolt in bolts)
            {
                pen.New(); foreach (var q in bolt) pen.L(q);
                pen.Stroke(Character.With(rgb, z * 0.3), 22); pen.Stroke(Character.With(rgb, z * 0.8), 9); pen.Stroke(new Color(1, 0.96f, 0.98f, (float)z), 3.5);
            }
        }
        pen.Restore();
    }

    // Shock lines pointing at the head.
    public void Lines(Pen pen, double power, Box box, double t)
    {
        if (power < 0.02) return;
        double step = Math.Floor(t * 12), far = Math.Max(box.w, box.bottom) * 1.6; // redraw 12 times a second, like hand animation
        pen.New();
        for (int i = 0; i < 54; i++)
        {
            double j = Math.Abs(Math.Sin(i * 91.7 + step * 47.3)), a = (i + j * 0.7) / 54 * TAU, near = 330 + j * 130, w = 0.004 + j * 0.011;
            pen.Move((Math.Cos(a) * near, Math.Sin(a) * near)).L((Math.Cos(a - w) * far, Math.Sin(a - w) * far)).L((Math.Cos(a + w) * far, Math.Sin(a + w) * far));
        }
        pen.Fill(new Color(235 / 255f, 228 / 255f, 245 / 255f, (float)(0.8 * power)));
    }

    // Torn, shifted strips for Post.shader: top, height, shift. Returns how many.
    public static int Glitch(Vector4[] strips, double power)
    {
        int n = 0;
        if (power >= 0.02) for (int i = 0; i < 12 * power; i++) strips[n++] = new Vector4((float)Rand(0, 0.95), (float)Rand(0.006, 0.07), (float)(Rand(-0.06, 0.06) * power));
        return n;
    }
}
