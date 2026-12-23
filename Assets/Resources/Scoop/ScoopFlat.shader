// Couleur unie sans lumière : flèches (visibles à travers tout) et étincelles.
Shader "Scoop/Flat"
{
    Properties { _Tint ("Teinte", Vector) = (1, 1, 1, 1) [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4 }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Transparent+100" }
        Pass
        {
            ZTest [_ZTest]
            CGPROGRAM
            #pragma vertex ScoopVert
            #pragma fragment frag
            #include "ScoopLighting.cginc"
            float4 _Tint;
            float4 frag(ScoopV2F i) : SV_Target { return float4(_Tint.rgb, 1.0); }
            ENDCG
        }
    }
}
