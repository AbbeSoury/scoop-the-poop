// Éclairage rétro commun : ambiance ciel/sol, deux lampes, brouillard, sommets accrochés à une grille.
// Tout est calculé ici, sans lumière Unity : le rendu est le même en Built-in et en URP.
#ifndef SCOOP_LIGHTING
#define SCOOP_LIGHTING
#include "UnityCG.cginc"

float4 _ScoopSky, _ScoopGround, _ScoopFogColor;   // couleurs déjà linéaires
float4 _ScoopLamp;                                // rgb linéaire, a = portée
float4 _ScoopLampA, _ScoopLampB;                  // xyz = position, w = puissance
float4 _ScoopFog;                                 // x = début, y = fin, z = exposition, w = décroissance des lampes
float4 _ScoopRes;                                 // xy = demi-résolution de l'image
float _ScoopGlow;                                 // 0 à 1, clignotement des saletés restantes

struct ScoopIn { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
struct ScoopV2F { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; float3 normal : TEXCOORD2; };

float4 ScoopSnap(float4 p) { p.xy = floor(p.xy / p.w * _ScoopRes.xy + 0.5) / _ScoopRes.xy * p.w; return p; }

ScoopV2F ScoopVert(ScoopIn v)
{
    ScoopV2F o;
    o.pos = ScoopSnap(UnityObjectToClipPos(v.vertex));
    o.uv = v.uv;
    o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.normal = UnityObjectToWorldNormal(v.normal);
    return o;
}

float3 ScoopToLinear(float3 c) { return lerp(c / 12.92, pow((c + 0.055) / 1.055, 2.4), step(0.04045, c)); }
float3 ScoopToSrgb(float3 c) { c = saturate(c); return lerp(c * 12.92, 1.055 * pow(c, 1.0 / 2.4) - 0.055, step(0.0031308, c)); }

float ScoopLampAt(float4 lamp, float3 world, float3 n)
{
    float3 d = lamp.xyz - world;
    float r = max(length(d), 0.001);
    float k = saturate(1.0 - pow(r / _ScoopLamp.a, 4.0));
    return max(dot(n, d / r), 0.0) * pow(max(r, 0.3), -_ScoopFog.w) * k * k * lamp.w;
}

// Reçoit et rend des couleurs sRGB : l'image basse résolution est stockée telle quelle.
float3 ScoopLit(float3 srgb, float3 world, float3 normal)
{
    float3 n = normalize(normal);
    float3 light = lerp(_ScoopGround.rgb, _ScoopSky.rgb, 0.5 + 0.5 * n.y)
        + _ScoopLamp.rgb * (ScoopLampAt(_ScoopLampA, world, n) + ScoopLampAt(_ScoopLampB, world, n));
    float3 c = ScoopToLinear(srgb) * light / 3.14159;
    float fog = saturate((distance(world, _WorldSpaceCameraPos.xyz) - _ScoopFog.x) / (_ScoopFog.y - _ScoopFog.x));
    return ScoopToSrgb(lerp(c, _ScoopFogColor.rgb, fog) * _ScoopFog.z);
}
#endif
