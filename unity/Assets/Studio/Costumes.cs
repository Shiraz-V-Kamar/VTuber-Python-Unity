// Other clothes. They go over his jacket, so every pose works in them.
using System;
using System.Collections.Generic;
using System.Linq;
using static Mapping;
using UnityEngine;

public partial class Blocky
{
    public static readonly string[] COSTUMES = { "jacket", "black denim", "hoodie", "leather", "long coat", "artist", "genin", "chunin", "hokage", "akatsuki", "jonin", "jonin black", "anbu", "anbu black", "sage", "sage black" };
    public string Costume = "jacket";
    public static readonly string[] SHOES = { "match outfit", "white sneakers", "black sneakers", "red high tops", "boots", "ninja sandals", "cat slippers" };
    public string Shoes = SHOES[0];
    public static readonly (string name, string color)[] SPECS = { ("black", "#18181c"), ("silver", "#c3c8d2"), ("white", "#ece6f2"), ("gold", "#d9a53a"), ("red", "#c8202f"), ("brown", "#6b3f24") };
    public static readonly string[] FRAMES = { "square", "round", "thin" };
    public string Specs = "black", Frame = "square"; public bool Hat; double hatK;
    public static bool Ninja(string costume) => costume is "genin" or "chunin" or "jonin" or "jonin black" or "sage" or "sage black"; // these come with the headband
    static readonly V[] ROUND = Enumerable.Range(0, 14).Select(i => new V(1 + Math.Cos(i * Math.PI / 7) * 36, -2 + Math.Sin(i * Math.PI / 7) * 36)).ToArray();
    const string GREEN = "#5a8236", GREEN_D = "#3f7020";

    (Brush up, Brush low, Brush cuff) Sleeves(int d) => Costume switch
    {
        "black denim" => ("#19191b", d > 0 ? "#1e1e21" : "#252528", "#121214"), "hoodie" => ("#3a3a3f", d > 0 ? "#3f3f45" : "#46464c", "#2a2a2e"), "leather" => ("#17161d", d > 0 ? "#1f1e24" : "#2a2930", "#0c0b10"),
        "long coat" => ("#232326", d > 0 ? "#28282c" : "#303035", "#17171a"), "genin" => ("#18181c", d > 0 ? "#d0641f" : "#e0702a", "#18181c"), "chunin" => ("#232327", d > 0 ? "#26262a" : "#303035", "#18181c"), "hokage" => (WHITE, d > 0 ? "#26262a" : "#303035", "#18181c"),
        "jonin" => ("#232327", d > 0 ? "#26262a" : "#303035", "#18181c"), "jonin black" => ("#1a1a1d", d > 0 ? "#1e1e21" : "#28282c", "#121214"), "anbu" or "anbu black" => (SKIN, d > 0 ? "#1a1a1d" : "#232327", "#121214"),
        "sage" => ("#e0702a", d > 0 ? "#18181c" : "#232327", "#121214"), "sage black" => ("#232327", d > 0 ? "#1a1a1d" : "#232327", "#121214"),
        "akatsuki" => ("#161518", d > 0 ? "#1a191c" : "#222126", "#b01e30"), _ => ("#29292d", d > 0 ? "#2e2e33" : "#36363b", "#1c1c1f"),
    };

