// Flat particles: picture x particle color. Writes clean see-through, so the clear background still records right.
Shader "Studio/Flat"
{
    Properties { _MainTex ("Picture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" }
        Cull Off ZWrite Off ZTest Always Blend One OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct v2f { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            v2f vert(appdata_full v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.col = v.color; o.uv = v.texcoord.xy; return o; }
            float4 frag(v2f i) : SV_Target { float4 c = tex2D(_MainTex, i.uv) * i.col; c.rgb *= c.a; return c; }
            ENDCG
        }
    }
}
