Shader "MLS/Water"
{
    Properties { [Normal] _WaveN ("Waves", 2D) = "bump" {} _Deep ("Deep", Color) = (0.010,0.075,0.115,1) _Shallow ("Shallow", Color) = (0.09,0.33,0.33,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } ZWrite Off
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "MLSCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Deep, _Shallow;
            CBUFFER_END
            TEXTURE2D(_WaveN); SAMPLER(sampler_WaveN);
            struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.wp = TransformObjectToWorld(p.xyz); o.cs = TransformWorldToHClip(o.wp); return o; }
            float4 frag(V i) : SV_Target
            {
                float t = _Time.y; float2 x = i.wp.xz; float3 a = UnpackNormal(SAMPLE_TEXTURE2D(_WaveN, sampler_WaveN, x * 0.045 + t * float2(0.012, 0.008))), b = UnpackNormal(SAMPLE_TEXTURE2D(_WaveN, sampler_WaveN, x * 0.11 - t * float2(0.017, -0.011))), c = UnpackNormal(SAMPLE_TEXTURE2D(_WaveN, sampler_WaveN, x * 0.013 + t * 0.004)); float dist = length(i.wp - _WorldSpaceCameraPos); float2 s = (a.xy + b.xy * 0.8 + c.xy) * 0.26 / (1 + dist * 0.004); float3 n = normalize(float3(s.x, 1, s.y));
                float2 uv = i.cs.xy / _ScaledScreenParams.xy; float me = LinearEyeDepth(i.cs.z, _ZBufferParams); float2 ruv = uv + s * 0.05; float d = LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams) - me; if (d < 0) { ruv = uv; d = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams) - me; }
                d = max(d, 0); float3 v = normalize(_WorldSpaceCameraPos - i.wp); float depth = d * max(0.25, v.y); float3 under = SampleSceneColor(ruv); float k = 1 - exp(-depth * 0.42); Light m = GetMainLight(TransformWorldToShadowCoord(i.wp)); float3 body = lerp(_Shallow.rgb, _Deep.rgb, 1 - exp(-depth * 0.22)) * (m.color * 0.55 + _AmbSky.rgb * 0.8); float3 col = lerp(under * exp(-depth * float3(0.34, 0.12, 0.09)), body, k);
                float fr = 0.02 + 0.98 * pow(1 - saturate(dot(n, v)), 5); float3 r = reflect(-v, n); r.y = abs(r.y); col = lerp(col, Env(r, 0.12), fr * 0.9); float3 h = normalize(v + m.direction); col += m.color * pow(saturate(dot(n, h)), 420) * 9 / (1 + dist * 0.03) * m.shadowAttenuation;
                float fn = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, x * 0.05 + t * 0.012).b * 0.6 + SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, x * 0.13 - t * 0.02).g * 0.6; float edge = smoothstep(1.5, 0.05, depth + (sin(t * 0.7 + x.x * 0.05) * 0.25)); col = lerp(col, m.color * 0.7 + _AmbSky.rgb * 0.5, smoothstep(0.70, 0.98, fn * 0.7 + edge * 0.50) * edge * 0.6);
                return float4(Air(col, i.wp), saturate(depth * 5));
            }
            ENDHLSL
        }
    }
}
