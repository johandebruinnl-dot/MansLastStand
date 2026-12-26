// The ground of other worlds: dust, stone, ice or crusted lava, in the colours of the world.
Shader "MLS/Regolith"
{
    Properties { _Rock ("Rock", 2D) = "white" {} [Normal] _RockN ("", 2D) = "bump" {} _Sand ("Dust", 2D) = "white" {} [Normal] _SandN ("", 2D) = "bump" {} _Low ("Dark dust", Color) = (0.2,0.2,0.2,1) _High ("Light dust", Color) = (0.4,0.4,0.4,1) _Stone ("Stone", Color) = (0.3,0.3,0.3,1) _Wet ("Shine", Float) = 0 _Lava ("Lava", Float) = 0 }
    HLSLINCLUDE
    #include "MLSCommon.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _Low, _High, _Stone; float _Wet, _Lava;
    CBUFFER_END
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
            TEXTURE2D(_Rock); TEXTURE2D(_RockN); TEXTURE2D(_Sand); TEXTURE2D(_SandN); SAMPLER(sampler_Rock); SAMPLER(sampler_RockN);
            float L(float3 c) { return dot(c, float3(0.3, 0.59, 0.11)); }
            // c: r bright dust thrown out of craters, g ground pressed flat by wheels, b deep places
            float4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n); float2 xz = i.wp.xz; float slope = 1 - n.y; float4 nz = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, xz * 0.0045 + 0.2), nf = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, xz * 0.027 + 0.6); float3 w = Tri(n);
                float2 rx = i.wp.zy * 0.05, ry = xz * 0.05, rz = i.wp.xy * 0.05; float r = L(SAMPLE_TEXTURE2D(_Rock, sampler_Rock, rx).rgb) * w.x + L(SAMPLE_TEXTURE2D(_Rock, sampler_Rock, ry).rgb) * w.y + L(SAMPLE_TEXTURE2D(_Rock, sampler_Rock, rz).rgb) * w.z; float r2 = L(SAMPLE_TEXTURE2D(_Rock, sampler_Rock, ry * 0.23 + 0.4).rgb); r = lerp(r, r2, 0.4);
                float s = lerp(L(SAMPLE_TEXTURE2D(_Sand, sampler_Rock, xz * 0.11).rgb), L(SAMPLE_TEXTURE2D(_Sand, sampler_Rock, xz.yx * 0.031 + 0.3).rgb), 0.5); float kr = smoothstep(0.10, 0.24, slope + (nf.g - 0.5) * 0.14 + (nz.b - 0.5) * 0.10);
                float3 dust = lerp(_Low.rgb, _High.rgb, saturate(nz.r * 0.9 + (nf.r - 0.5) * 0.5 + i.c.r * 0.55 - i.c.b * 0.5)) * (0.55 + s * 1.1); float3 stone = _Stone.rgb * (0.35 + r * 2.1); float3 c = lerp(dust, stone, kr); c *= 1 - 0.38 * i.c.g;
                float3 tn = UnpackNormal(SAMPLE_TEXTURE2D(_SandN, sampler_RockN, xz * 0.11)) + UnpackNormal(SAMPLE_TEXTURE2D(_SandN, sampler_RockN, xz.yx * 0.031)) * 0.7; float3 bx = UnpackNormal(SAMPLE_TEXTURE2D(_RockN, sampler_RockN, rx)), by = UnpackNormal(SAMPLE_TEXTURE2D(_RockN, sampler_RockN, ry)), bz = UnpackNormal(SAMPLE_TEXTURE2D(_RockN, sampler_RockN, rz));
                float3 soft = float3(tn.x, 0, tn.y) * (1 - kr) * (1 - 0.6 * i.c.g), hard = (float3(0, bx.y, bx.x) * w.x + float3(by.x, 0, by.y) * w.y + float3(bz.x, bz.y, 0) * w.z) * (0.25 + kr);
                Surf q; q.normal = normalize(n + soft * 0.9 + hard); q.albedo = c; q.metal = 0; q.smooth = lerp(0.12 + 0.1 * i.c.g, 0.72, _Wet * saturate(0.45 + nf.b * 0.8)); q.ao = 1 - 0.35 * i.c.b; q.wrap = 0; q.emission = 0;
                if (_Lava > 0) { float a = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, xz * 0.012 + _Time.y * 0.0006).g, b = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, xz * 0.05).r; float v = smoothstep(0.045, 0.0, abs(a - 0.5 + (b - 0.5) * 0.16)) * (1 - i.c.g) * smoothstep(0.35, 0.05, slope); v = max(v, i.c.b * i.c.b * (0.5 + b)); q.emission = float3(3.2, 0.72, 0.10) * v * _Lava * (0.75 + 0.25 * sin(_Time.y * 0.7 + a * 40)); }
                return float4(Air(Shade(q, i.wp, i.cs), i.wp), 1);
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
