Shader "MLS/Foliage"
{
    Properties { _MainTex ("Leaves", 2D) = "white" {} _Color ("Tint", Color) = (1,1,1,1) _Hue ("Other colour, alpha how much", Color) = (1,1,1,0) _Wind ("Wind", Float) = 0.12 _Cut ("Cut-off", Range(0,1)) = 0.42 }
    HLSLINCLUDE
    #include "MLSCommon.hlsl"
    CBUFFER_START(UnityPerMaterial)
    float4 _Color, _Hue; float _Wind, _Cut;
    CBUFFER_END
    TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
    #include "MLSPasses.hlsl"
    V vert(A v)
    {
        V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); float3 root = TransformObjectToWorld(float3(0, 0, 0)); o.wp = TransformObjectToWorld(v.p.xyz); float t = _Time.y; float sway = saturate(v.p.y * 0.1); o.wp.xz += float2(sin(t * 1.1 + root.x * 0.13) + 0.4 * sin(t * 3.1 + o.wp.x), cos(t * 0.9 + root.z * 0.11)) * _Wind * sway * sway * 1.6;
        o.cs = TransformWorldToHClip(o.wp); float3 out_ = normalize(TransformObjectToWorldDir(normalize(v.p.xyz - float3(0, 4.2, 0) + 1e-3))); o.n = normalize(lerp(TransformObjectToWorldNormal(v.n), out_, 0.72)); o.op = v.p.xyz; o.uv = v.uv; return o;
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" } Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_instancing
            float4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv); clip(t.a - _Cut); float3 root = TransformObjectToWorld(float3(0, 0, 0)); float v = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, root.xz * 0.017, 0).g;
                Surf s; s.albedo = lerp(t.rgb * _Color.rgb, dot(t.rgb, float3(0.30, 0.55, 0.15)) * _Hue.rgb, _Hue.a) * lerp(float3(0.75, 0.85, 0.7), float3(1.35, 1.15, 0.85), v); s.normal = normalize(i.n); s.metal = 0; s.smooth = 0.22; s.ao = saturate(0.45 + i.op.y * 0.075); s.wrap = 0.55; s.emission = 0; return float4(Air(Shade(s, i.wp, i.cs), i.wp), 1);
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
            float3 _LightDirection; V sv(A v) { V o = vert(v); o.cs = TransformWorldToHClip(ApplyShadowBias(o.wp, float3(0, 1, 0), _LightDirection)); return o; }
            float4 sf(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cut); return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            #pragma multi_compile_instancing
            float4 df(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cut); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            #pragma multi_compile_instancing
            float4 nf(V i) : SV_Target { clip(SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a - _Cut); return float4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
