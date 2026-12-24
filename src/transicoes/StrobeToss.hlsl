// StrobeToss, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int flashes = 7;
static const float pop = 0.5;
static const float dim = 0.35;
static const float4 border = float4(0.96, 0.95, 0.92, 1.0);
static const int MAX_FLASHES = 10;
static const float PI = 3.14159265;
float growth(float t)
{
    return smoothstep(0.5, 1.0, t);
}
float4 pose(float t, float2 box)
{
    float u = 1.0 - pow(1.0 - clamp(t / 0.8, 0.0, 1.0), 1.6);
    float g = growth(t);
    float a = PI + 0.35 - (PI + 0.2) * u;
    float2 r = float2(lerp((0.5 * box.x + 0.15 * length(box) + 0.07) / 0.93, 0.31 * max(box.x, 1.0), sqrt(u)), 0.3);
    float2 c_ = r * float2(cos(a), sin(a)) + float2(0.0, 0.04);
    return float4(c_ * (1.0 - g), lerp(0.3, 1.0, g * g), 0.9 * (u - 0.5) * (1.0 - g) * (1.0 - g) - 0.6 * (1.0 - u));
}
float edgeDist(float2 l, float4 P, float2 box)
{
    float2 e = abs(l) - 0.5 * box * P.z;
    return max(e.x, e.y);
}
float4 card(float4 acc, float2 q, float2 box, float t, float age, float shadow, float flash, float px)
{
    float4 P = pose(t, box);
    float k = 1.0 - growth(t);
    float c_ = cos(P.w), s = sin(P.w);
    float2x2 rot = float2x2(c_, -s, s, c_);
    float2 l = mul((q - P.xy), rot);
    float ds = edgeDist(l - mul(float2(0.018, -0.026), rot) * k, P, box);
    acc.rgb *= 1.0 - 0.5 * shadow * sqrt(k) * (1.0 - smoothstep(-0.02, 0.03, ds));
    float d = edgeDist(l, P, box);
    float aa = px * clamp(k * 12.0, 1e-4, 1.0);
    float cov = clamp(0.5 - d / aa, 0.0, 1.0);
    float4 col = getToColor(clamp(l / (box * P.z) + 0.5, (float2)(0.0), (float2)(1.0)));
    col = lerp(col, border, (float4)(clamp(0.5 + (d + 0.016 * sqrt(k)) / aa, 0.0, 1.0)));
    col.rgb *= 1.0 - 0.3 * clamp(age, 0.0, 1.0) * k;
    col.rgb = lerp(col.rgb, ((float3)(1.0)), (float3)(flash * k));
    return lerp(acc, col, (float4)(cov));
}
float4 transition(float2 uv)
{
    float2 box = float2(ratio, 1.0);
    float2 q = (uv - 0.5) * box;
    float px = 0.002;
    float p = progress;
    float4 acc = getFromColor(uv);
    acc.rgb *= 1.0 - clamp(dim, 0.0, 1.0) * smoothstep(0.0, 0.5, p);
    float n = clamp(((float)(flashes)), 2.0, ((float)(MAX_FLASHES)));
    for (int i = 1; i <= MAX_FLASHES; i++)
    {
        float t = ((float)(i)) / (n + 1.0);
        if (((float)(i)) > n || t > p)
        {
            break;
        }
        float age = (p - t) * (n + 1.0);
        acc = card(acc, q, box, t, age, smoothstep(0.0, 0.6, age), 0.0, px);
    }
    float last = min(floor(p * (n + 1.0)), n);
    float flash = clamp(pop, 0.0, 1.0) * step(1.0, last) * exp(-(p * (n + 1.0) - last) * 9.0);
    acc = card(acc, q, box, p, -1.0, 1.0, 0.6 * flash, px);
    acc.rgb += 0.15 * flash * (1.0 - growth(p));
    return acc;
}
