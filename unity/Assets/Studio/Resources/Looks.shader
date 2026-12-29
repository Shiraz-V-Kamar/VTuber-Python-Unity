// Draws the blocky one in another style, from his finished picture. See Looks.cs.
// Pass 5 comes first: it takes small text out, pass 4 puts it back unharmed.
// Pass 0: which part each point belongs to. 1: clean parts, and the lines between them. 2: new colors. 3: blur. 4: the style itself.
// All places are in picture points, first row on top. q = the same, but fixed to him: patterns move along with him.
Shader "Studio/Looks"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #pragma target 4.5
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Canvas, _Told, _Board, _Info, _Paint, _Soft, _Mid, _Wide, _Base, _Noise, _Cells, _Letters, _Words;
        sampler3D _Parts;
        float4 _Size, _Him, _Ground, _Blur; // _Him: x, y, size (1 = wide picture); _Ground: floor, size, frame (1: the whole picture is ours), key (1: green screen)
        float4 _Boxes[12], _Inks[12]; float4 _Colors[13]; float _Tone[13];
        int _Style, _Other, _Own; float _T, _Many;
        float2 UV(float2 p) { return float2(p.x / _Size.x, 1 - p.y / _Size.y); }
        float4 At(sampler2D s, float2 p) { return tex2Dlod(s, float4(UV(p), 0, 0)); }
        float sm(float a, float b, float x) { return smoothstep(a, b, x); }
        float4 N(float2 p) { return tex2Dlod(_Noise, float4(p / 512, 0, 0)); }
        float R1(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
        float Solid(float a) { return saturate((a - 0.42) / 0.5); } // his floor shadow is see-through: no lines around it
        int Part(float2 p) { return (int)round(tex2Dlod(_Info, float4((floor(p) + 0.5) / _Size.xy * float2(1, -1) + float2(0, 1), 0, 0)).r * 16); }
        ENDCG

        Pass { // 0
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2Dlod(_MainTex, float4(i.uv, 0, 0)); if (c.a < 0.5) return 0;
                float3 s = c.rgb / c.a; return float4(tex3Dlod(_Parts, float4(sqrt(saturate(s)) * 63 / 64 + 0.5 / 64, 0)).r * 255 / 16, dot(s, float3(0.3, 0.6, 0.1)), saturate((s.r - s.b) * 4), 1);
            }
            ENDCG
        }
        Pass { // 1
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            int Group(int k) { return k == 2 || k == 3 ? 1 : k == 6 ? 5 : k == 10 ? 9 : k; }
            float4 frag(v2f_img i) : SV_Target
            {
                int k[9], j, m; float3 lo = 1, hi = 0; float la = 1, ha = 0; float2 px = 1 / _Size.xy;
                for (j = 0; j < 9; j++)
                {
                    float2 o = float2(j % 3 - 1, j / 3 - 1); k[j] = (int)round(tex2Dlod(_MainTex, float4(i.uv + o * 2 * px, 0, 0)).r * 16);
                    float4 c = tex2Dlod(_Canvas, float4(i.uv + o * px, 0, 0)); float3 s = sqrt(saturate(c.rgb)); lo = min(lo, s); hi = max(hi, s); la = min(la, Solid(c.a)); ha = max(ha, Solid(c.a));
                }
                int best = k[4], most = 0; bool same = true;
                for (j = 0; j < 9; j++) { int n = j == 4; for (m = 0; m < 9; m++) n += k[m] == k[j]; if (n > most) { most = n; best = k[j]; } }
                for (j = 1; j < 9; j += 2) same = same && Group(k[j]) == Group(k[4]);
                float3 d = hi - lo; float e = max(d.r, max(d.g, d.b)), rim = sm(0.25, 0.7, ha - la);
                return float4(best / 16.0, max(sm(0.13, 0.21, e), rim), max(sm(0.03, 0.06, e), rim), max(!same, rim));
            }
            ENDCG
        }
        Pass { // 2
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                int k = (int)round(tex2Dlod(_Info, float4(i.uv, 0, 0)).r * 16); float4 raw = tex2Dlod(_MainTex, float4(i.uv, 0, 0)), c = tex2Dlod(_Canvas, float4(i.uv, 0, 0)); if (k == 0) return 0;
                float3 f = _Colors[k].rgb, s = c.rgb / max(c.a, 0.01);
                if (k == 1 || k == 3) f = lerp(_Colors[1].rgb, _Colors[3].rgb, sm(0.03, 0.17, s.r - s.b)); // the red ends of his hair
                if (k == 12) { float l = dot(s, float3(0.3, 0.6, 0.1)); f = _Other == 0 ? saturate(pow(s, 0.8) * _Many) : _Other == 1 ? float3(saturate(1 - l * 1.2), 0, 0) : float3(saturate(l * 0.95 + 0.05), 0, 0); }
                return float4(f, 1);
            }
            ENDCG
        }
        Pass { // 3: what is left of a point after blurring; the first time it also adds his shape
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 Get(float2 uv) { float4 c = tex2Dlod(_MainTex, float4(uv, 0, 0)); return _Blur.w > 0 ? float4(c.g, c.b, Solid(tex2Dlod(_Canvas, float4(uv, 0, 0)).a), c.a) : c; }
            float4 frag(v2f_img i) : SV_Target
            {
                float4 a = 0; float all = 0;
                for (int j = -6; j <= 6; j++) { float w = exp(-j * j / (2 * _Blur.z * _Blur.z)); a += Get(i.uv + _Blur.xy * j) * w; all += w; }
                return a / all;
            }
            ENDCG
        }
        Pass { // 4
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float3 C(float2 p) // new color, with soft steps
            {
                float4 a = 0; for (int j = 0; j < 5; j++) a += At(_Paint, p + float2(j == 1 ? 0.8 : j == 2 ? -0.8 : 0, j == 3 ? 0.8 : j == 4 ? -0.8 : 0)); return a.rgb / max(a.a, 0.2);
            }
            float Shape(float2 p) { return At(_Canvas, p).a; }
            float2 Q(float2 p) { return (p - _Him.xy) / _Him.z; }
            float2 Wob(float2 q, float amp, float size, float seed) { q = q / size * 110 + seed * 97; return (float2(N(q).r, N(q + 231).r) - 0.5) * 2 * amp; }
            float Dots(float2 p, float size, float turn, float v)
            {
                float2 u = float2(p.x * cos(turn) + p.y * sin(turn), -p.x * sin(turn) + p.y * cos(turn)) / size; float d = length(frac(u) - 0.5) * size, r = sqrt(saturate(v) / 3.1416) * size; return v < 0.02 ? 0 : sm(r + 0.7, r - 0.7, d);
            }
            float Stripe(float x, float size, float part) { float d = abs(frac(x / size) - 0.5) * size; return sm(part * size / 2 + 0.6, part * size / 2 - 0.6, d); }
            float Height(float2 p, float2 q) // soft hills between the lines
            {
                float a = At(_Soft, p).a, b = At(_Mid, p).a, c = At(_Wide, p).a, s = At(_Soft, p).b; return (6 * saturate(1 - a * 1.1) + 13 * sqrt(saturate(1 - b * 3)) + 16 * sqrt(saturate(1 - c * 6))) * s;
            }
            float3 Bend(float2 p, float2 q, float k) { float2 o = float2(2, 0); return normalize(float3(Height(p - o.xy, q) - Height(p + o.xy, q), Height(p - o.yx, q) - Height(p + o.yx, q), 4 * k)); }
            float3 Hot(float t) { float3 c = float3(0.02, 0.02, 0.11); c = lerp(c, float3(0.10, 0.06, 0.47), saturate(t / 0.18)); c = lerp(c, float3(0.48, 0.07, 0.63), saturate((t - 0.18) / 0.18)); c = lerp(c, float3(0.85, 0.19, 0.35), saturate((t - 0.36) / 0.16)); c = lerp(c, float3(1, 0.54, 0.11), saturate((t - 0.52) / 0.16)); c = lerp(c, float3(1, 0.85, 0.23), saturate((t - 0.68) / 0.16)); return lerp(c, float3(1, 0.98, 0.91), saturate((t - 0.84) / 0.16)); }
            float Letter(float2 p, float2 cell, float code) { float2 f = frac(p / cell); code = clamp(code - 32, 0, 94); return tex2Dlod(_Letters, float4((fmod(code, 16) + f.x) / 16, 1 - (floor(code / 16) + f.y) / 6, 0, 0)).r; }

            float4 frag(v2f_img i) : SV_Target
            {
                float2 p = float2(i.uv.x, 1 - i.uv.y) * _Size.xy, q = Q(p); float4 base = tex2Dlod(_Base, float4(i.uv, 0, 0)), L = At(_Soft, p), M = At(_Mid, p), F = At(_Wide, p);
                float3 c = C(p), f = c, glow = 0; float a = Shape(p), shade = 0, frame = _Ground.z; // f: his color; a: where he covers the place behind; shade: his shadow on it
                float busy = sm(0.36, 0.58, M.r), word = 0, dark = 0, calm = 1; float4 told = At(_Told, p); // word: how much of a letter is here; calm = 0: near letters, no patterns
                for (int n = 0; n < 12; n++) { float4 b = _Boxes[n]; if (b.z > b.x && p.x > b.x - 6 && p.x < b.z + 6 && p.y > b.y - 3 && p.y < b.w + 3) { calm = 0; float w = told.a > 0.9 ? sm(0.55, 0.2, distance(told.rgb, _Inks[n].rgb)) : 0; if (w > word) { word = w; dark = dot(_Inks[n].rgb, 0.334) < 0.4; } } }
                float S = L.r * (1 - busy * 0.85), W = L.g * (1 - 0.8 * busy), beat = floor(_T * 6), slow = fmod(beat, 4);
                int k = Part(p); float tone = _Tone[k];

                if (_Own > 0 && (_Style == 5 || _Style == 6 || _Style == 15)) { float4 w = At(_Board, p); base.rgb = lerp(base.rgb, w.rgb / max(w.a, 0.01), w.a * (_Style == 5 ? 0.25 + 0.65 * sm(0.1, 0.55, N(p).g) : _Style == 15 ? 0.8 + 0.2 * N(p).g : 1)); } // what is written there

                if (_Style == 0) // manga
                {
                    f = lerp(1, float3(0.05, 0.05, 0.06), max(Dots(p, 9, 0.78, c.r), sm(0.4, 0.6, c.g))); f = lerp(f, float3(0.88, 0.09, 0.19), sm(0.4, 0.6, c.b));
                    f *= 1 - max(sm(0.2, 0.6, W) * (1 - c.g) * 0.9, sm(0.2, 0.5, S)); float thick = sm(0.13, 0.2, M.b), white = sm(0.015, 0.03, M.b);
                    f = lerp(0.05, f, a); f = lerp(1, f, max(thick, a)); a = max(white, a);
                }
                else if (_Style == 1) // pixels
                {
                    float s = 9; float2 o = (floor(p / s) + 0.5) * s; a = At(_Paint, o).a > 0.5; float near = max(max(Shape(o + float2(s, 0)), Shape(o - float2(s, 0))), max(Shape(o + float2(0, s)), Shape(o - float2(0, s))));
                    f = a > 0 ? At(_Paint, o).rgb : float3(0.05, 0.03, 0.12); a = max(a, near > 0.5); base = At(_Base, o);
                }
                else if (_Style == 2) // clay
                {
                    float3 n = Bend(p, q, 1), l = normalize(float3(-0.45, -0.62, 0.64)); n = normalize(n + float3((N(q * 0.9).rg - 0.5) * 0.34 + (N(q * 3.1).rg - 0.5) * 0.12, 0));
                    f = C(p) * (0.58 + 0.62 * saturate(dot(n, l))) * (1 - 0.4 * saturate(M.a * 1.6)) + pow(saturate(dot(n, normalize(l + float3(0, 0, 1)))), 16) * 0.09;
                    shade = At(_Wide, p - float2(40, 26)).b * 0.35;
                }
                else if (_Style == 3 || _Style == 4) // watercolor, ink
                {
                    float2 w = p + Wob(q, _Style == 3 ? 7 : 5, _Style == 3 ? 70 : 60, slow * 0.5) * _Him.z; float4 l = At(_Soft, w), m = At(_Mid, w); a = sm(0.3, 0.7, l.b);
                    if (_Style == 3)
                    {
                        float3 u = (C(w + 1.5) + C(w - 1.5) + C(w + float2(1.5, -1.5)) + C(w + float2(-1.5, 1.5))) / 4; float pig = 0.62 + 0.62 * N(q).r + 0.2 * (N(q * 4).r - 0.5), edge = saturate(a - m.b) * 0.8 + sm(0.15, 0.8, l.r) * 0.32 * (1 - busy);
                        f = float3(0.984, 0.965, 0.918) * (0.95 + 0.05 * N(p).g) * saturate(1 - (1 - u) * (pig + edge) * 1.05);
                    }
                    else
                    {
                        float t = C(w).r, dry = sm(0.78, 0.96, N(float2(q.x * 0.35 + q.y * 0.2, q.y * 0.9 + q.x * 0.5) * 1.3 + 77).b); t *= (0.8 + 0.36 * N(q * 1.4).r) * (1 - 0.24 * dry * step(0.5, t));
                        t = saturate(t + saturate(a - m.b) * 0.5 * step(0.05, t)); float ln = sm(0.12, 0.42, l.r) * sm(0.02, 0.35, N(q * 1.2 + 50).r) * (1 - busy * 0.85);
                        f = lerp(float3(0.93, 0.89, 0.8), float3(0.09, 0.08, 0.1), min(0.96, max(t, ln * 0.95))); f = lerp(f, float3(0.81, 0.12, 0.17), sm(0.4, 0.6, C(w).b));
                    }
                }
                else if (_Style == 5) // chalk
                {
                    float2 w = p + Wob(q, 4, 45, slow * 0.5) * _Him.z; float4 l = At(_Soft, w); float gr = N(p).g, in_ = sm(0.4, 0.6, l.b); float3 u = C(w); float ln = sm(0.06, 0.26, l.r * (1 - busy * 0.5)) * sm(0.02, 0.3, gr + 0.14);
                    float hat = Stripe(q.x + q.y * 0.9 + N(q).r * 40, 15, 0.5) * sm(0.15, 0.6, gr) * 0.34 * tone + (0.15 + 0.75 * saturate(1 - tone)) * sm(0.02, 0.45, gr + 0.1); a = saturate(max(ln, hat * in_) ); f = lerp(u, 1, ln * 0.35);
                    shade = (1 - a) * sm(0.4, 0.6, l.b) * 0.35;
                }
                else if (_Style == 6) // blueprint
                {
                    float hat = max(Stripe(q.x - q.y, 14, 0.13) * c.r, Stripe(q.x + q.y, 18, 0.1) * c.g), ln = max(sm(0.2, 0.7, W) * 0.5, sm(0.15, 0.5, S)); f = lerp(float3(0.05, 0.26, 0.51), float3(0.95, 0.97, 1), saturate(max(hat, ln) ));
                    f = lerp(f, float3(1, 0.48, 0.53), sm(0.4, 0.6, c.b)); a *= lerp(0.72, 1, max(hat, ln));
                }
                else if (_Style == 7) // old film
                {
                    float t = c.r * (1 - max(sm(0.2, 0.7, W) * 0.5, sm(0.12, 0.45, S))); f = t; float o = sm(0.1, 0.16, M.b); f *= a; a = max(a, o);
                }
                else if (_Style == 8) // made of code
                {
                    float2 cell = float2(8, 13), n = floor(p / cell), o = (n + 0.5) * cell; a = (Shape(o - 2) + Shape(o + 2) + Shape(o + float2(2, -2)) + Shape(o + float2(-2, 2))) / 4 > 0.4;
                    float3 u = C(p); float e = L.r * (1 - busy * 0.8), l = dot(u, float3(0.3, 0.6, 0.1)); a *= At(_Paint, p).a > 0.5 || Shape(p) > 0.5;
                    float code = tex2Dlod(_Words, float4(frac((n.x + n.y * 37 + 0.5) / _Many), 0.5, 0, 0)).r * 255; f = u * (0.3 + 0.32 * l) * (1 - 0.6 * sm(0.15, 0.5, e)) + calm * Letter(p, cell, code) * saturate(u * 1.05 + 0.06) * 0.85;
                    if (_Own > 0) { float col = R1(float2(n.x, 3)), y = frac(n.y / 60 - _T * (0.10 + 0.14 * col) - col * 7), b = pow(saturate((y - 0.62) / 0.38), 2); base = float4(float3(0.012, 0.035, 0.024) + Letter(p, cell, 33 + floor(R1(n + floor(_T * 3 + col * 9)) * 90)) * float3(0.08, 0.5, 0.22) * b, 1); base.rgb *= 1 - 0.55 * F.b; }
                    if (a > 0) f = max(f, 0); 
                }
                else if (_Style == 9) // anime sunset
                {
                    float z = _Him.z; f *= lerp(1, float3(0.57, 0.49, 0.82), (1 - Shape(p - float2(40, 15) * z)) * 0.65); f = lerp(f, float3(1, 0.83, 0.54), (1 - Shape(p + float2(12, -6) * z)) * 0.95); f *= 1 - max(sm(0.3, 0.8, W) * 0.22, sm(0.2, 0.6, S) * 0.88);
                    f += exp(-pow(distance(p, _Ground.w > 0 ? 0 : float2(_Size.x * (_Size.x > _Size.y ? 0.74 : 0.8), _Ground.x - 300 * _Ground.y)) / 620, 1.2)) * float3(1, 0.6, 0.31) * 0.13 * frame;
                }
                else if (_Style == 10) // noir
                {
                    float t = sm(0.4, 0.6, c.r) * (1 - c.g * sm(24, 60, q.x + q.y * 0.25) * 0.86 * step(q.y, 110)); float ln = sm(0.25, 0.6, S); t = max(t, (1 - Shape(p - float2(7, 3) * _Him.z)) * 0.95); t = t > 0.4 ? t * (1 - ln) : max(t, ln * 0.62);
                    f = lerp(t, float3(0.9, 0.06, 0.12), sm(0.4, 0.6, c.b)); f *= a; a = max(a, sm(0.14, 0.2, M.b));
                }
                else if (_Style == 11) // synthwave
                {
                    float z = _Him.z; f *= 1.12 - 0.32 * p.y / _Size.y; f *= 1 - max(sm(0.3, 0.8, W) * 0.35, sm(0.2, 0.6, S) * 0.85); f = lerp(f, float3(0.29, 0.94, 1), 1 - Shape(p - float2(10, 4) * z)); f = lerp(f, float3(1, 0.29, 0.78), 1 - Shape(p + float2(10, -4) * z)); glow = M.b * (1 - a) * float3(0.75, 0.25, 1) * 0.5;
                    float hz = _Size.x > _Size.y ? _Ground.x - 298 * _Ground.y : _Ground.x - 330, d = p.y - hz;
                    if (_Own > 0 && d > 1) { float x = (p.x - _Size.x / 2) / d * 200, y = 9000 / d * 8 + _T * 26, wx = 200 / d * 1.6, wy = 72000 / (d * d) * 1.4, g = max(sm(wx, wx * 0.3, abs(frac(x / 110) - 0.5) * 110), sm(wy, wy * 0.3, abs(frac(y / 46) - 0.5) * 46)) * saturate(d / 60); base.rgb += g * float3(1, 0.23, 0.82) * 0.85 + 0.06 * float3(0.75, 0.19, 1); shade = 0.5 * exp(-(pow((p.x - _Him.x) / 320 / _Ground.y, 2) + pow((p.y - _Ground.x - 5) / 26 / _Ground.y, 2)) * 1.5); }
                }
                else if (_Style == 12) // hologram
                {
                    float gate = step(0.72, R1(float2(floor(_T * 1.3), 5))), band = floor(p.y / (14 + 30 * R1(float2(beat, 2)))), jump = R1(float2(band, beat)); float2 o = float2(jump > 0.86 ? (R1(float2(band, beat + 9)) - 0.5) * 90 * gate : 0, 0); o.x += sin(p.y * 0.02 + _T * 2) * 1.5; float3 t;
                    for (int j = 0; j < 3; j++) { float2 w = p + o + float2(5 - 5 * j, 0); float al = Shape(w); t[j] = max(pow(C(w).r, 1.35) * 0.85 + 0.07, sm(0.15, 0.5, At(_Soft, w).r) * 0.8 * (1 - busy)) * al; } 
                    a = Shape(p + o) * 0.6; f = 0; float3 beam = float3(t.x * 0.5 + t.y * 0.12, t.y * 0.9, t.z * 1.08) * (0.64 + 0.36 * step(frac((p.y + _T * 18) / 6), 0.56)) * 1.35;
                    float up = _Ground.x + 30 * _Ground.y; glow = (F.b * 0.22 + saturate(1 - abs(p.x - _Him.x) / (150 * _Ground.y + (up - p.y) * 0.55)) * step(p.y, up) * (0.10 + 0.16 * p.y / _Size.y) * frame) * float3(0.16, 0.62, 1) * (1 - a) + beam;
                }
                else if (_Style == 13) // toy bricks
                {
                    float s = 15; float2 n = floor(p / s), o = (n + 0.5) * s, u = p - o; a = At(_Paint, o).a > 0.5; f = At(_Paint, o).rgb * (0.96 + 0.08 * R1(n)); if (frame > 0) { base = At(_Base, o); f = lerp(base.rgb, f, a); a = 1; }
                    float d = length(u), st = sm(5.4, 4.6, d); f *= 1 + 0.16 * st * -(u.x + u.y) / 7 * step(3.2, d) + 0.05 * st; f *= 1 - 0.3 * sm(5.7, 4.7, length(u - float2(1.6, 1.8))) * (1 - st); f *= 1 - 0.24 * (max(u.x, u.y) > 5.9) + 0.12 * (min(u.x, u.y) < -6.5);
                }
                else if (_Style == 14) // stitched patch
                {
                    float2 w = q * 1.6; float t = tone * 1.0; float2 r = float2(w.x * cos(t) + w.y * sin(t), -w.x * sin(t) + w.y * cos(t)); float wob = N(q * 2).r * 16, row = (r.x + wob) / 7, x = (frac(row) - 0.5) * 2, hole = frac((r.y + floor(row) * 17) / 52) * 52;
                    f = C(p) * 1.22 * (1 - 0.55 * x * x) * (1 - 0.3 * step(hole, 4)); float x2 = (frac((w.x + w.y * 0.8) / 7) - 0.5) * 2, x3 = frac(atan2(w.y, w.x) * 42) * 2 - 1; float3 dark = float3(0.12, 0.09, 0.17) * (1.25 - 0.6 * x2 * x2);
                    f = lerp(f, dark, sm(0.05, 0.3, S) * 0.94); float ring = sm(0.17, 0.24, M.b), out1 = sm(0.10, 0.16, F.b) * step(0.02, F.b); f = lerp(dark, f, a); f = lerp(float3(0.96, 0.92, 0.83) * (1 - 0.34 * x3 * x3) * (1 - 0.4 * sm(0.2, 0.1, F.b)), f, max(ring, a)); a = max(out1, a); shade = At(_Wide, p - float2(8, 12)).b * 0.8;
                }
                else if (_Style == 15) // notebook doodle: marker first, a bit beside the lines, then pen
                {
                    float2 w = p + Wob(q, 4, 60, slow) * _Him.z, m = p + Wob(q, 5, 90, 7) * _Him.z - float2(7, 5) * _Him.z; float4 l = At(_Soft, w), l2 = At(_Soft, p + Wob(q, 7, 80, slow + 20) * _Him.z); float on = sm(0.4, 0.6, l.b); float3 paper = float3(0.99, 0.975, 0.94);
                    float streak = abs(frac((q.y * 0.96 + q.x * 0.28) / 26) - 0.5) * 2; float3 mark = lerp(1, C(m), sm(0.4, 0.6, Shape(m)) * (0.9 + 0.1 * N(p).g)) * (1 - 0.07 * sm(0.75, 1, streak)); 
                    float curl = N(q * 1.6).r * 46, h = tone * calm > 0 ? max(Stripe(q.x * 0.8 + q.y * 0.6 + curl, 9, 0.34) * step(0.3, tone), Stripe(q.x * -0.5 + q.y * 0.86 + curl, 11, 0.3) * step(0.8, tone)) * 0.62 : 0; float ln = max(sm(0.08, 0.32, l.r * (1 - busy * 0.8)), sm(0.25, 0.6, l2.r * (1 - busy)) * 0.6);
                    f = lerp(paper * mark, float3(0.09, 0.14, 0.42), max(h * on, ln) * (0.86 + 0.14 * N(p + 90).g)); a = max(max(on, ln), 0); float beside = (1 - a) * sm(0.4, 0.6, Shape(m)); f = lerp(f, paper * mark, beside / max(beside + a, 0.001)); a = max(a, beside * 0.8);
                }
                else if (_Style == 16) // stained glass
                {
                    float4 v = tex2Dlod(_Cells, float4(q / 1024, 0, 0)); float lead = max(sm(0.06, 0.28, S), sm(0.16, 0.08, v.g) * tone * calm), light = (1.25 * exp(-pow(length(p - float2(_Size.x * 0.47, _Size.y * 0.35)) / 800 / _Ground.y, 2)) + 0.5) * (0.82 + 0.36 * N(q * 4).r);
                    f = C(p) * (0.66 + 0.6 * v.r * step(0.5, tone) + 0.3 * step(tone, 0.5)) * light; f += saturate(dot(f, 0.33) - 0.5) * 0.3; f = lerp(f, 0.055, lead); a = max(a, sm(0.08, 0.14, M.b)); f = lerp(0.055, f, Shape(p));
                }
                else if (_Style == 17) // broken, and mended with gold
                {
                    float3 n = Bend(p, q, 1), l = normalize(float3(-0.4, -0.6, 0.69)); float t = c.r; f = t * float3(1, 0.98, 1.02) * (0.55 + 0.65 * saturate(dot(n, l))) + pow(saturate(dot(n, normalize(l + float3(0, 0, 1)))), 50) * 0.28;
                    float2 w = q + (float2(N(q * 2.4).r, N(q * 2.4 + 99).r) - 0.5) * 34; float4 v = tex2Dlod(_Cells, float4(w / 1024, 0, 0)); float crack = max(sm(0.12, 0.05, v.a), sm(0.11, 0.04, v.g) * sm(0.7, 0.75, N(q * 0.7 + 300).r)); float3 gold = lerp(float3(0.69, 0.47, 0.13), float3(1, 0.9, 0.6), pow(0.5 + 0.5 * sin((q.x + q.y) / 38 + N(q).r * 9 + _T * 0.8), 1.4));
                    float g = saturate(max(crack * calm, sm(0.2, 0.55, S))); f = lerp(f, gold, max(g, sm(0.4, 0.6, c.b))); glow = M.b * (1 - a) * float3(0.9, 0.6, 0.2) * 0.12;
                }
                else // heat camera
                {
                    float2 o = (floor(p / 4) + 0.5) * 4; float v = 0; for (int j = 0; j < 9; j++) { float2 w = o + float2(j % 3 - 1, j / 3 - 1) * 4; v += (Part(w) == 12 ? 0.3 + At(_Paint, w).r * 0.72 : _Tone[Part(w)]) / 9; }
                    float al = At(_Mid, o).b, back = frame > 0 ? dot(base.rgb, 0.334) / 0.7 : 0.15; if (_Own == 0) back = 0.08 + back * 0.4; bool sign = _Own > 0 && base.r > 0.55; float s2 = At(_Soft, o).b; v += exp(-pow(length(Q(o) - float2(0, -20)) / 170, 2)) * 0.12 * s2 - 0.10 * At(_Soft, o).r * (1 - busy) + 0.03 * (N(p * 3 + beat * 31).a - 0.5);
                    f = sign ? 1 : Hot(lerp(back + al * 0.12, v, sm(0.3, 0.7, s2))); a = frame > 0 ? 1 : sm(0.3, 0.7, s2);
                    float2 bar = float2(_Size.x - 74, _Size.y / 2), b = p - bar; if (_Own > 0 && s2 < 0.5 && abs(b.x) < 16 && abs(b.y) < 300) f = Hot(0.5 - b.y / 600);
                }

                if (word > 0) // letters stay letters
                {
                    bool gray = _Style == 0 || _Style == 4 || _Style == 7 || _Style == 10 || _Style == 17, light = _Style == 5 || _Style == 6 || _Style == 8 || _Style == 12 || _Style == 18; float3 t = light ? (_Style == 5 || _Style == 8 ? dark ? (_Style == 5 ? float3(0.08, 0.16, 0.11) : 1) : lerp(1, told.rgb, 0.7) : _Style == 12 ? dark ? float3(0.01, 0.09, 0.18) : float3(0.75, 0.97, 1) : 1) : dark ? 0.06 : gray ? 0.96 : _Style == 15 ? float3(0.09, 0.14, 0.42) : told.rgb;
                    f = lerp(f, t, word); a = max(a, word); if (_Style == 12) glow *= 1 - word;
                }
                if (_Ground.w > 0) // a green screen stays clean, and he is solid in front of it
                {
                    if (_Style == 5 || _Style == 6 || _Style == 12) { float all = sm(0.4, 0.6, L.b); if (_Style == 12) f = float3(0.02, 0.08, 0.14) + glow + word * f; else f = lerp(_Style == 5 ? float3(0.13, 0.25, 0.19) : float3(0.05, 0.26, 0.51), f, a); a = max(a * (1 - step(0.5, _Style == 12)), all); }
                    glow = shade = 0;
                }
                float4 r = float4(base.rgb * (1 - a) * (1 - shade) + saturate(f) * a + glow, 1 - (1 - base.a) * (1 - a) * (1 - shade)); r.a = max(r.a, saturate(max(glow.r, max(glow.g, glow.b))));

                if (_Style == 7 && frame > 0) // the film itself: scratches, dust, worn edges
                {
                    float g = dot(r.rgb, float3(0.3, 0.6, 0.1)), f2 = floor(_T * 12); g += (N(p + float2(R1(f2), R1(f2 + 3)) * 512).g - 0.5) * 0.12; 
                    for (int j = 0; j < 4; j++) { float x = R1(float2(floor(_T * 1.5 + j * 0.3), j)) * _Size.x; g += sm(1.8, 0.6, abs(p.x - x - 5 * sin(p.y / 170 + j))) * 0.2 * step(0.45, N(float2(p.y * 0.8, j * 60 + f2 * 5)).r); }
                    float2 spot = floor(p / 90); float2 at = (spot + 0.2 + 0.6 * float2(R1(spot + f2), R1(spot + f2 + 5))) * 90; g -= sm(5, 3, length(p - at + (N(p * 4).rg - 0.5) * 6)) * 0.35 * step(0.985, R1(spot + f2 * 3.7)); g *= 0.98 + 0.03 * sin(_T * 9);
                    float2 v = (p / _Size.xy - 0.5) * (_Size.x > _Size.y ? float2(1.75, 1.69) : float2(1.75, 1.75)); r.rgb = saturate(g) * saturate(1.25 - pow(length(v), 3.2)) * float3(1.06, 0.95, 0.76) + float3(0.05, 0.03, 0.01);
                }
                if (_Style == 10 && frame > 0) // rain
                {
                    if (_Own == 0) r.rgb = lerp(dot(r.rgb, float3(0.3, 0.6, 0.1)) * 0.5, r.rgb, a); 
                    for (int j = 0; j < 2; j++) { float2 u = float2(p.x + p.y * 0.22, p.y); float w = j ? 23 : 37, n = floor(u.x / w), h = R1(float2(n, j)); float y = frac(u.y / (900 + 500 * h) - _T * (1.1 + h * 0.5) - h * 9), x = frac(u.x / w) * w - 4 - h * (w - 8); r.rgb += sm(1.3, 0.4, abs(x)) * sm(0.9, 1, y) * (0.16 + 0.2 * h); }
                }
                return float4(saturate(r.rgb), r.a);
            }
            ENDCG
        }
        Pass { // 5
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float2 p = float2(i.uv.x, 1 - i.uv.y) * _Size.xy; float4 c = tex2Dlod(_MainTex, float4(i.uv, 0, 0));
                for (int n = 0; n < 12; n++)
                {
                    float4 b = _Boxes[n]; if (b.z <= b.x || p.x < b.x - 3 || p.x > b.z + 3 || p.y < b.y || p.y > b.w) continue;
                    float4 under = At(_MainTex, float2(b.x - 5, (b.y + b.w) / 2)); float3 way = _Inks[n].rgb - under.rgb; float k = saturate(dot(c.rgb - under.rgb, way) / max(dot(way, way), 0.001));
                    if (under.a > 0.9 && distance(c.rgb, under.rgb + way * k) < 0.12) c = under; // a letter or its soft edge
                }
                return c;
            }
            ENDCG
        }
    }
}
