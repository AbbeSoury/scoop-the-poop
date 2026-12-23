// Affiche l'image basse résolution en plein écran, avec le tramage et les couleurs réduites.
Shader "Scoop/Screen"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Opaque" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "ScoopLighting.cginc"
            sampler2D _MainTex;
            struct V2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            struct In { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            V2F vert(In v) { V2F o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.uv; return o; }

            float Bayer2(float2 a) { a = floor(a); return frac(a.x / 2.0 + a.y * a.y * 0.75); }
            float Bayer4(float2 a) { return Bayer2(0.5 * a) * 0.25 + Bayer2(a); }

            float4 frag(V2F i) : SV_Target
            {
                float3 c = tex2D(_MainTex, i.uv).rgb;
                c = saturate(floor(c * 24.0 + Bayer4(floor(i.uv * _ScoopRes.xy * 2.0))) / 24.0);
                #ifndef UNITY_COLORSPACE_GAMMA
                c = ScoopToLinear(c);
                #endif
                return float4(c, 1.0);
            }
            ENDCG
        }
    }
}
