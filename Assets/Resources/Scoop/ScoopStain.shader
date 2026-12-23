Shader "Scoop/Stain"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -2, -2
            CGPROGRAM
            #pragma vertex ScoopVert
            #pragma fragment frag
            #include "ScoopLighting.cginc"
            sampler2D _MainTex;
            float4 frag(ScoopV2F i) : SV_Target
            {
                float4 t = tex2D(_MainTex, i.uv);
                clip(t.a - 0.01);
                float3 c = ScoopLit(t.rgb, i.world, i.normal);
                return float4(lerp(c, float3(1.0, 0.94, 0.3), _ScoopGlow * 0.6), t.a);
            }
            ENDCG
        }
    }
}
