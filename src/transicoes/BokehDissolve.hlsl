// BokehDissolve, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float radius = 0.05;
static const int blades = 0;
static const float threshold = 0.7;
static const float intensity = 1.0;
static const int TAPS = 16;
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float hash12(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float highlight(float4 c_, float t)
{
    float lum = dot(c_.rgb, float3(0.2126, 0.7152, 0.0722));
    if (t >= 1.0)
    {
        return 0.0;
    }
    float h = smoothstep(t, 1.0, lum);
    return h * h * c_.a;
}
float4 transition(float2 uv)
{
    float t = 1.0 - abs(2.0 * progress - 1.0);
    float k = t * t * (3.0 - 2.0 * t);
    float w = smoothstep(0.35, 0.65, progress);
    float r = radius * k;
    float boost = 12.0 * intensity * k;
    float n = blades >= 3 ? ((float)(blades)) : 0.0;
    float sector = n > 0.0 ? 2.0 * 3.141592653589793 / n : 1.0;
    float apothem = cos(0.5 * sector);
    float2 cell = floor(uv * float2(ratio, 1.0) * 997.0);
    float spin = 2.0 * 3.141592653589793 * hash12(cell);
    float jitter = hash12(cell + 17.0);
    bool useFrom = w < 1.0;
    bool useTo = w > 0.0;
    float4 s0 = ((float4)(0.0));
    float4 s1 = ((float4)(0.0));
    float t0_ = 0.0;
    float t1_ = 0.0;
    float3 l0 = ((float3)(0.0));
    float3 l1 = ((float3)(0.0));
    if (useFrom)
    {
        float4 c_ = getFromColor(uv);
        float h = highlight(c_, threshold);
        float wt = 1.0 + boost * h;
        s0 = wt * float4(c_.rgb * c_.a, c_.a);
        t0_ = wt;
        l0 = h * c_.rgb;
    }
    if (useTo)
    {
        float4 c_ = getToColor(uv);
        float h = highlight(c_, threshold);
        float wt = 1.0 + boost * h;
        s1 = wt * float4(c_.rgb * c_.a, c_.a);
        t1_ = wt;
        l1 = h * c_.rgb;
    }
    for (int i = 0; i < TAPS; i++)
    {
        float fi = ((float)(i));
        float a = fi * 2.39996323 + spin;
        float d = sqrt((fi + jitter) / ((float)(TAPS)));
        if (n > 0.0)
        {
            float s = gmod(a, sector) - 0.5 * sector;
            d *= apothem / cos(s);
        }
        float2 st = mirror(uv + r * d * float2(cos(a) / ratio, sin(a)));
        if (useFrom)
        {
            float4 c_ = getFromColor(st);
            float h = highlight(c_, threshold);
            float wt = 1.0 + boost * h;
            s0 += wt * float4(c_.rgb * c_.a, c_.a);
            t0_ += wt;
            l0 += h * c_.rgb;
        }
        if (useTo)
        {
            float4 c_ = getToColor(st);
            float h = highlight(c_, threshold);
            float wt = 1.0 + boost * h;
            s1 += wt * float4(c_.rgb * c_.a, c_.a);
            t1_ += wt;
            l1 += h * c_.rgb;
        }
    }
    float4 b = lerp(useFrom ? s0 / t0_ : ((float4)(0.0)), useTo ? s1 / t1_ : ((float4)(0.0)), (float4)(w));
    if (b.a <= 0.0)
    {
        return ((float4)(0.0));
    }
    float3 rgb = b.rgb / b.a;
    float3 light = lerp(l0, l1, (float3)(w)) * (intensity * k * 4.0 / ((float)(TAPS + 1)));
    rgb = 1.0 - (1.0 - clamp(rgb, (float3)(0.0), (float3)(1.0))) * exp(-light);
    return float4(rgb, b.a);
}
