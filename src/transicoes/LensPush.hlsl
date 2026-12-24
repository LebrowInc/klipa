// LensPush, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(-1.0, 0.0);
static const float strength = 0.7;
static const float fringe = 0.5;
static const float blur = 0.35;
static const int SAMPLES = 24;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float4 strip(float2 q, float2 d)
{
    if (q.x >= 0.0 && q.x <= 1.0 && q.y >= 0.0 && q.y <= 1.0)
    {
        return getFromColor(q);
    }
    return getToColor(mirror(q + d));
}
float4 transition(float2 uv)
{
    float2 ad = abs(direction);
    float2 d = ((float2)sign(direction)) * step((float2)(0.4142 * max(ad.x, ad.y)), ad);
    if (dot(d, d) == 0.0)
    {
        d = float2(-1.0, 0.0);
    }
    float p = progress;
    float pos = p * p * p * (p * (p * 6.0 - 15.0) + 10.0);
    float speed = 30.0 * p * p * (1.0 - p) * (1.0 - p) / 1.875;
    float len = clamp(blur, 0.0, 1.0) * 0.25 * speed;
    float h = 1.0 - abs(2.0 * p - 1.0);
    float hs = h * h * (3.0 - 2.0 * h);
    float k = clamp(strength, 0.0, 1.0) * 0.75 * hs;
    float ca = clamp(fringe, 0.0, 1.0) * 0.06 * hs;
    float2 aspect = float2(ratio, 1.0);
    float r = length((uv - 0.5) * aspect) / length(0.5 * aspect);
    float r2 = r * r;
    float jitter = hash(uv * aspect * 731.0);
    float3 col = ((float3)(0.0));
    float3 wsum = ((float3)(0.0));
    float alpha = 0.0;
    for (int i = 0; i < SAMPLES; i++)
    {
        float t = (((float)(i)) + 0.5) / ((float)(SAMPLES));
        float3 w = float3(t, 1.0 - abs(2.0 * t - 1.0), 1.0 - t);
        float2 q = 0.5 + (uv - 0.5) * (1.0 - k + k * r2) * (1.0 - ca * (1.0 - t) * r2);
        float b = frac((((float)(i)) * 7.0 + jitter) / ((float)(SAMPLES))) - 0.5;
        float4 c_ = strip(q - d * clamp(pos + len * b, 0.0, 1.0), d);
        col += w * c_.rgb * c_.a;
        wsum += w * c_.a;
        alpha += c_.a;
    }
    col /= max(wsum, ((float3)(1e-5)));
    col *= 1.0 - 0.45 * k * r2;
    return float4(col, alpha / ((float)(SAMPLES)));
}
