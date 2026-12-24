// LightRays, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.6);
static const float drift = 0.15;
static const float reach = 0.6;
static const float threshold = 0.65;
static const float intensity = 1.5;
static const float3 tint = float3(1.0, 0.82, 0.55);
static const int TAPS = 20;
static const float SHAFTS = 23.0;
static const float PI = 3.141592653589793;
float hash12(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float shaftNoise(float t, float n, float seed)
{
    float x = t * n;
    float i = floor(x);
    float f = x - i;
    float a = hash12(float2(gmod(i, n), seed));
    float b = hash12(float2(gmod(i + 1.0, n), seed));
    return lerp(a, b, f * f * (3.0 - 2.0 * f));
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float3 glow(float4 c_, float knee)
{
    float lum = dot(c_.rgb, float3(0.2126, 0.7152, 0.0722));
    return c_.rgb * c_.a * smoothstep(knee, knee + 0.2, lum);
}
float3 light(float2 st, float knee, float m)
{
    if (m <= 0.0)
    {
        return glow(getFromColor(st), knee);
    }
    if (m >= 1.0)
    {
        return glow(getToColor(st), knee);
    }
    return lerp(glow(getFromColor(st), knee), glow(getToColor(st), knee), (float3)(m));
}
float4 transition(float2 uv)
{
    float p = progress;
    float amount = p < 0.5 ? smoothstep(0.0, 0.5, p) : 1.0 - smoothstep(0.5, 1.0, p);
    float peak = amount * amount * amount;
    float m = smoothstep(0.46, 0.54, p);
    float4 fromColor = getFromColor(uv);
    float4 toColor = getToColor(uv);
    if (amount <= 0.0)
    {
        return m < 0.5 ? fromColor : toColor;
    }
    float2 origin = center + float2(drift * (p - 0.5), 0.0);
    float len = reach * amount;
    float knee = lerp(threshold, 0.75 * threshold, peak);
    float jitter = hash12(floor(uv * float2(ratio, 1.0) * 997.0));
    float3 rays = ((float3)(0.0));
    float total = 0.0;
    for (int i = 0; i < TAPS; i++)
    {
        float s = (((float)(i)) + jitter) / ((float)(TAPS));
        float w = exp(-2.0 * s);
        float3 hue = lerp(((float3)(1.0)), tint, (float3)(smoothstep(0.0, 0.6, s)));
        rays += w * hue * light(mirror(lerp(uv, origin, (float2)(s * len))), knee, m);
        total += w;
    }
    float2 d = (uv - origin) * float2(ratio, 1.0);
    float turn = length(d) > 1e-6 ? atan2(d.y, d.x) / (2.0 * PI) + 0.5 : 0.0;
    float shafts = 0.6 * shaftNoise(frac(turn + 0.03 * p), SHAFTS, 1.0) + 0.4 * shaftNoise(frac(turn - 0.05 * p), 2.0 * SHAFTS + 1.0, 7.0);
    rays *= lerp(1.0, lerp(0.2, 1.6, smoothstep(0.15, 0.85, shafts)), smoothstep(0.0, 0.3, length(d)));
    rays *= intensity * amount * (1.0 + 3.0 * peak) / total;
    rays = 0.9 * (1.0 - exp(-rays));
    float4 c_ = lerp(float4(fromColor.rgb * fromColor.a, fromColor.a), float4(toColor.rgb * toColor.a, toColor.a), (float4)(m));
    if (c_.a <= 0.0)
    {
        return ((float4)(0.0));
    }
    float3 base = min(c_.rgb / c_.a * (1.0 + 0.2 * peak), (float3)(1.0));
    return float4(base + rays - base * rays, c_.a);
}
