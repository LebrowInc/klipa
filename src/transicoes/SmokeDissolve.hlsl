// SmokeDissolve, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(0.5, 0.1);
static const float scale = 2.5;
static const float spread = 0.4;
static const float softness = 0.5;
static const float4 color = float4(0.86, 0.86, 0.88, 1.0);
float hash12(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float vnoise(float2 v)
{
    float2 i = floor(v);
    float2 f = frac(v);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash12(i), hash12(i + float2(1.0, 0.0)), f.x), lerp(hash12(i + float2(0.0, 1.0)), hash12(i + float2(1.0, 1.0)), f.x), f.y);
}
float fbm(float2 v)
{
    float sum = 0.0;
    float amp = 0.5;
    for (int i = 0; i < 4; i++)
    {
        sum += amp * vnoise(v);
        v = mul(v, float2x2(1.6, 1.2, -1.2, 1.6)) + 5.3;
        amp *= 0.5;
    }
    return sum / 0.9375;
}
float4 transition(float2 uv)
{
    float p = progress;
    float2 pos = (uv - 0.5) * float2(ratio, 1.0);
    float len = length(direction);
    float2 dir = len > 1e-4 ? direction / len : ((float2)(0.0));
    float ext = 0.5 * (abs(dir.x) * ratio + abs(dir.y)) + 1e-4;
    float along = len > 1e-4 ? 0.5 + 0.5 * dot(pos, dir) / ext : 0.5;
    float arrive = (p / 0.45) * (1.0 + spread) - spread * along;
    float leave = ((p - 0.55) / 0.45) * (1.0 + spread) - spread * along;
    float body = smoothstep(0.0, 1.0, arrive) * (1.0 - smoothstep(0.0, 1.0, leave));
    float m = smoothstep(0.48, 0.52, p);
    if (body <= 0.0)
    {
        return m < 0.5 ? getFromColor(uv) : getToColor(uv);
    }
    float2 q = (pos - direction * (p - 0.5)) * scale;
    float2 churn = float2(0.5 * p, -0.35 * p);
    float2 warp = float2(fbm(q + float2(3.1, 1.7) + churn), fbm(q + float2(8.3, 2.8) - churn));
    float2 w = q + 1.1 * (warp - 0.5);
    float n = fbm(w);
    float lit_ = 0.53 * (vnoise(w) - vnoise(w + float2(0.0, 0.2)));
    float wisp = vnoise(w * 3.3 - 2.0 * churn) - 0.5;
    float edge = 2.0 * body - (1.0 - smoothstep(0.1, 0.6, n)) + 1.6 * body * (1.0 - body) * wisp;
    float d = smoothstep(0.0, softness, edge) * lerp(0.5, 1.0, smoothstep(0.2, 0.9, body));
    float4 base = (float4)0;
    if (m <= 0.0)
    {
        base = getFromColor(uv);
    }
    else
    {
        if (m >= 1.0)
        {
            base = getToColor(uv);
        }
        else
        {
            float4 a = getFromColor(uv);
            float4 b = getToColor(uv);
            base = lerp(float4(a.rgb * a.a, a.a), float4(b.rgb * b.a, b.a), (float4)(m));
            base = base.a > 0.0 ? float4(base.rgb / base.a, base.a) : ((float4)(0.0));
        }
    }
    if (d <= 0.0)
    {
        return base;
    }
    float shade = 0.92 + 1.3 * lit_;
    shade *= lerp(0.76, 1.04, smoothstep(0.25, 0.75, n));
    shade = lerp(1.0, shade, 0.3 + 0.7 * d);
    float3 smoke = clamp(color.rgb * shade, (float3)(0.0), (float3)(1.0));
    return lerp(base, float4(smoke, color.a), (float4)(d));
}
