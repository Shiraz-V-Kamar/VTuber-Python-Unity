// Hands and arms: 21 tracked points per hand -> gloves, claws and sleeves. Same units as Character.cs.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static Mapping;

public struct P3
{
    public double x, y, z;
    public P3(double x, double y, double z = 0) { this.x = x; this.y = y; this.z = z; }
    public static implicit operator V(P3 p) => new(p.x, p.y);
}

public class HandSide
{
    public double up, seen = double.NegativeInfinity, since;
    public P3[] goal, pts;
    public string sign, held, fired;
}

public class FoundHand { public bool left; public P3[] points; public string sign; }

public class Hands
{
    const double SIGN_HOLD = 300, SIGN_REST = 500; // ms a sign must stay to fire / be gone to fire again
    const double HOLD = 450; // ms a hand may vanish (fast moves blur) before the arm drops

    public readonly HandSide left = new(), right = new();
    HandSide[] Sides => new[] { left, right };

    static double Dist(V p, V q) => Math.Sqrt((p.x - q.x) * (p.x - q.x) + (p.y - q.y) * (p.y - q.y));
    static V Lerp(V p, V q, double t) => (Mix(p.x, q.x, t), Mix(p.y, q.y, t));

    // Where the face is in the picture, and how many character units one pixel is worth.
    public static (double x, double y, double unit) FaceFrame(Func<int, V> at)
    {
        V top = at(10), chin = at(152);
        double size = Math.Max(Dist(top, chin) / 300, Dist(at(234), at(454)) / 250); // the larger one: a turned face looks narrow
        return ((top.x + chin.x) / 2, (top.y + chin.y) / 2, 1 / Math.Max(size, 1e-3));
    }

    // Camera points of one hand (pixels) -> character units, measured from the head.
    // Near the face the distance is true (a hand on the chin lands on the chin). Farther out it
    // shrinks, because the character has a big head and short arms compared with a person.
    public static P3[] Place(P3[] points, (double x, double y, double unit) f)
    {
        var all = points.Select(p => new P3((p.x - f.x) * f.unit, (p.y - f.y) * f.unit + 25, p.z * f.unit)).ToArray();
        V palm = Lerp(all[0], all[9], 0.6);
        double d = Math.Sqrt(palm.x * palm.x + palm.y * palm.y), k = d > 200 ? (200 + (d - 200) * 0.68) / d : 1;
        double size = Math.Max(Dist(all[0], all[9]), Dist(all[5], all[17]) * 1.2);
        double cx = palm.x * k, cy = Math.Min(palm.y * k, 250 + (palm.y * k - 250) * 0.7); // lift chest-high hands into the frame
        double s = Math.Min(0.92, 175 / Math.Max(size, 1)); // a hand pushed at the lens must not fill the frame
        return all.Select(p => new P3(cx + (p.x - palm.x) * s, cy + (p.y - palm.y) * s, p.z * s)).ToArray();
    }

    // The tracker shrinks its picture to 192 px, so hands of a person far from the camera vanish.
    // Give it a square around the body instead. The square stays put until the person really moves.
    public static (double x, double y, double side) Window((double x, double y, double side) old, (double x, double y, double unit) f, double w, double h)
    {
        double side = Math.Min(2700 / f.unit, w), x = Clamp(f.x - side / 2, 0, w - side);
        double y = side >= h ? (h - side) / 2 : Clamp(f.y - side * 0.3, 0, h - side);
        bool moved = old.side == 0 || Math.Abs(old.side - side) > side * 0.15 || Dist((old.x, old.y), (x, y)) > side * 0.12;
        return moved ? (x, y, side) : old;
    }

