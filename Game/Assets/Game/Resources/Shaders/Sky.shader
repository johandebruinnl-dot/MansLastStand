Shader "MLS/Sky"
{
    Properties { _Mode ("0 Earth, 1 space", Float) = 0 _Neb ("Nebula", 2D) = "black" {} _Power ("Nebula strength", Float) = 1 _Tint ("Nebula tint", Color) = (1,1,1,1) _Turn ("Rotation", Float) = 0 _Zenith ("Sky overhead", Color) = (0.10,0.24,0.52,1) _CloudAmt ("Clouds", Float) = 0.85 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #include "MLSCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Tint, _Zenith; float _Mode, _Power, _Turn, _CloudAmt;
            CBUFFER_END
            TEXTURE2D(_Neb); SAMPLER(sampler_Neb);
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; }; V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float3 h3(float3 p) { p = frac(p * float3(0.1031, 0.1030, 0.0973)); p += dot(p, p.yxz + 33.33); return frac((p.xxy + p.yxx) * p.zyx); }
            float3 Stars(float3 d, float k, float dens, float size) { float3 q = d * k, c = floor(q), r = h3(c); if (r.x > dens) return 0; float3 o = (h3(c + 7) - 0.5) * 0.6; float l = length(frac(q) - 0.5 - o); float b = pow(r.y, 5) * 1.6 + 0.10; return exp(-l * l * size) * b * lerp(float3(1, 0.72, 0.5), float3(0.65, 0.8, 1.25), r.z); }
            float4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float3 L = _MainLightPosition.xyz; float sd = saturate(dot(d, L));
                if (_Mode < 0.5)
                {
                    float y = saturate(d.y); float3 c = lerp(_HazeColor.rgb, _Zenith.rgb, pow(y, 0.45)); float2 uv = d.xz / (d.y + 0.12) * 0.22 + _Time.y * 0.0012; float cl = SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, uv, 0).r * 0.65 + SAMPLE_TEXTURE2D_LOD(_NoiseTex, sampler_NoiseTex, uv * 2.7, 0).g * 0.35; float a = smoothstep(0.48, 0.72, cl) * smoothstep(0.0, 0.18, d.y); c = lerp(c, lerp(float3(0.62, 0.66, 0.74), float3(1.25, 1.18, 1.08), smoothstep(0.75, 0.5, cl)), a * _CloudAmt); c += _MainLightColor.rgb * (pow(sd, 900) * 8 + pow(sd, 12) * 0.10); return float4(d.y < 0 ? _HazeColor.rgb : c, 1);
                }
                float s = sin(_Turn), co = cos(_Turn); d.xz = float2(d.x * co - d.z * s, d.x * s + d.z * co); float3 c = SAMPLE_TEXTURE2D_LOD(_Neb, sampler_Neb, DirUV(d), 0).rgb * _Tint.rgb * _Power + float3(0.0016, 0.0020, 0.0034); c += Stars(d, 90, 0.10, 130) * 1.6 + Stars(d, 210, 0.16, 70) * 0.8 + Stars(d, 38, 0.035, 420) * 3.4; return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
