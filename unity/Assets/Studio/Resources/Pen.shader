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
    }
}
