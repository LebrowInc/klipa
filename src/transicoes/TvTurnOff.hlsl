// TvTurnOff, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float4 color = float4(0.0, 0.0, 0.0, 1.0);
static const float glow = 1.0;
float4 getColor(float2 uv, bool isFrom)
{
    return isFrom ? getFromColor(uv) : getToColor(uv);
}
float4 screen(float2 uv, float t, bool isFrom)
{
    float collapse = smoothstep(0.0, 0.4, t);
    float shrink = smoothstep(0.3, 0.65, t);
    float fade = 0.4 * smoothstep(0.75, 1.0, t);
    float radius = 0.01 * (1.0 - fade);
    float2 size = float2(lerp(0.5 * ratio, radius, shrink), lerp(0.5, radius, collapse));
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float2 q = clamp(0.5 + 0.5 * p / size, (float2)(0.0), (float2)(1.0));
    float4 c_ = getColor(q, isFrom);
    float white = smoothstep(0.4, 1.0, collapse);
    float4 light = float4(lerp(min(c_.rgb * (1.0 + 2.0 * collapse), (float3)(1.0)), ((float3)(1.0)), (float3)(white)), c_.a);
    float2 d = abs(p) - size;
    float dist = length(max(d, (float2)(0.0))) + min(max(d.x, d.y), 0.0);
    float inside = clamp(1.0 - dist / 0.004, 0.0, 1.0);
    float4 mid = getColor(((float2)(0.5)), isFrom);
    float4 halo = float4(lerp(lerp(mid.rgb, ((float3)(1.0)), (float3)(0.7)), float3(1.0, 0.92, 0.8), (float3)(shrink)), mid.a);
    float h = 1.0 - exp(-2.0 * glow * white * exp(-max(dist, 0.0) / (0.02 + 0.04 * shrink)));
    float4 col = lerp(color, halo, (float4)(h * (1.0 - fade)));
    return lerp(col, light, (float4)(inside * (1.0 - fade)));
}
float4 transition(float2 uv)
{
    if (progress < 0.5)
    {
        return screen(uv, 2.0 * progress, true);
    }
    return screen(uv, 2.0 - 2.0 * progress, false);
}