    void Dress(Func<double, double, V> B, V sc, Color rgb)
    {
        V[] P(double d, params double[] n) => Pts(n).Select(q => B(q.x * d, q.y)).ToArray();
        void Dot(double x, double y, double r, Brush c) { pen.Arc(B(x, y), r); pen.Fill(c); }
        void Body(Brush main, Brush dark, double shade = 46) { Fill(JACKET.Select(q => B(q.x, q.y)), main, 12); Facet(B(shade, 0).x, dark, -14); }
        void Hem(Brush c) => Fill(P(1, -98, 242, 98, 242, 98, 258, -98, 258), c, 5);
        void Cords() { foreach (int d in new[] { -1, 1 }) { V a = B(d * 15, 136), e = (B(d * 16, 200).x + sc.x * 1.1, B(0, d > 0 ? 204 : 194).y + sc.y * 0.7); Fill(new V[] { (a.x - 4.5, a.y), (a.x + 4.5, a.y), (e.x + 4.5, e.y), (e.x - 4.5, e.y) }, rgb, 2); Fill(new V[] { (e.x - 7, e.y - 4), (e.x + 7, e.y - 4), (e.x + 7, e.y + 14), (e.x - 7, e.y + 14) }, WHITE, 3); } }
        void Skirt(Brush main, Brush dark, double low, double open) { foreach (int d in new[] { -1, 1 }) Fill(P(d, open, 236, 98, 236, 108, low, open + 16, low), d > 0 ? dark : main, 6); }
        const string RED = "#c8202f";
        void Pouch() { Fill(P(-1, 7, 280, 80, 280, 79, 300, 9, 300), WHITE, 2); Fill(P(-1, 34, 268, 72, 268, 72, 308, 34, 308), "#3b3b41", 5); Fill(P(-1, 34, 268, 72, 268, 72, 284, 34, 284), "#4f4f56", 4); Dot(-53, 284, 3.5, "#c9cedb"); }
        switch (Costume)
        {
            case "black denim":
                Body("#19191b", "#121214"); Fill(P(1, -34, 116, 34, 116, 24, 258, -24, 258), "#4a4a50", 4);
                foreach (int d in new[] { -1, 1 }) { Fill(P(d, 30, 118, 40, 118, 32, 258, 20, 258), "#2c2c30", 2); Fill(P(d, 46, 166, 84, 164, 84, 194, 65, 204, 46, 195), d > 0 ? "#222225" : "#2c2c30", 4); Dot(d * 65, 191, 4, "#c9cedb"); Fill(P(d, 26, 112, 72, 108, 92, 136, 58, 156, 34, 140), d > 0 ? "#26262a" : "#333338", 6); }
                foreach (double y in new[] { 154.0, 190, 226 }) Dot(31, y, 4, "#c9cedb"); Hem("#121214"); Cords(); break;
            case "hoodie":
                Body("#3a3a3f", "#303035"); Fill(P(1, -56, 196, 56, 196, 72, 242, -72, 242), "#45454b", 7); Fill(P(1, -56, 196, -46, 196, -62, 242, -72, 242), "#2a2a2e", 3); Fill(P(1, 56, 196, 46, 196, 62, 242, 72, 242), "#26262a", 3);
                foreach (int d in new[] { -1, 1 }) Fill(P(d, 0, 122, 60, 106, 84, 126, 44, 154, 0, 162), d > 0 ? "#3f3f45" : "#4b4b52", 9);
                Fill(P(1, -30, 118, 30, 118, 0, 146), "#1c1c1f", 6); Hem("#2a2a2e"); Cords(); break;
            case "leather":
                Leather(B, false); break;
            case "long coat":
                Skirt("#232326", "#1b1b1e", 332, 6); Body("#232326", "#1b1b1e"); Fill(P(1, -36, 104, 36, 104, 22, 258, -22, 258), "#121214", 5); Fill(P(1, -36, 104, 36, 104, 38, 124, -38, 124), "#1a1a1d", 6);
                foreach (int d in new[] { -1, 1 }) { Fill(P(d, 30, 112, 74, 106, 96, 140, 66, 152, 74, 168, 26, 226), d > 0 ? "#2c2c30" : "#38383d", 5); Fill(P(d, 48, 226, 88, 222, 88, 232, 48, 236), "#3f3f45", 2); Dot(d * 32, 238, 5, "#6a6a72"); }
                break;
            case "akatsuki":
                Fill(P(1, -98, 230, 98, 230, 118, 340, -118, 340), "#161518", 10); Fill(P(1, -2, 236, 100, 236, 118, 340, 4, 340), "#121214", 8); Body("#161518", "#121214"); Fill(P(1, -2, 140, 2, 140, 4, 338, 0, 338), "#2c2b30", 1);
                void Cloud(double x, double y, double k) { foreach (var (g, c) in new[] { (4.0, WHITE), (0.0, RED) }) { foreach (var (a, b, r) in new[] { (-20.0, 0.0, 12.0), (-4, -9, 15), (15, -2, 12), (0, 5, 11) }) Dot(x + a * k, y + b * k, r * k + g, c); } }
                Cloud(-58, 196, 1); Cloud(56, 224, 0.8); Cloud(-44, 294, 0.85); Cloud(70, 304, 1);
                foreach (int d in new[] { -1, 1 }) { Fill(P(d, 2, 150, 8, 96, 74, 84, 88, 124, 40, 150), d > 0 ? "#1a191c" : "#242328", 7); Fill(P(d, 8, 96, 74, 84, 72, 94, 12, 106), RED, 2); }
                break;
            case "genin":
                Body("#e0702a", "#c25a1e"); Fill(P(1, -96, 150, -84, 118, 84, 118, 96, 150, 60, 162, -60, 162), "#18181c", 6); Fill(P(1, -9, 130, 9, 130, 9, 256, -9, 256), "#18181c", 2); Fill(P(1, -2, 130, 2, 130, 2, 256, -2, 256), "#8d93a3", 1); Dot(0, 176, 5, "#c9cedb");
                foreach (int d in new[] { -1, 1 }) { Fill(P(d, 40, 214, 76, 204, 78, 211, 42, 222), "#18181c", 2); Fill(P(d, 2, 150, 6, 104, 70, 96, 84, 126, 44, 146), d > 0 ? "#e2d3d8" : WHITE, 8); }
                Hem("#18181c"); Pouch(); break;
            case "chunin":
                Body("#232327", "#1a1a1d"); Fill(P(1, -78, 122, 78, 122, 90, 178, 90, 262, -90, 262, -90, 178), GREEN, 8); Fill(P(1, 46, 122, 78, 122, 90, 178, 90, 262, 40, 262), GREEN_D, 6); Fill(P(1, -2, 140, 2, 140, 2, 260, -2, 260), "#26331a", 1);
                foreach (int d in new[] { -1, 1 })
                {
                    for (int i = 0; i < 3; i++) Fill(P(d, 17 + i * 23, 160, 36 + i * 23, 160, 36 + i * 23, 194, 17 + i * 23, 194), d > 0 ? "#6d8f48" : "#80a556", 4); // scrolls
                    Fill(P(d, 14, 159, 86, 159, 86, 167, 14, 167), "#2f5518", 2); Fill(P(d, 16, 212, 80, 212, 80, 246, 16, 246), d > 0 ? "#6d8f48" : "#80a556", 4); Fill(P(d, 16, 212, 80, 212, 80, 221, 16, 221), "#2f5518", 2);
                    Fill(P(d, 2, 150, 6, 104, 70, 96, 82, 128, 44, 146), d > 0 ? GREEN_D : "#80a556", 8);
                }
                Pouch(); break;
            case "hokage":
                Body("#232327", "#1a1a1d"); Fill(P(1, -44, 122, 44, 122, 44, 256, -44, 256), GREEN, 3); Fill(P(1, -2, 130, 2, 130, 2, 256, -2, 256), "#26331a", 1); foreach (int d in new[] { -1, 1 }) Fill(P(d, 9, 164, 34, 164, 34, 192, 9, 192), "#80a556", 3);
                foreach (int d in new[] { -1, 1 })
                {
                    Fill(P(d, 38, 116, 84, 116, 101, 176, 102, 250, 116, 344, 32, 344, 26, 236), d > 0 ? "#e2d9d6" : WHITE, 7);
                    Fill(P(d, 31, 344, 29, 304, 41, 322, 50, 288, 61, 320, 74, 294, 84, 322, 98, 284, 110, 312, 116, 344), d > 0 ? "#b01e30" : RED, 1.5); // flames run round the hem
                    Fill(P(d, 14, 122, 34, 102, 74, 98, 90, 128, 54, 152, 34, 232, 27, 232, 30, 150), d > 0 ? "#b01e30" : RED, 5); // red edge of the collar
                }
                break;
            case "jonin":
            case "jonin black":
            {
                bool black = Costume == "jonin black"; Brush main = black ? "#2c2c31" : GREEN, dark = black ? "#212125" : GREEN_D, pad = black ? "#3f3f46" : "#80a556", padD = black ? "#34343a" : "#6d8f48", line = black ? "#0f0f11" : "#2f5518";
                Body("#1c1c1f", "#151517"); Fill(P(1, -86, 116, 86, 116, 100, 176, 100, 276, -100, 276, -100, 176), main, 10); Fill(P(1, 46, 116, 86, 116, 100, 176, 100, 276, 40, 276), dark, 8);
                Fill(P(1, -4, 140, 4, 140, 4, 276, -4, 276), black ? "#c9cedb" : line, 1); Fill(P(1, -100, 226, 100, 226, 100, 236, -100, 236), line, 1);
                foreach (int d in new[] { -1, 1 })
                {
                    foreach (double x in new[] { 14.0, 54 }) { Fill(P(d, x, 170, x + 34, 170, x + 34, 216, x, 216), d > 0 ? padD : pad, 5); Fill(P(d, x, 170, x + 34, 170, x + 34, 184, x, 184), line, 4); Dot(d * (x + 17), 184, 3.5, "#c9cedb"); } // four pockets
                    Fill(P(d, 14, 244, 84, 244, 84, 270, 14, 270), d > 0 ? padD : pad, 5);
                    Fill(P(d, 0, 152, 4, 100, 74, 92, 90, 128, 48, 150), d > 0 ? padD : pad, 9); Fill(P(d, 2, 150, 48, 148, 88, 126, 90, 132, 50, 157, 2, 158), black ? RED : line, 2); // high collar
                }
                if (black) Fill(P(1, -74, 112, 74, 112, 84, 140, 40, 162, -40, 162, -84, 140), RED, 12);
                if (black) Fill(P(1, 10, 112, 74, 112, 84, 140, 40, 162, 4, 162), "#9c1826", 9);
                break;
            }
            case "anbu":
            case "anbu black":
            {
                bool black = Costume == "anbu black"; Brush main = black ? "#3b3b42" : "#dfe1e8", dark = black ? "#2c2c32" : "#b4b9c8", line = black ? "#17171a" : "#7f879c";
                Body("#1c1c1f", "#151517");
                Fill(P(1, -70, 146, 70, 146, 88, 176, 90, 236, -90, 236, -88, 176), main, 9); Fill(P(1, 34, 146, 70, 146, 88, 176, 90, 236, 30, 236), dark, 7); // breastplate
                foreach (double y in new[] { 176.0, 206 }) Fill(P(1, -89, y, 89, y, 89, y + 5, -89, y + 5), line, 1);
                foreach (int d in new[] { -1, 1 }) { Fill(P(d, 40, 104, 74, 104, 78, 156, 44, 156), d > 0 ? dark : main, 5); Dot(d * 60, 148, 4.5, black ? RED : "#5b6170"); Fill(P(d, 2, 134, 8, 100, 62, 94, 72, 116, 40, 134), d > 0 ? "#222226" : "#2c2c31", 7); }
                Fill(P(1, -92, 236, 92, 236, 94, 256, -94, 256), black ? RED : "#4a4a50", 3); Fill(P(1, -16, 233, 16, 233, 16, 259, -16, 259), "#c9cedb", 3); Pouch(); break;
            }
            case "sage":
            case "sage black":
            {
                bool black = Costume == "sage black"; Brush coat = black ? "#26262a" : RED, coatD = black ? "#1b1b1e" : "#9c1826", flame = black ? RED : "#18181c", flameD = black ? "#9c1826" : "#101012";
                Body(black ? "#17171a" : "#e0702a", black ? "#121214" : "#c25a1e"); if (!black) { Fill(P(1, -40, 122, 40, 122, 34, 176, -34, 176), "#18181c", 4); Fill(P(1, -3, 122, 3, 122, 3, 256, -3, 256), "#c9cedb", 1); }
                Fill(P(1, -46, 238, 46, 238, 46, 258, -46, 258), black ? "#c9cedb" : "#18181c", 3);
                foreach (int d in new[] { -1, 1 })
                {
                    Fill(P(d, 34, 112, 86, 112, 103, 176, 106, 250, 124, 348, 40, 348, 34, 236), d > 0 ? coatD : coat, 7);
                    Fill(P(d, 40, 348, 38, 310, 49, 326, 58, 290, 70, 322, 82, 298, 93, 324, 106, 288, 118, 314, 124, 348), d > 0 ? flameD : flame, 1.5);
                    Fill(P(d, 14, 122, 34, 100, 76, 96, 92, 126, 56, 150, 44, 236, 34, 236, 32, 150), d > 0 ? flameD : flame, 5);
                }
                if (black) foreach (var (x, y) in new[] { (-66.0, 134.0), (-46, 160), (-17, 176), (17, 176), (46, 160), (66, 134) }) { Dot(x, y, 10, "#ece6f2"); Fill(new[] { B(x - 9, y + 2), B(x + 9, y - 2), B(x + 9, y + 9), B(x - 2, y + 20), B(x + 1, y + 9) }, "#ece6f2", 3); Dot(x, y, 3.2, "#17171a"); } // six beads
                break;
            }
            default: // artist
                Body("#29292d", "#1f1f22"); Fill(P(1, -34, 104, 34, 104, 36, 122, -36, 122), "#1a1a1d", 6);
                foreach (int d in new[] { -1, 1 }) Fill(P(d, 38, 116, 48, 114, 52, 158, 42, 158), "#a58a63", 2);
                Fill(P(1, -56, 150, 56, 150, 76, 206, 82, 304, -82, 304, -76, 206), "#c9ab7c", 7); Fill(P(1, 30, 150, 56, 150, 76, 206, 82, 304, 46, 304), "#b2946a", 6); Fill(P(1, -46, 214, 46, 214, 42, 262, -42, 262), "#d8bd92", 6); Fill(P(1, -2, 214, 2, 214, 2, 262, -2, 262), "#a58a63", 1);
                Fill(P(1, -30, 186, -24, 186, -22, 222, -30, 222), "#7a4b2a", 1); Fill(P(1, -32, 170, -26, 164, -22, 186, -32, 186), RED, 2); Fill(P(1, 18, 192, 24, 192, 26, 222, 18, 222), "#e8c04a", 1); Fill(P(1, 18, 192, 21, 180, 24, 192), "#3a2a20", 1);
                foreach (var (x, y, r, c) in new[] { (-54.0, 196.0, 7.0, "#3f7fd0"), (-46, 206, 4, "#3f7fd0"), (46, 176, 6, RED), (54, 280, 9, "#3fa860"), (40, 288, 4, "#3fa860"), (-58, 276, 8, "#e8a030"), (-30, 288, 5, RED), (4, 172, 4, "#e8c04a") }) Dot(x, y, r, c); break;
        }
    }

