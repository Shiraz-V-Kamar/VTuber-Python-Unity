// Pass 0: glitch, torn and shifted strips. Pass 1: ready for the video file (first row on top, plain colors). Pass 2: lay the pop-ups on top.
Shader "Studio/Post"
{
    Properties { _MainTex ("", 2D) = "black" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex;
        float4 _Strips[16]; // top, height, shift (0..1 of the picture)
        int _Count, _Solid;
        ENDCG
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                for (int k = _Count - 1; k >= 0; k--) { // later strips were torn from earlier ones
                    float4 s = _Strips[k];
                    float y = 1 - uv.y;
                    if (y < s.x || y >= s.x + s.y) continue;
                    float x = uv.x - s.z;
                    if (x >= 0 && x <= 1) uv.x = x;
                    else if (!_Solid) return 0;
                }
                return tex2Dlod(_MainTex, float4(uv, 0, 0));
            }
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2Dlod(_MainTex, float4(i.uv.x, 1 - i.uv.y, 0, 0));
                return float4(c.rgb / max(c.a, 0.004), c.a);
            }
            ENDCG
        }
        Pass {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 frag(v2f_img i) : SV_Target { return tex2Dlod(_MainTex, float4(i.uv, 0, 0)); }
            ENDCG
        }
    }
}
