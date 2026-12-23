Shader "Scoop/Solid"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} _CanGlow ("Clignote", Float) = 0 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex ScoopVert
            #pragma fragment frag
            #include "ScoopLighting.cginc"
            sampler2D _MainTex;
            float _CanGlow;
            float4 frag(ScoopV2F i) : SV_Target
            {
                float3 c = ScoopLit(tex2D(_MainTex, i.uv).rgb, i.world, i.normal);
                return float4(lerp(c, float3(1.0, 0.94, 0.3), _CanGlow * _ScoopGlow * 0.6), 1.0);
            }
            ENDCG
        }
    }
}
