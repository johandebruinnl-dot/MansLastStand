// shadow and depth passes; the including shader defines  void Move(inout float3 posOS, float3 nOS, float2 uv)  and  void Cut(V i)
struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V { float4 cs : SV_POSITION; float3 wp : TEXCOORD0; float3 n : TEXCOORD1; float3 op : TEXCOORD2; float2 uv : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };
