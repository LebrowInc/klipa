// Anaglyph, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float depth = 0.035;
float luma(float3 c_)
{
    return dot(c_, float3(0.299, 0.587, 0.114));
}
float4 transition(float2 uv)
{
    float p = progress;
    float look = smoothstep(0.0, 0.28, p) * (1.0 - smoothstep(0.72, 1.0, p));
    float d = depth * look * (1.35 - 0.9 * uv.y) / ratio;
    float2 l = 1.0 - abs(1.0 - abs(uv + float2(d, 0.0)));
    float2 r = 1.0 - abs(1.0 - abs(uv - float2(d, 0.0)));
    float sl = smoothstep(0.42, 0.68, p);
    float sr = smoothstep(0.3, 0.56, p);
    float4 L = lerp(getFromColor(l), getToColor(l), (float4)(sl));
    float4 R = lerp(getFromColor(r), getToColor(r), (float4)(sr));
    float red = lerp(L.r, 1.1 * luma(L.rgb), 0.9 * look);
    float3 cyan = lerp(R.rgb, ((float3)(luma(R.rgb))) * float3(0.0, 1.0, 1.05), (float3)(0.85 * look));
    return float4(red, cyan.g, cyan.b, lerp(L.a, R.a, 0.5));
}
