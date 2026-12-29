// Pass 0: glitch, torn and shifted strips. Pass 1: ready for the video file (first row on top, plain colors). Pass 2: lay the pop-ups on top. Pass 3: his part, with round corners and a white edge when it is a box.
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
        int _Count, _Solid, _Impact, _Key; // _Impact: 1 black and white, 2 swapped; _Key: leave the green screen green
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
                float4 c = tex2Dlod(_MainTex, float4(uv, 0, 0));
                if (_Impact == 0 || (_Key && c.g > 0.8 && c.r < 0.2 && c.b < 0.2)) return c;
                float ink = smoothstep(0.33, 0.345, dot(c.rgb, float3(0.3, 0.59, 0.11)) / max(c.a, 0.004));
                return float4((_Impact == 2 ? 1 - ink : ink).xxx * c.a, c.a);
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
        Pass {
            Blend One OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            float4 _Box; // width, height, corner, edge in pixels
            float4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2Dlod(_MainTex, float4(i.uv, 0, 0)); if (_Box.z < 0.5) return c;
                float2 q = abs(i.uv - 0.5) * _Box.xy - _Box.xy / 2 + _Box.z; float far = length(max(q, 0)) + min(max(q.x, q.y), 0) - _Box.z;
                c = lerp(c, 1, saturate(far + _Box.w + 0.5)); return c * saturate(0.5 - far);
            }
            ENDCG
        }
    }
}
