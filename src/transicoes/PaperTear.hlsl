// PaperTear, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float roughness = 0.12;
static const float tilt = 0.1;
static const float rim = 0.012;
static const float4 paper = float4(1.0, 0.98, 0.94, 1.0);
static const float4 shadow = float4(0.0, 0.0, 0.0, 0.35);
float tri(float x)
{
    return abs(frac(x) - 0.5) - 0.25;
}
float meander(float y)
{
    return 0.5 * ratio + roughness * (0.5 * sin(y * 4.7 + 1.3) + 0.25 * sin(y * 11.3 + 4.1));
}
float tear(float y)
{
    return meander(y) + roughness * (0.1 * sin(y * 29.0 + 0.7) + 0.35 * tri(y * 19.0 + sin(y * 7.0)) + 0.12 * tri(y * 47.0 + 0.6 * sin(y * 13.0)));
}
float fibers(float y, float seed)
{
    return rim * (0.7 + 0.3 * sin(y * 37.0 + seed) + 0.4 * tri(y * 83.0 + seed));
}
float2 unfold(float2 q, float away, float lean)
{
    return float2(q.x + away + lean * q.y, q.y);
}
float4 torn(float4 bg, float4 col, float e, float limit, float aa)
{
    float4 c_ = float4(lerp(col.rgb, paper.rgb, (float3)(clamp(0.5 + e / aa, 0.0, 1.0) * paper.a)), col.a);
    return lerp(bg, c_, (float4)(clamp(0.5 - (e - limit) / aa, 0.0, 1.0)));
}
float4 transition(float2 uv)
{
    float p = progress;
    float away = p * p * (0.5 * ratio + 0.1 + roughness + 2.0 * rim);
    float lean = tilt * p * (2.0 - p);
    float fiber = smoothstep(0.0, 0.15, p);
    float aa = 0.002 * fiber + 1e-6;
    float2 q = float2(uv.x * ratio, uv.y);
    float2 l = unfold(q, away, lean);
    float2 r = unfold(float2(ratio - q.x, q.y), away, lean);
    float el = l.x - tear(l.y);
    float er = r.x - (ratio - tear(r.y));
    float2 sq = q - float2(0.01, 0.0);
    float dl = unfold(sq, away, lean).x - meander(sq.y);
    float dr = unfold(float2(ratio - sq.x, sq.y), away, lean).x - (ratio - meander(sq.y));
    float4 to = getToColor(uv);
    float sh = shadow.a * (1.0 - smoothstep(-0.02, 0.08, min(dl, dr)));
    float4 c_ = float4(lerp(to.rgb, shadow.rgb, (float3)(sh)), to.a);
    if (r.x >= 0.0)
    {
        c_ = torn(c_, getFromColor(float2(1.0 - r.x / ratio, r.y)), er, fibers(r.y, 2.0) * 1.5 * fiber, aa);
    }
    if (l.x >= 0.0)
    {
        c_ = torn(c_, getFromColor(float2(l.x / ratio, l.y)), el, fibers(l.y, 0.0) * fiber, aa);
    }
    return c_;
}
