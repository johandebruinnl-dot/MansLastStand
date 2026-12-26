Shader "MLS/Planet"
{
    Properties { _Map ("Surface, alpha water or glow", 2D) = "white" {} [Normal] _MapN ("Relief", 2D) = "bump" {} _Clouds ("Clouds", 2D) = "black" {} _Night ("City lights", 2D) = "black" {} _CloudAmt ("Clouds", Float) = 0 _NightAmt ("Night", Float) = 0 _GlowAmt ("Own light", Float) = 0 _Ocean ("Sea shine", Float) = 0 _Tint ("Tint", Color) = (1,1,1,1) _Bump ("Relief", Float) = 1 _Rim ("Air", Color) = (0.3,0.55,1,1) _RimAmt ("Air amount", Float) = 0 _SunPos ("Sun position, w=1", Vector) = (0,0,0,1) _Hover ("Selected", Float) = 0 _RingIn ("Ring shadow", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "MLSCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _Tint, _Rim, _SunPos, _RingIn; float _CloudAmt, _NightAmt, _GlowAmt, _Ocean, _Bump, _RimAmt, _Hover;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float3 t : TEXCOORD3; };
        V vert(A v) { V o; o.wp = TransformObjectToWorld(v.p.xyz); o.cs = TransformWorldToHClip(o.wp); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; o.t = TransformObjectToWorldDir(normalize(float3(-v.p.z, 0, v.p.x) + 1e-4)); return o; }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            TEXTURE2D(_Map); SAMPLER(sampler_Map); TEXTURE2D(_MapN); SAMPLER(sampler_MapN); TEXTURE2D(_Clouds); SAMPLER(sampler_Clouds); TEXTURE2D(_Night);
            float4 frag(V i) : SV_Target
            {
                float3 n0 = normalize(i.n), t = normalize(i.t), b = cross(n0, t); float4 m = SAMPLE_TEXTURE2D(_Map, sampler_Map, i.uv); float3 q = UnpackNormal(SAMPLE_TEXTURE2D(_MapN, sampler_MapN, i.uv)); float3 n = normalize(n0 + (t * q.x + b * q.y) * _Bump); float3 L = normalize(_SunPos.w > 0.5 ? _SunPos.xyz - i.wp : _SunPos.xyz); float3 v = normalize(_WorldSpaceCameraPos - i.wp); float nl0 = dot(n0, L); float day = smoothstep(-0.08, 0.22, nl0);
                float3 col = lerp(m.rgb, m.rgb * 0.6 + float3(0.012, 0.052, 0.125), m.a * _Ocean) * _Tint.rgb; float2 cu = i.uv + float2(_Time.y * 0.0006, 0); float2 fu = i.uv * float2(2, 1); float det = SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, fu * 9 + _Time.y * 0.0005).r * 0.6 + SAMPLE_TEXTURE2D(_NoiseTex, sampler_NoiseTex, fu * 31).g * 0.4; float cl = SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, cu).r; cl = saturate(cl * (0.35 + 1.25 * det) + (det - 0.62) * 0.5 * smoothstep(0, 0.3, cl)) * _CloudAmt; col *= 0.72 + 0.56 * det; float sh = SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, cu + float2(dot(L, t), dot(L, b)) * 0.004).r * _CloudAmt; float3 lit = col * saturate(dot(n, L)) * 2.3 * (1 - sh * 0.45); float3 h = normalize(L + v); lit += _Ocean * m.a * (1 - cl) * (pow(saturate(dot(n, h)), 700) * 0.5 + pow(saturate(dot(n0, h)), 60) * 0.10) * float3(1.0, 0.88, 0.70) * day; lit = lerp(lit, float3(0.94, 0.96, 1.0) * (saturate(nl0 * 0.95 + 0.05) * 1.75), cl);
                float term = smoothstep(0.30, 0.0, abs(nl0 - 0.05)) * _RimAmt; lit = lerp(lit, lit * float3(1.3, 0.72, 0.45), term * 0.45); lit += SAMPLE_TEXTURE2D(_Night, sampler_Map, i.uv).rgb * _NightAmt * (1 - day) * (1 - cl * 0.8) * 0.9 + m.rgb * m.a * _GlowAmt; lit += col * 0.006; float fr = pow(1 - saturate(dot(n0, v)), 3.2); lit = lerp(lit, _Rim.rgb * (day * 1.7), saturate(fr * _RimAmt)); lit += float3(0.2, 0.75, 1.2) * _Hover * pow(1 - saturate(dot(n0, v)), 2.2); return float4(lit, 1);
            }
            ENDHLSL
        }
        Pass { Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment df
            float4 df(V i) : SV_Target { return i.cs.z; }
            ENDHLSL }
        Pass { Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment nf
            float4 nf(V i) : SV_Target { return float4(normalize(i.n), 0); }
            ENDHLSL }
    }
}