    // "fist", "palm", "peace" or null. world: the tracker's 21 points in metres, so a tilted hand still reads right.
    // Only a hand held upright counts: hands that rest, or wave about while talking, should set off nothing.
    public static string ReadSign(P3[] w)
    {
        double D(int a, int b) => Math.Sqrt(Math.Pow(w[a].x - w[b].x, 2) + Math.Pow(w[a].y - w[b].y, 2) + Math.Pow(w[a].z - w[b].z, 2));
        double palm = D(0, 9);
        if (w[0].y - w[9].y < palm * 0.7) return null; // y grows downward
        var reach = new[] { 5, 9, 13, 17 }.Select(k => D(k + 3, 0) / D(k + 1, 0)).ToArray(); // fingertip against middle joint
        bool Open(int i) => reach[i] > 1.25;
        bool Shut(int i) => reach[i] < 1.05;
        if (Shut(0) && Shut(1) && Shut(2) && Shut(3)) return D(4, 5) > palm * 0.5 ? null : "fist"; // thumb out = thumbs up
        if (Open(0) && Open(1) && Shut(2) && Shut(3)) return D(8, 12) > palm * 0.25 ? "peace" : null;
        bool facing = Math.Abs(w[5].x - w[17].x) > palm * 0.3; // flat to the camera, not edge-on
        return reach.All(r => r > 1.25) && D(4, 5) > palm * 0.4 && facing ? "palm" : null;
    }

    // The tracker's left/right guess is often wrong for thin or blurred hands, so it is only one of three hints.
    public void See(List<FoundHand> found, double now)
    {
        double Cost(bool l, FoundHand f)
        {
            var h = l ? left : right;
            double x = f.points[0].x * (l ? 1 : -1); // own left = right of the picture
            return Math.Max(0, -x) + (f.left == l ? 0 : 120) + (now - h.seen < HOLD ? Math.Min(400, Dist(f.points[0], h.goal[0])) : 150);
        }
        void Put(bool l, FoundHand f) { var h = l ? left : right; h.goal = f.points; h.seen = now; h.sign = f.sign; }
        left.sign = right.sign = null; // a hand not seen makes no sign
        if (found.Count == 0) return;
        var a = found[0];
        if (found.Count == 1) { Put(Cost(true, a) <= Cost(false, a), a); return; }
        var b = found[1];
        bool straight = Cost(true, a) + Cost(false, b) <= Cost(true, b) + Cost(false, a);
        Put(true, straight ? a : b); Put(false, straight ? b : a);
    }

    public void Update(double now, double dt)
    {
        foreach (var h in Sides)
        {
            bool on = now - h.seen < HOLD;
            if (on && (h.up < 0.03 || h.pts == null)) h.pts = (P3[])h.goal.Clone(); // fresh hand: start in place
            h.up = Ease(h.up, on ? 1 : 0, dt, on ? 0.09 : 0.2);
            if (on) for (int i = 0; i < 21; i++) h.pts[i] = new P3(Ease(h.pts[i].x, h.goal[i].x, dt, 0.045), Ease(h.pts[i].y, h.goal[i].y, dt, 0.045), Ease(h.pts[i].z, h.goal[i].z, dt, 0.045));
        }
    }

    // Signs that were just made, and where from the head. One sign fires once, however long it is held.
    public List<(string sign, V at)> NewSigns(double now)
    {
        var made = new List<(string, V)>();
        foreach (var h in Sides)
        {
            var sign = now - h.seen < 200 ? h.sign : null;
            if (sign != h.held) { h.held = sign; h.since = now; }
            double kept = now - h.since;
            if (sign != null && sign != h.fired && kept >= SIGN_HOLD) { h.fired = sign; made.Add((sign, h.pts != null ? h.pts[9] : h.goal[9])); }
            if (sign == null && kept >= SIGN_REST) h.fired = null;
        }
        return made;
    }

    static readonly int[][] FINGERS = { new[] { 1, 2, 3, 4 }, new[] { 5, 6, 7, 8 }, new[] { 9, 10, 11, 12 }, new[] { 13, 14, 15, 16 }, new[] { 17, 18, 19, 20 } };
    static readonly double[] THICK = { 1.08, 1, 1.02, 0.97, 0.84 };