    // What hangs behind him: a sword, a big scroll, the ends of a scarf.
    void Back(Func<double, double, V> B)
    {
        V[] P(params double[] n) => Pts(n).Select(q => B(q.x, q.y)).ToArray();
        if (Costume.StartsWith("anbu"))
        {
            Fill(P(-176, 318, -168, 334, 120, 214, 112, 198), "#18181c", 3); Fill(P(-176, 318, -168, 334, -150, 326, -158, 310), "#c9cedb", 2); // sheath
            Fill(P(112, 192, 124, 220, 132, 216, 120, 188), "#d9a53a", 2); Fill(P(122, 196, 130, 212, 190, 186, 183, 170), Costume == "anbu" ? "#4a4a50" : "#c8202f", 4); for (int i = 0; i < 4; i++) Fill(P(134 + i * 13, 191 - i * 5.5, 140 + i * 13, 188 - i * 5.5, 146 + i * 13, 204 - i * 5.5, 140 + i * 13, 207 - i * 5.5), "#ece6f2", 1);
        }
        if (Costume.StartsWith("sage"))
        {
            bool black = Costume == "sage black"; const double A = -0.52; V[] R(double x0, double y0, double x1, double y1) => new[] { (x0, y0), (x1, y0), (x1, y1), (x0, y1) }.Select(q => B(q.Item1 * Math.Cos(A) - q.Item2 * Math.Sin(A), 226 + q.Item1 * Math.Sin(A) + q.Item2 * Math.Cos(A))).ToArray();
            foreach (int d in new[] { -1, 1 }) Fill(R(d > 0 ? 190 : -212, -15, d > 0 ? 212 : -190, 15), "#5b3a26", 5); // a big scroll across his back
            Fill(R(-192, -38, 192, 38), black ? "#4a4a52" : "#efe4c8", 8); Fill(R(-192, 8, 192, 38), black ? "#34343a" : "#cbb98f", 8);
            foreach (int d in new[] { -1, 1 }) { Fill(R(d > 0 ? 172 : -194, -41, d > 0 ? 194 : -172, 41), black ? "#c8202f" : "#2f7d4f", 4); Fill(R(d > 0 ? 156 : -162, -38, d > 0 ? 162 : -156, 38), black ? "#c8202f" : "#2f7d4f", 1); }
        }
        if (Costume == "jonin black") foreach (int i in new[] { 0, 1 }) // scarf in the wind
        {
            V Q(double q, double w) => B(60 + q * (150 - i * 34), 128 + q * (30 + i * 58) + Math.Sin(clock * 3 + q * 4 + i) * 14 * q + w);
            Fill(new[] { Q(0, -14), Q(0.5, -17), Q(1, -20), Q(0.93, 0), Q(1, 18), Q(0.5, 15), Q(0, 12) }, i == 0 ? "#9c1826" : "#c8202f", 4);
        }
    }

