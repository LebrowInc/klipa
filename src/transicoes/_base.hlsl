// Começo comum das transições: cada arquivo desta pasta é colado depois deste. progress vai de 0 a 1; ratio é a largura dividida pela altura.
cbuffer C : register(b0) { float4 c[24]; };
Texture2D t0 : register(t0); Texture2D t1 : register(t1); SamplerState sm : register(s0);
struct V { float4 p : SV_Position; float2 uv : TEXCOORD0; };
static float progress, ratio;
// c[2].zw = 1 vira o sentido (espelhado, de cabeça para baixo) sem virar o vídeo; c[3] = cor escolhida, nas que têm cor
float2 lado(float2 p) { return float2(c[2].z > 0.5 ? 1 - p.x : p.x, c[2].w > 0.5 ? p.y : 1 - p.y); }
float4 getFromColor(float2 p) { return float4(t0.SampleLevel(sm, lado(p), 0).rgb, 1); }
float4 getToColor(float2 p) { return float4(t1.SampleLevel(sm, lado(p), 0).rgb, 1); }
float gmod(float a, float b) { return a - b * floor(a / b); }
float2 gmod(float2 a, float2 b) { return a - b * floor(a / b); }
float3 gmod(float3 a, float3 b) { return a - b * floor(a / b); }
float4 gmod(float4 a, float4 b) { return a - b * floor(a / b); }
float4 transition(float2 uv);
float4 T(V i) : SV_Target { progress = c[2].x; ratio = c[2].y; return float4(saturate(transition(lado(i.uv)).rgb), 1); }
