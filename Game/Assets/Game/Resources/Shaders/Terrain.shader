Shader "MLS/Terrain"
{
    Properties { _Grass ("Grass", 2D) = "white" {} [Normal] _GrassN ("", 2D) = "bump" {} _Dirt ("Dirt", 2D) = "white" {} [Normal] _DirtN ("", 2D) = "bump" {} _Rock ("Rock", 2D) = "white" {} [Normal] _RockN ("", 2D) = "bump" {} _Sand ("Sand", 2D) = "white" {} [Normal] _SandN ("", 2D) = "bump" {} _Snow ("Snow", 2D) = "white" {} _GridOn ("Building grid", Float) = 0 _GrassT ("Grass colour, alpha how much", Color) = (1,1,1,0) _DirtT ("Dirt colour", Color) = (1,1,1,0) _SandT ("Sand colour", Color) = (1,1,1,0) _RockT ("Rock colour", Color) = (1,1,1,0) _SnowAt ("Snow from, to, worn off", Vector) = (50,60,0,0) }
    HLSLINCLUDE
    #include "MLSCommon.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _GrassT, _DirtT, _SandT, _RockT, _SnowAt; float _GridOn;
    CBUFFER_END
    float3 Hue(float3 c, float4 t) { return lerp(c, dot(c, float3(0.30, 0.55, 0.15)) * t.rgb, t.a); }
    struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; }; struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float4 c : TEXCOORD2; };
    V vert(A v) { V o; o.wp = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(v.n); o.c = v.c; return o; }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+1" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            TEXTURE2D(_Grass); TEXTURE2D(_GrassN); TEXTURE2D(_Dirt); TEXTURE2D(_DirtN); TEXTURE2D(_Rock); TEXTURE2D(_RockN); TEXTURE2D(_Sand); TEXTURE2D(_SandN); TEXTURE2D(_Snow); SAMPLER(sampler_Grass); SAMPLER(sampler_RockN);
            float3 _BuildCentre;
            // two sizes mixed, so the eye finds no repeating tiles
            float4 Two(TEXTURE2D_PARAM(t, s), float2 uv, float k) { return lerp(SAMPLE_TEXTURE2D(t, s, uv), SAMPLE_TEXTURE2D(t, s, uv.yx * 0.27 + 0.37), k); }
            float3 N2(float4 t) { return UnpackNormal(t); }
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n); float2 xz = i.wp.xz; float h = i.wp.y; float slope = 1 - n.y; float4 nz = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, xz * 0.006), nf = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, xz * 0.031 + 0.3); float mixk = 0.35 + 0.3 * nz.g;
                float4 g = Two(TEXTURE2D_ARGS(_Grass, sampler_Grass), xz * 0.095, mixk), d = Two(TEXTURE2D_ARGS(_Dirt, sampler_Grass), xz * 0.08, mixk), a = Two(TEXTURE2D_ARGS(_Sand, sampler_Grass), xz * 0.09, mixk);
                float3 w = Tri(n); float2 rx = i.wp.zy * 0.055, ry = xz * 0.055, rz = i.wp.xy * 0.055; float4 r = SAMPLE_TEXTURE2D(_Rock, sampler_Grass, rx) * w.x + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, ry) * w.y + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, rz) * w.z; float4 r2 = SAMPLE_TEXTURE2D(_Rock, sampler_Grass, rx * 0.21) * w.x + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, ry * 0.21) * w.y + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, rz * 0.21) * w.z; r = lerp(r, r2, 0.45);
                float kd = saturate(smoothstep(0.62, 0.84, nz.r * 0.62 + nf.r * 0.45 + slope * 1.5) * 0.85 + i.c.r * smoothstep(0.15, 0.6, i.c.r * 0.7 + nf.r * 0.5)); float kr = smoothstep(0.13, 0.24, slope + (nf.g - 0.5) * 0.10); float ks = smoothstep(2.9, 1.2, h + (nf.r - 0.5) * 2.2) * (1 - kr); float kw = smoothstep(_SnowAt.x, _SnowAt.y, h + (nz.g - 0.5) * 20 + (nf.r - 0.5) * 16) * smoothstep(0.42, 0.16, slope + (nf.b - 0.5) * 0.2) * (1 - saturate(max(ks, i.c.r)) * _SnowAt.z);
                r.rgb *= 1.25; g.rgb *= 2.5 * lerp(float3(0.78, 0.92, 0.72), float3(1.28, 1.12, 0.92), nz.b) * (0.85 + 0.4 * nf.b); g.rgb = lerp(g.rgb, g.rgb * float3(0.62, 0.72, 0.60), i.c.g);
                g.rgb = Hue(g.rgb, _GrassT); d.rgb = Hue(d.rgb, _DirtT); a.rgb = Hue(a.rgb, _SandT); r.rgb = Hue(r.rgb, _RockT);
                float4 c = lerp(g, d, kd); c = lerp(c, a, ks); c = lerp(c, r, kr); float4 sn = SAMPLE_TEXTURE2D(_Snow, sampler_Grass, xz * 0.07); sn.rgb *= 0.72; c = lerp(c, sn, kw); c.rgb *= 0.86 + 0.28 * nz.r;
                float3 tn = N2(SAMPLE_TEXTURE2D(_GrassN, sampler_RockN, xz * 0.095)) * (1 - kd) + N2(SAMPLE_TEXTURE2D(_DirtN, sampler_RockN, xz * 0.08)) * kd; tn = lerp(tn, N2(SAMPLE_TEXTURE2D(_SandN, sampler_RockN, xz * 0.09)), ks); float3 bx = N2(SAMPLE_TEXTURE2D(_RockN, sampler_RockN, rx)), by = N2(SAMPLE_TEXTURE2D(_RockN, sampler_RockN, ry)), bz = N2(SAMPLE_TEXTURE2D(_RockN, sampler_RockN, rz));
                float3 soft = float3(tn.x, 0, tn.y) * (1 - kr) * (1 - kw * 0.7), hard = (float3(0, bx.y, bx.x) * w.x + float3(by.x, 0, by.y) * w.y + float3(bz.x, bz.y, 0) * w.z) * kr * (1 - kw * 0.6);
                Surf s; s.normal = normalize(n + soft * 0.9 + hard * 1.3); s.albedo = c.rgb; s.metal = 0; float wet = smoothstep(1.1, 0.1, h); s.albedo *= 1 - wet * 0.5; s.smooth = lerp(c.a, 0.75, wet); s.ao = 1; s.wrap = 0; s.emission = 0; float3 o = Shade(s, i.wp, i.cs);
                if (_GridOn > 0.5) { float2 q = abs(frac(xz / 4) - 0.5); float ln = smoothstep(0.47, 0.495, max(q.x, q.y)); float near = smoothstep(46, 10, distance(xz, _BuildCentre.xz)); o = lerp(o, slope < 0.028 && h > 1.4 ? float3(0.25, 0.9, 1.3) : float3(1.2, 0.2, 0.1), ln * near * 0.35); }
                return float4(Air(o, i.wp), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            float3 _LightDirection; V sv(A v) { V o = vert(v); o.cs = TransformWorldToHClip(ApplyShadowBias(o.wp, o.n, _LightDirection)); return o; } float4 sf(V i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            float4 df(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            float4 nf(V i) : SV_Target { return float4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