    void Legs(Func<double, double, V> B, int d)
    {
        V[] P(params double[] n) => Pts(n).Select(q => new V(q.x * d, q.y)).ToArray(); IEnumerable<V> Bs(V[] p) => p.Select(q => B(q.x * d, q.y));
        bool genin = Costume == "genin" && !Skulled;
        Fill(Bs(LEG), genin ? "#e0702a" : "#18181c", 6); Facet(B(d * 48, 0).x, new Color(0, 0, 0, genin ? 0.16f : 0.28f), 8); Fill(Bs(CUFF), genin ? "#18181c" : Costume is "anbu" or "jonin" ? "#d9d3cc" : "#26262a", 4);
        void Shoe(Brush main, Brush back, Brush toe, Brush bar, Brush sole) { Fill(P2(SHOE), main, 6); Fill(P2(SHOE_BACK), back, 4); Fill(P2(SHOE_TOE), toe, 4); Fill(P2(SHOE_BAR), bar, 2); Fill(P2(SOLE), sole, 3); }
        V[] P2(V[] p) => p.Select(q => new V(q.x * d, q.y)).ToArray();
        string shoes = Shoes != SHOES[0] ? Shoes : Costume switch { "genin" or "chunin" or "hokage" or "akatsuki" or "jonin" or "jonin black" or "anbu" or "anbu black" or "sage" or "sage black" => "ninja sandals", "leather" or "long coat" => "boots", _ => "white sneakers" };
        switch (shoes)
        {
            case "black sneakers": Shoe("#26262a", "#121119", "#121119", WHITE, WHITE); break;
            case "ninja sandals": Shoe("#26262a", "#18181c", SKIN, SKIN, "#4f4f56"); Fill(P(86, 353, 88, 353, 88, 365, 86, 365), SKIN_D, 0.5); Fill(P(94, 355, 96, 355, 96, 365, 94, 365), SKIN_D, 0.5); break; // open toes
            case "red high tops":
                Fill(P(14, 314, 72, 314, 72, 338, 82, 350, 102, 356, 104, 372, 12, 372), "#c8202f", 6); Fill(P(76, 351, 102, 356, 104, 372, 74, 372), WHITE, 5); Fill(P(12, 316, 26, 316, 26, 370, 12, 370), "#b01e30", 4);
                for (int i = 0; i < 4; i++) Fill(P(50, 321 + i * 9, 72 + i * 2, 319 + i * 9, 72 + i * 2, 323 + i * 9, 50, 325 + i * 9), WHITE, 1); pen.Arc((d * 38, 334), 8); pen.Fill(WHITE); Fill(P2(SOLE), WHITE, 3); break;
            case "boots":
                Fill(P(9, 304, 76, 304, 74, 338, 100, 346, 108, 372, 10, 372), "#26262a", 7); Fill(P(9, 304, 76, 304, 76, 314, 9, 314), "#4f4f56", 4); Fill(P(74, 346, 100, 348, 106, 364, 74, 364), "#3b3b41", 6);
                for (int i = 0; i < 4; i++) Fill(P(46, 322 + i * 9, 72, 320 + i * 9, 72, 323 + i * 9, 46, 325 + i * 9), "#8d93a3", 1); Fill(P(8, 363, 110, 363, 110, 376, 8, 376), "#121119", 3); break;
            case "cat slippers":
                Fill(P(40, 344, 46, 322, 62, 338), "#26262a", 2); Fill(P(76, 338, 96, 324, 98, 348), "#26262a", 2); Fill(P(47, 338, 49, 329, 57, 337), "#ff8f9a", 1); Fill(P(82, 338, 93, 330, 94, 340), "#ff8f9a", 1); Fill(P(12, 344, 40, 336, 88, 336, 108, 352, 108, 374, 12, 374), "#26262a", 12); Fill(P(12, 340, 38, 338, 34, 350, 12, 352), "#4f4f56", 4);
                foreach (double x in new[] { 60.0, 86 }) { pen.Ellipse((d * x, 353), 5, 6); pen.Fill("#ffd34a"); pen.Ellipse((d * x, 353), 1.8, 5); pen.Fill(INK); } Fill(P(69, 361, 77, 361, 73, 366), "#ff8f9a", 1); break;
            default: Shoe(WHITE, INK, INK, INK, "#e2d3d8"); break;
        }
    }

