// Passes for Pen.cs. Shapes are filled "stencil, then cover": works for any curve, with smooth edges.
// Stencil: low 7 bits = inside the shape being drawn, top bit = inside the clip.
Shader "Studio/Pen"
{
    Properties { _Clip ("Clip", Int) = 0 }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        HLSLINCLUDE
        struct Vert { float2 pos; float2 uv; float4 col; };
        StructuredBuffer<Vert> _Verts;
        int _Start;
        float2 _Size;
        struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float4 col : COLOR; };
        V2F vert(uint id : SV_VertexID)
        {
            Vert v = _Verts[_Start + id];
            V2F o;
            o.pos = float4(v.pos / _Size * 2 - 1, 0.5, 1); // pixel rows run down; Unity textures store the bottom row first
            o.uv = v.uv; o.col = v.col;
            return o;
        }
        float4 flat(V2F i) : SV_Target { return float4(i.col.rgb * i.col.a, i.col.a); }
        // uv 0 = solid; elsewhere a soft round glow
        float4 soft(V2F i) : SV_Target
        {
            float r = length(i.uv), a = i.col.a * (r < 0.4 ? lerp(1, 0.35, r / 0.4) : lerp(0.35, 0, saturate((r - 0.4) / 0.6)));
            return float4(i.col.rgb * a, a);
        }
        Texture2D _Letters; SamplerState sampler_Letters;
        float4 text(V2F i) : SV_Target { float a = i.col.a * _Letters.Sample(sampler_Letters, i.uv).a; return float4(i.col.rgb * a, a); }
        Texture2D _Picture; SamplerState sampler_Picture;
        float4 image(V2F i) : SV_Target { float4 c = _Picture.Sample(sampler_Picture, i.uv); c.a *= i.col.a; return float4(c.rgb * c.a, c.a); }
        // Drawn fire: moving noise, cut into four flat colors. uv: x to the side, y up from the foot, 1 = about one tongue.
        // col: time, half the width (below 0: a mane round a head at 0,0), height, how solid.
        float hash(int2 p) { uint h = (uint)p.x * 374761393u + (uint)p.y * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffffu) / 16777216.0 * 6.2831853; }
        float grad(int2 p, float2 d) { float s, c; sincos(hash(p), s, c); return dot(float2(c, s), d); }
        float noise(float2 p) { int2 i = (int2)floor(p); float2 f = p - i, u = f * f * f * (f * (f * 6 - 15) + 10); return 0.5 + 0.72 * lerp(lerp(grad(i, f), grad(i + int2(1, 0), f - float2(1, 0)), u.x), lerp(grad(i + int2(0, 1), f - float2(0, 1)), grad(i + int2(1, 1), f - 1), u.x), u.y); }
        float4 fire(V2F i) : SV_Target
        {
            float x = i.uv.x, y = i.uv.y, t = i.col.r, wide = i.col.g, high = i.col.b, v, edge = 1;
            if (wide > 0)
            {
                float side = x / wide; y += 0.45 * (1 - side * side) + 0.35 * (noise(float2(x * 0.9, t * 0.8)) - 0.5); // a round foot
                float X = x + (noise(float2(x * 0.7, y * 0.5 - t * 1.5)) - 0.5) * 2.2 * min(1, y * 0.45) + (noise(float2(x * 1.6, y * 1.1 - t * 2.6)) - 0.5) * 0.8 * min(1, y * 0.6);
                float f = noise(float2(X * 1.05 + 6.2, y * 0.3 - t * 1.5)) * 0.68 + noise(float2(X * 2.2 + 7, y * 0.7 - t * 2.8)) * 0.32;
                float reach = max(1 - pow(abs(side), 2.4), 0) * (0.62 + 0.6 * noise(float2(x * 0.5 + t * 0.2, t * 0.45))), q = y / high / max(reach, 0.001);
                v = reach < 0.02 ? -1 : (1 - q) * 0.72 + (f - 0.5) * 1.7 * smoothstep(-0.05, 0.4, q) + 0.06; edge = saturate(y / max(fwidth(y), 0.0001));
            }
            else
            {
                float up = smoothstep(-1.5, high * 0.55, y), q = max(0, y) / high, r = 1.55 * pow(saturate(1 - q), 0.62);
                float X = x + ((noise(float2(x * 0.6, y * 0.5 - t * 1.6)) - 0.5) * 2.4 + (noise(float2(x * 1.5, y * 1.1 - t * 2.8)) - 0.5) * 0.9) * up;
                float f = noise(float2(X * 1.25 + 6, y * 0.42 - t * 1.9)) * 0.64 + noise(float2(X * 2.6 + 7, y * 0.9 - t * 3.2)) * 0.36;
                float core = 1 - (y < 0 ? length(float2(x, y * 1.02)) : abs(lerp(x, X, 0.25 * smoothstep(0, 1, y)))) / max(r, 0.05);
                v = max(core, -1) * 0.75 * (1 - q * 0.5) + (f - 0.5) * (0.9 + 1.5 * up) + 0.12 - 0.1 * q; v *= 1 - smoothstep(0.95, 1.2, q);
            }
            float e = clamp(fwidth(v), 0.0001, 0.12) * 0.7; float4 k = smoothstep(float4(0.16, 0.32, 0.5, 0.72) - e, float4(0.16, 0.32, 0.5, 0.72) + e, v);
            float3 c = lerp(lerp(lerp(float3(0.77, 0.11, 0.07), float3(0.95, 0.33, 0.07), k.y), float3(1, 0.66, 0.13), k.z), float3(1, 0.94, 0.6), k.w); float a = k.x * edge * i.col.a;
            return float4(c * a, a);
        }
        ENDHLSL

        Pass { ColorMask 0 Stencil { WriteMask 127 Comp Always PassFront IncrWrap PassBack DecrWrap }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment flat
            ENDHLSL }
        Pass { ColorMask 0 Stencil { Ref 1 WriteMask 127 Comp Always Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment flat
            ENDHLSL }
        Pass { Blend One OneMinusSrcAlpha Stencil { Ref [_Clip] WriteMask 127 Comp Less Pass Zero Fail Zero }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment flat
            ENDHLSL }
        Pass { Blend One One Stencil { Ref [_Clip] WriteMask 127 Comp Less Pass Zero Fail Zero }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment flat
            ENDHLSL }
        Pass { Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment soft
            ENDHLSL }
        Pass { Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment soft
            ENDHLSL }
        // clip on, clip off
        Pass { ColorMask 0 Stencil { Ref 128 ReadMask 127 Comp Less Pass Replace }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment flat
            ENDHLSL }
        Pass { ColorMask 0 Stencil { Comp Always Pass Zero }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment flat
            ENDHLSL }
        Pass { Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment text
            ENDHLSL }
        Pass { Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment image
            ENDHLSL }
        Pass { Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment fire
            #pragma target 3.5
            ENDHLSL }
        // felt marker: cover that makes darker
        Pass { Blend DstColor OneMinusSrcAlpha, Zero One Stencil { Ref [_Clip] WriteMask 127 Comp Less Pass Zero Fail Zero }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment flat
            ENDHLSL }
    }
}
