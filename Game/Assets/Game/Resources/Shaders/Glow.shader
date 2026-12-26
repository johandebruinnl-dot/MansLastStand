// Everything that shines or is see-through. _Kind: 0 textured, 1 atmosphere shell, 2 shield, 3 engine flame, 4 sun, 5 planet rings, 6 hologram, 7 window glass, 8 water that stands in a door
Shader "MLS/Glow"
{
    Properties { _MainTex ("Texture", 2D) = "white" {} [HDR] _Color ("Colour", Color) = (1,1,1,1) _Kind ("Kind", Float) = 0 _P ("Parameters", Vector) = (0,0,0,0) _SunPos ("Sun", Vector) = (0,0,0,1) _Soft ("Soft edges", Float) = 0 _Cut ("Construction height", Float) = 1000 [HideInInspector] _Src ("", Float) = 5 [HideInInspector] _Dst ("", Float) = 1 [HideInInspector] _Cull ("", Float) = 0 [HideInInspector] _ZT ("", Float) = 4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" } Blend [_Src] [_Dst] ZWrite Off Cull [_Cull] ZTest [_ZT]
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "MLSCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _P, _SunPos, _MainTex_ST; float _Kind, _Soft, _Cut, _Src, _Dst, _Cull, _ZT;
            CBUFFER_END
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; float4 c : COLOR; float2 uv : TEXCOORD0; float3 wp : TEXCOORD1; float3 n : TEXCOORD2; float3 op : TEXCOORD3; };
            V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.wp = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.c = v.c; o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw; o.n = TransformObjectToWorldNormal(v.n); o.op = v.p.xyz; return o; }
            float4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.wp), n = normalize(i.n); int k = (int)(_Kind + 0.5); float soft = 1;
                if (_Soft > 0) { float d = LinearEyeDepth(SampleSceneDepth(i.cs.xy / _ScaledScreenParams.xy), _ZBufferParams) - LinearEyeDepth(i.cs.z, _ZBufferParams); soft = saturate(d * _Soft); }
                if (k == 1) { float3 L = normalize(_SunPos.w > 0.5 ? _SunPos.xyz - i.wp : _SunPos.xyz); float e = saturate(dot(-n, v)); float day = smoothstep(-0.35, 0.35, dot(-n * -1, L) * 1.0 + 0.0); float g = pow(saturate(e * _P.x), _P.y); float3 c = lerp(float3(1.0, 0.42, 0.18), _Color.rgb, smoothstep(-0.15, 0.35, dot(n, L))); return float4(c * g * day * _Color.a, 1); }
                if (k == 2) { float f = pow(1 - abs(dot(n, v)), 2.5); float h = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.op.xz * 6 + i.op.y * 3).r * abs(n.y) + SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.op.zy * 6).r * (1 - abs(n.y)); float w = smoothstep(0.35, 0, abs(length(i.op - _P.xyz) - (1 - _P.w) * 1.5)) ; return float4(_Color.rgb * (f * 0.9 + h * (0.25 + w * 1.6) + w * 0.35) * _P.w, 1); }
                if (k == 3) { float l = saturate(-i.op.z); float r = length(i.op.xy) / max(0.05, 0.5); float nse = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, float2(atan2(i.op.y, i.op.x) * 0.3, l * 0.8 + _Time.y * 2.6)).g; float f = pow(1 - l, 1.7) * (0.75 + 0.5 * nse) * pow(abs(dot(n, v)), 1.4); float dia = 0.75 + 0.35 * cos(l * 22); float3 c = lerp(_Color.rgb, float3(1, 1, 1) * max(_Color.r, max(_Color.g, _Color.b)), pow(1 - l, 5) * 0.7); return float4(c * f * dia * _P.x, 1); }
                if (k == 4) { float3 o = normalize(i.op); float a = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, DirUV(o) * float2(9, 5) + _Time.y * 0.004).r, b = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, DirUV(o) * float2(23, 12) - _Time.y * 0.007).g; float l = pow(saturate(dot(n, v)), 0.45); float g = a * 0.6 + b * 0.5; float3 c = _Color.rgb * (0.55 + g * 1.1) * lerp(0.42, 1.25, l); c = lerp(c, c * float3(1, 0.62, 0.35), (1 - l) * 0.7 + smoothstep(0.55, 0.3, g) * 0.5); return float4(c, 1); }
                if (k == 5) { float r = (length(i.op.xz) - _P.x) / (_P.y - _P.x); if (r < 0 || r > 1) discard; float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(r, 0.5)); float3 c0 = TransformObjectToWorld(float3(0, 0, 0)); float3 L = normalize(_SunPos.w > 0.5 ? _SunPos.xyz - c0 : _SunPos.xyz); float3 q = i.wp - c0; float al = dot(q, L); float sh = al < 0 ? smoothstep(_P.z * 0.96, _P.z * 1.02, length(q - L * al)) : 1; return float4(t.rgb * _Color.rgb * (0.12 + 1.6 * sh), t.a * 0.95); }
                if (k == 7) { clip(_Cut - i.wp.y); float f = pow(1 - abs(dot(n, v)), 3); float3 r = reflect(-v, n); float g = pow(saturate(dot(r, _MainLightPosition.xyz)), 260); float3 c = _Color.rgb * (_AmbSky.rgb * 0.5 + _MainLightColor.rgb * 0.10 * saturate(dot(n, _MainLightPosition.xyz))) + Env(r, 0.08) * (0.25 + 0.75 * f) + _MainLightColor.rgb * g * 3; return float4(c, saturate(_Color.a + f * 0.62 + g)); }
                if (k == 8) { float r = length(i.op.xy); if (r > 1) discard; float t = _Time.y * (1 + _P.w * 2.5); float2 u = i.op.xy; float a = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, u * 0.42 + float2(t * 0.021, -t * 0.016)).r, b = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, u * 0.85 - float2(t * 0.030, t * 0.023) + a * 0.12).g; float w = sin(r * 17 - t * 2.2 + a * 11 + b * 6) * 0.5 + 0.5; float hi = pow(saturate(w * 0.55 + b * 0.62), 7); float sp = _P.z * exp(-pow((r - _P.y * 0.8) * 8, 2)) * saturate(1.5 - _P.y); float e = smoothstep(0.80, 1.0, r); float3 c = _Color.rgb * (0.16 + 0.42 * a * w + 0.25 * b + e * e * 1.5 + sp * 1.8) + (_Color.rgb * 0.5 + 0.5) * (hi * 1.1 + sp * 0.5); float o = smoothstep(_P.x * 1.12, _P.x * 1.12 - 0.12, r); return float4(c + _Color.rgb * smoothstep(0.10, 0, abs(r - _P.x * 1.06)) * (1 - step(0.995, _P.x)) * 3, saturate(0.86 + e * 0.14) * o); }
                if (k == 6) { float ln = 0.75 + 0.25 * sin(i.wp.y * 14 - _Time.y * 6); float f = pow(1 - abs(dot(n, v)), 1.6); return float4(_Color.rgb * (0.30 + f * 1.4) * ln, _Color.a); }
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.c * _Color; t.a *= soft; t.a *= smoothstep(2, 24, length(_WorldSpaceCameraPos - i.wp) * (_FowOn > 0.5 ? 1 : 6)); if (_FowOn > 0.5) t.a *= smoothstep(0.4, 0.9, Fow(i.wp)); if (_Dst < 1.5) { t.rgb *= t.a; t.a = 1; } else if (_P.x > 0.5) t.rgb *= _MainLightColor.rgb * 0.36 + _AmbSky.rgb * 0.7; return t;
            }
            ENDHLSL
        }
    }
}
