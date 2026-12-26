// Physically based surface with panel detail projected in object space, so models need no texture coordinates.
Shader "MLS/Surface"
{
    Properties
    {
        _Color ("Colour", Color) = (0.6,0.6,0.6,1) _MaskTex ("Tone, occlusion, wear, smoothness", 2D) = "white" {} [Normal] _NormalTex ("Normal", 2D) = "bump" {} _Scale ("Tiles per metre", Float) = 0.12
        _Metal ("Metal", Range(0,1)) = 0.3 _Smooth ("Smoothness", Range(0,1)) = 0.6 _Bump ("Relief", Range(0,2)) = 1 [HDR] _Emis ("Emission", Color) = (0,0,0,0) _EmisMode ("0 plain, 1 windows, 2 lights", Float) = 0 _LightTex ("Lights", 2D) = "black" {}
        _Cut ("Construction height", Float) = 1000 [HDR] _CutGlow ("Construction glow", Color) = (0.3,1.2,2.2,1) _Burn ("Damage", Range(0,1)) = 0 _Fres ("Edge light", Float) = 0
    }
    HLSLINCLUDE
    #include "MLSCommon.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _Color, _Emis, _CutGlow, _MaskTex_ST; float _Scale, _Metal, _Smooth, _Bump, _EmisMode, _Cut, _Burn, _Fres;
    CBUFFER_END
    TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex); TEXTURE2D(_NormalTex); SAMPLER(sampler_NormalTex); TEXTURE2D(_LightTex); SAMPLER(sampler_LightTex);
    #include "MLSPasses.hlsl"
    V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.wp = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(v.n); o.op = v.p.xyz; o.uv = v.uv; return o; }
    void Cut(V i) { if (_Cut < 900) { float n = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, i.wp.xz * 0.21 + i.wp.y * 0.13, 0).r; clip(_Cut + n * 0.7 - i.wp.y); } }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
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
            #pragma multi_compile_instancing
            float4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); Cut(i);
                float3 n = normalize(i.n); float3 on = normalize(TransformWorldToObjectDir(n)); float3 w = Tri(on); float3 p = i.op * _Scale;
                float2 ux = p.zy, uy = p.xz, uz = p.xy;
                float4 m = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, ux) * w.x + SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uy) * w.y + SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, uz) * w.z;
                float3 nx = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, ux)), ny = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uy)), nz = UnpackNormal(SAMPLE_TEXTURE2D(_NormalTex, sampler_NormalTex, uz));
                float3 bn = normalize(on + (float3(0, nx.y, nx.x) * w.x + float3(ny.x, 0, ny.y) * w.y + float3(nz.x, nz.y, 0) * w.z) * _Bump);
                Surf s; s.normal = normalize(TransformObjectToWorldDir(bn)); s.wrap = 0; s.ao = 1; s.emission = _Emis.rgb;
                float tone = m.r; float wear = m.b; float3 col = _Color.rgb;
                if (_EmisMode > 0.5 && _EmisMode < 1.5) { s.albedo = col * m.r; s.metal = _Metal; s.smooth = m.a * _Smooth; s.emission = _Emis.rgb * m.g * saturate(1 - abs(on.y) * 1.6); }
                else { s.ao = m.g; s.albedo = lerp(col * tone * 1.15, float3(0.52, 0.50, 0.47) * tone, wear * 0.55); s.metal = lerp(_Metal, 0.95, wear * 0.7); s.smooth = saturate(m.a * _Smooth * 1.35); }
                if (_EmisMode > 1.5) { float2 q = p * 0.5; s.emission = _Emis.rgb * SAMPLE_TEXTURE2D(_LightTex, sampler_LightTex, abs(on.x) > 0.5 ? i.op.zy * _Scale * 0.6 : i.op.xz * _Scale * 0.6).r * saturate(1 - abs(on.y) * 1.5) * saturate(1 - abs(on.z) * 1.5); }
                if (_Burn > 0.01) { float b = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, i.op.xz * 0.11 + i.op.y * 0.07).r; float k = smoothstep(1 - _Burn * 0.85, 1.15 - _Burn * 0.6, b + 0.25); s.albedo *= 1 - k * 0.85; s.smooth *= 1 - k * 0.7; s.emission *= 1 - k; }
                float3 v = normalize(GetWorldSpaceViewDir(i.wp)); if (_Fres > 0) s.emission += _Color.rgb * _Fres * pow(1 - saturate(dot(s.normal, v)), 3);
                float3 c = Shade(s, i.wp, i.cs); if (_Cut < 900) { float nn = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, i.wp.xz * 0.21 + i.wp.y * 0.13, 0).r; c += _CutGlow.rgb * smoothstep(0.55, 0, _Cut + nn * 0.7 - i.wp.y); }
                return float4(Air(c, i.wp), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex sv
            #pragma fragment sf
            #pragma multi_compile_instancing
            float3 _LightDirection;
            V sv(A v) { V o = vert(v); float4 c = TransformWorldToHClip(ApplyShadowBias(o.wp, o.n, _LightDirection));
            #if UNITY_REVERSED_Z
            c.z = min(c.z, UNITY_NEAR_CLIP_VALUE);
            #else
            c.z = max(c.z, UNITY_NEAR_CLIP_VALUE);
            #endif
            o.cs = c; return o; }
            float4 sf(V i) : SV_Target { Cut(i); return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            #pragma multi_compile_instancing
            float4 df(V i) : SV_Target { Cut(i); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            #pragma multi_compile_instancing
            float4 nf(V i) : SV_Target { Cut(i); return float4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
