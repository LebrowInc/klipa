// LightStreaks, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float reach = 0.6;
static const float threshold = 0.7;
static const float intensity = 1.5;
static const float3 tint = float3(0.45, 0.7, 1.0);
static const float blur = 0.1;
static const bool vertical = false;
static const int BLUR_TAPS = 6;
static const int STREAK_TAPS = 11;
float hash12(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float4 frame(float2 st, float m)
{
    if (m <= 0.0)
    {
        return getFromColor(st);
    }
    if (m >= 1.0)
    {
        return getToColor(st);
    }
    return lerp(getFromColor(st), getToColor(st), (float4)(m));
}
float3 glow(float4 c_, float knee)
{
    float lum = dot(c_.rgb, float3(0.2126, 0.7152, 0.0722));
    return c_.rgb * c_.a * smoothstep(knee, knee + 0.2, lum);
}
float4 light(float2 st, float m, bool incoming)
{
    if (m <= 0.0)
    {
        return getFromColor(st);
    }
    if (m >= 1.0)
    {
        return getToColor(st);
    }
    return incoming ? getToColor(st) : getFromColor(st);
}
float lightWeight(float m, bool incoming)
{
    if (m <= 0.0 || m >= 1.0)
    {
        return 1.0;
    }
    return incoming ? 2.0 * m : 2.0 * (1.0 - m);
}
float4 transition(float2 uv)
{
    float p = progress;
    float amount = p < 0.5 ? smoothstep(0.0, 0.5, p) : pow(2.0 - 2.0 * p, 3.0);
    float peak = amount * amount * amount;
    float m = smoothstep(0.44, 0.56, p);
    float2 axis = vertical ? float2(0.0, 1.0) : float2(1.0, 0.0);
    float jitter = hash12(floor(uv * float2(ratio, 1.0) * 997.0)) - 0.5;
    float smear = blur * amount;
    float3 base = ((float3)(0.0));
    float alpha = 0.0;
    float total = 0.0;
    for (int i = 0; i < BLUR_TAPS; i++)
    {
        float t = (((float)(i)) + 0.5 + jitter) / ((float)(BLUR_TAPS)) - 0.5;
        float w = 1.0 - abs(t);
        total += w;
        bool incoming = gmod(((float)(i)), 2.0) > 0.5;
        w *= lightWeight(m, incoming);
        float4 c_ = light(mirror(uv + axis * t * smear), m, incoming);
        base += w * c_.rgb * c_.a;
        alpha += w * c_.a;
    }
    base /= total;
    alpha /= total;
    float falloff = 0.25 * reach * amount;
    float knee = lerp(threshold, 0.8 * threshold, peak);
    float3 streak = glow(frame(uv, m), knee);
    float weights = 1.0;
    for (int k = 1; k <= STREAK_TAPS; k++)
    {
        float d = exp(0.14 * (((float)(k)) + 0.8 * jitter)) - 1.0;
        float span = 0.14 * (d + 1.0);
        float3 hue = lerp(((float3)(1.0)), tint, (float3)(smoothstep(0.0, 0.8, d)));
        hue *= exp(-d * float3(0.6, 0.2, -0.15));
        float w = exp(-d) * span * 4.0;
        bool incoming = gmod(((float)(k)), 2.0) > 0.5;
        float4 ahead = light(mirror(uv + axis * d * falloff), m, incoming);
        float4 behind = light(mirror(uv - axis * d * falloff), m, !incoming);
        streak += w * hue * (glow(ahead, knee) * lightWeight(m, incoming) + glow(behind, knee) * lightWeight(m, !incoming));
        weights += 2.0 * w;
    }
    streak *= intensity * amount * (0.6 + 2.4 * peak) * 2.0 / weights;
    streak = 0.85 * (1.0 - exp(-streak));
    base = min(base * (1.0 + 0.2 * peak), ((float3)(alpha)));
    float3 color = base + streak - base * streak;
    float a = alpha + max(streak.r, max(streak.g, streak.b)) * (1.0 - alpha);
    return float4(clamp(color / max(a, 1e-5), (float3)(0.0), (float3)(1.0)), a);
}
