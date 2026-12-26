#ifndef MLS_COMMON
#define MLS_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
// set from C# (Look.cs): ambient light, surroundings for reflections, haze and the fog of war
float4 _AmbSky, _AmbSide, _AmbGround, _HazeColor, _HazeSun, _FillDir, _FillColor; float _HazeDensity, _FowOn, _EnvPower;
TEXTURE2D(_EnvTex); SAMPLER(sampler_EnvTex); TEXTURE2D(_FowTex); SAMPLER(sampler_FowTex); TEXTURE2D(_NoiseTex); SAMPLER(sampler_NoiseTex);

float2 DirUV(float3 d) { return float2(atan2(d.z, d.x) * 0.15915494 + 0.5, asin(clamp(d.y, -1, 1)) * 0.31830989 + 0.5); }
float3 Env(float3 d, float rough) { return SAMPLE_TEXTURE2D_LOD(_EnvTex, sampler_EnvTex, DirUV(d), rough * 7.0).rgb * _EnvPower; }
float3 Ambient(float3 n) { return n.y > 0 ? lerp(_AmbSide.rgb, _AmbSky.rgb, n.y) : lerp(_AmbSide.rgb, _AmbGround.rgb, -n.y); }
float3 Tri(float3 n) { float3 w = pow(abs(n), 6); return w / (w.x + w.y + w.z); }

float3 Brdf(float3 n, float3 v, float3 l, float3 alb, float3 f0, float rough)
{
    float3 h = normalize(v + l); float nl = saturate(dot(n, l)), nh = saturate(dot(n, h)), nv = saturate(dot(n, v)) + 1e-4, lh = saturate(dot(l, h)); float a = max(rough * rough, 0.012), a2 = a * a;
    float d = nh * nh * (a2 - 1) + 1; float D = a2 / (3.14159 * d * d); float V = 0.25 / max(0.02, lerp(nl * nv * 2, 1, a) * (0.5 + nl * nv)); float3 F = f0 + (1 - f0) * pow(1 - lh, 5);
    return (alb / 3.14159 * (1 - F) + min(D * V, 60) * F) * nl;
}
struct Surf { float3 albedo, normal, emission; float metal, smooth, ao, wrap; };
float3 Shade(Surf s, float3 wp, float4 cs)
{
    float3 v = normalize(GetWorldSpaceViewDir(wp)); float rough = 1 - s.smooth; float3 alb = s.albedo * (1 - s.metal); float3 f0 = lerp(0.04, s.albedo, s.metal); float ao = s.ao, dao = 1;
    #if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor so = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(cs)); ao *= so.indirectAmbientOcclusion; dao = so.directAmbientOcclusion;
    #endif
    Light m = GetMainLight(TransformWorldToShadowCoord(wp), wp, half4(1, 1, 1, 1)); float3 c = Brdf(s.normal, v, m.direction, alb, f0, rough) * m.color * 3.14159 * m.shadowAttenuation * dao;
    c += alb * s.wrap * m.color * m.shadowAttenuation * saturate(dot(-s.normal, m.direction)) * 0.6; c += Brdf(s.normal, v, normalize(_FillDir.xyz + 1e-4), alb, f0, max(rough, 0.35)) * _FillColor.rgb * 3.14159 * ao;
    #if defined(_ADDITIONAL_LIGHTS)
    uint n = GetAdditionalLightsCount(); for (uint i = 0; i < n; i++) { Light l = GetAdditionalLight(i, wp); c += Brdf(s.normal, v, l.direction, alb, f0, rough) * l.color * 3.14159 * l.distanceAttenuation; }
    #endif
    float3 r = reflect(-v, s.normal); float fr = pow(1 - saturate(dot(s.normal, v)), 5); c += Ambient(s.normal) * alb * ao; c += Env(r, rough) * (f0 + (max(1 - rough, f0) - f0) * fr) * ao * (1 - rough * 0.55);
    return c + s.emission;
}
float Fow(float3 wp) { if (_FowOn < 0.5) return 1; return SAMPLE_TEXTURE2D_LOD(_FowTex, sampler_FowTex, wp.xz / 800 + 0.5, 0).r; }
float3 Air(float3 c, float3 wp)
{
    if (_FowOn > 0.5) { float f = Fow(wp); float g = dot(c, float3(0.3, 0.59, 0.11)); float3 dim = lerp(c, g.xxx * float3(0.72, 0.86, 1.05), 0.6) * 0.42; c = lerp(dim * smoothstep(0, 0.4, f) + float3(0.012, 0.017, 0.024) * (1 - smoothstep(0, 0.4, f)), c, smoothstep(0.5, 1, f)); }
    if (_HazeDensity > 0) { float3 d = wp - _WorldSpaceCameraPos; float L = length(d); float h = 1 - exp(-pow(L * _HazeDensity, 1.6)); float sun = pow(saturate(dot(d / L, _MainLightPosition.xyz)), 6); c = lerp(c, _HazeColor.rgb + _HazeSun.rgb * sun, h); }
    return c;
}
#endif