    public void Draw(Pen pen, V head, V body, Look outfit, string skinColor, Color rgb, double t)
    {
        const string INK = Character.INK;
        string look = outfit.glove, sleeve = outfit.sleeve;
        Brush cloth0 = Character.Tint(outfit.b[0], rgb), cloth1 = Character.Tint(outfit.b[1], rgb);
        Brush R(double a = 1) => Character.With(rgb, a);
        Brush Black(double a) => Character.With(Color.black, a);
        void Line(Brush color, double width, params V[] p) { pen.New(); foreach (var q in p) pen.L(q); pen.Stroke(color, width); }
        void Shape(V[] p, Brush fill, Brush stroke = default, double width = 3) { pen.New(); foreach (var q in p) pen.L(q); pen.Z(); if (stroke.on) pen.Stroke(stroke, width); if (fill.on) pen.Fill(fill); }
        void Dot(V p, double r, Brush color) { pen.Arc(p, r); pen.Fill(color); }

        foreach (var (h, d) in new[] { (right, -1), (left, 1) })
        {
            if (h.pts == null || h.up < 0.02) continue;
            double drop = Math.Pow(1 - h.up, 1.5) * 900; // comes up from below the frame
            var P = h.pts.Select(p => new P3(p.x + head.x, p.y + head.y + drop, p.z)).ToArray();
            V wrist = P[0];
            double size = Math.Max(Dist(P[0], P[9]), Dist(P[5], P[17]) * 1.2), w = size * 0.23;

            // ---- arm: the elbow hangs down and outward, and is pulled along by the hand ----
            V S = (d * 246 + body.x, 408 + body.y);
            V elbow = (S.x + d * 62 + (wrist.x - S.x) * 0.35, S.y + 290 + Math.Min(0, wrist.y - S.y) * 0.3 + drop * 0.2);
            V mid = Lerp(P[0], P[9], 0.12); // sleeve covers the wrist
            double len = Math.Max(Dist(elbow, mid), 1), ux = (mid.x - elbow.x) / len, uy = (mid.y - elbow.y) / len, nx = -uy, ny = ux;
            double cuff = Clamp(w * 1.75, 34, 62), wide = 55;
            V At(double along, double o) => (elbow.x + ux * along + nx * o, elbow.y + uy * along + ny * o);

            // upper arm: same color as the coat and no line across the shoulder, so the two melt together
            double ul = Math.Max(Dist(S, elbow), 1), ox = -(elbow.y - S.y) / ul * d, oy = (elbow.x - S.x) / ul * d; // points to the outer side
            V Up(double k, double o) { V q = Lerp(S, elbow, k); return (q.x - ox * o, q.y - oy * o); }
            double from = sleeve == "cyber" ? 0.2 : 0.05; // below the shoulder plate
            Shape(new[] { Up(from, -48), Up(from, 46), Up(1, 56), Up(1, -56) }, pen.Fade(230, 640, cloth0, cloth1));
            Dot(elbow, 57, INK); Dot(elbow, 54, cloth1);
            Line(INK, 5, Up(from + 0.16, -49), Up(1, -56)); Line(INK, 5, Up(from, 48), Up(1, 56));
            Line(R(0.5), 3, Up(from + 0.05, 51), Up(0.95, 59));

            // ---- hand ----
            string skin = look == "bone" ? "#1d1a22" : look == "cyber" ? "#26242c" : skinColor;
            double palmZ = (P[0].z + P[5].z + P[17].z) / 3;
            void Finger(int[] joints, int i)
            {
                V q0 = P[joints[0]], q1 = P[joints[1]], q2 = P[joints[2]], tip = P[joints[3]];
                var q = new[] { q0, q1, q2, tip };
                double fw = w * THICK[i], l = Math.Max(Dist(q2, tip), 1), vx = (tip.x - q2.x) / l, vy = (tip.y - q2.y) / l;
                // claw / nail
                double far = fw * (look == "bone" ? 1.15 : 0.35), rx = tip.x - vx * fw * 0.1, ry = tip.y - vy * fw * 0.1;
                Shape(new V[] { (rx - vy * fw * 0.42, ry + vx * fw * 0.42), (tip.x + vx * far, tip.y + vy * far), (rx + vy * fw * 0.42, ry - vx * fw * 0.42) }, look == "bone" ? R() : skin, INK, 6);
                Line(INK, fw + 8, q); Line(skin, fw, q);
                for (int k = 0; k < 3; k++)
                {
                    V a = Lerp(q[k], q[k + 1], 0.2), b = Lerp(q[k], q[k + 1], 0.8);
                    if (look == "bone") { Line("#e4dad8", fw * 0.34, a, b); Dot(a, fw * 0.27, "#e4dad8"); Dot(b, fw * 0.27, "#e4dad8"); }
                    else if (look == "cyber") { Line("#4a4752", fw * 0.62, a, b); if (k > 0) Dot(q[k], fw * 0.2, R()); }
                    else Line(Character.With(Color.white, 0.22), fw * 0.25, Lerp(a, b, 0.1), b);
                }
            }
            var order = FINGERS.Select((j, i) => (j, i, z: (P[j[1]].z + P[j[2]].z + P[j[3]].z) / 3 - palmZ)).OrderByDescending(f => f.z).ToArray(); // far ones first
            foreach (var f in order) if (f.z > size * 0.22) Finger(f.j, f.i);

            double px = P[9].x - wrist.x, py = P[9].y - wrist.y, pl = Math.Max(Math.Sqrt(px * px + py * py), 1);
            V Heel(double o) => (wrist.x - py / pl * o * w * 0.85, wrist.y + px / pl * o * w * 0.85);
            // the wrist corner nearest the thumb goes next to the thumb
            int flip = Dist(Heel(1), P[1]) < Dist(Heel(-1), P[1]) ? 1 : -1;
            var palm = new[] { Heel(flip), P[1], P[5], P[9], P[13], P[17], Heel(-flip) };
            Shape(palm, default, INK, w * 0.7 + 8); Shape(palm, skin, skin, w * 0.7);
            if (look != "skin") foreach (int j in new[] { 5, 9, 13, 17 })
            {
                V a = Lerp(wrist, P[j], 0.34), b = Lerp(wrist, P[j], 0.86);
                if (look == "bone") { Line("#cfc4c4", w * 0.3, a, b); Dot(b, w * 0.24, "#cfc4c4"); } else Line(R(0.85), w * 0.13, a, b);
            }
            if (look == "cyber") { V c = Lerp(wrist, P[9], 0.6); Dot(c, w * 0.42, "#0b0b10"); Dot(c, w * 0.24, R()); pen.Glow(c, w * 2.4, rgb, 0.4 + Math.Sin(t * 3) * 0.1); }
            foreach (var f in order) if (f.z <= size * 0.22) Finger(f.j, f.i);

            // ---- forearm sleeve, over the wrist ----
            Shape(new[] { At(-20, -wide), At(len, -cuff), At(len, cuff), At(-20, wide) }, pen.Linear(At(0, -wide), At(0, wide), cloth1, look == "cyber" ? "#3a3840" : cloth0, cloth1, 0.45), INK, 8);
            foreach (double k in new[] { 0.35, 0.55 }) Line(Black(0.4), 4, At(len * k, wide * -0.7), At(len * k + 14, -8)); // folds
            Line(R(0.5), 3, At(0, d * -wide * 0.98), At(len, d * -cuff * 0.98));
            if (sleeve == "cyber")
            {
                Line(R(0.35), 14, At(len - 16, -cuff), At(len - 16, cuff)); Line(R(), 5, At(len - 16, -cuff), At(len - 16, cuff));
                Line(R(), 3.5, At(len * 0.3, 0), At(len - 40, 0));
            }
            else if (sleeve == "street")
            {
                Shape(new[] { At(len - 24, -cuff - 3), At(len + 4, -cuff + 3), At(len + 4, cuff - 3), At(len - 24, cuff + 3) }, "#38333f", INK, 6); // ribbed cuff
                for (int i = -2; i <= 2; i++) Line(Black(0.45), 3, At(len - 20, i * cuff * 0.36), At(len, i * cuff * 0.34));
                Line(R(), 5, At(len - 38, -cuff), At(len - 38, cuff));
            }
            else
            {
                Shape(new[] { At(len - 34, -cuff - 5), At(len + 8, -cuff - 13), At(len + 8, cuff + 13), At(len - 34, cuff + 5) }, cloth0, INK, 6); // flared cuff
                Line(R(), 3.5, At(len + 2, -cuff - 9), At(len + 2, cuff + 9));
            }
        }
    }
}