    // The Hokage's hat: a wide cone, the sign for fire in front.
    void DrawHat(Func<double, double, double, double, V, V> H)
    {
        hatK = Math.Max(0, Spring("hat", Hat && !Skulled ? 1 : 0, 220, 20)); if (hatK < 0.02) return;
        double up = (1 - Math.Min(hatK, 1)) * -260; V[] P(double z, params double[] n) => Pts(n).Select(q => H(q.x, q.y + up, z, 0, default)).ToArray(); var fade = (float)Clamp(hatK * 3);
        Brush C(string c) => Ghost(c, fade);
        Fill(P(30, -206, -88, -120, -72, 0, -64, 120, -72, 206, -88, 120, -100, -120, -100), C("#8a1524"), 5); // under the brim
        Fill(P(30, -210, -92, -112, -198, -16, -262, 16, -262, 112, -198, 210, -92, 112, -80, 0, -74, -112, -80), C(WHITE), 6); Fill(P(30, 14, -262, 112, -198, 210, -92, 112, -80, 62, -78), C("#e2d3d8"), 4);
        Fill(P(44, -14, -256, 14, -256, 52, -190, 74, -78, 0, -73, -74, -78, -52, -190), C("#c8202f"), 3);
        void Stroke(double w, params double[] n) { var p = P(48, n); pen.M(p[0]); foreach (var q in p.Skip(1)) pen.L(q); pen.Stroke(C(WHITE), w); }
        Stroke(9, 1, -186, 0, -150, -10, -124, -32, -102); Stroke(9, 0, -146, 12, -122, 34, -102); Stroke(8, -26, -162, -20, -142); Stroke(8, 26, -164, 16, -144);
    }
}
