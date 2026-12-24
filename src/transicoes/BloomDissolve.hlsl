// BloomDissolve, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float spread = 0.25;
static const float threshold = 0.6;
static const float intensity = 1.5;
static const float3 tint = float3(1.0, 0.9, 0.75);
static const int PAIRS = 10;
static const float GOLDEN_ANGLE = 2.399963;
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
float4 image(float2 st, float m)
{
    if (m <= 0.0)
    {
        float4 c_ = getFromColor(st);
        return float4(c_.rgb * c_.a, c_.a);
    }
    if (m >= 1.0)
    {
        float4 c_ = getToColor(st);
        return float4(c_.rgb * c_.a, c_.a);
    }
    float4 a = getFromColor(st);
    float4 b = getToColor(st);
    return lerp(float4(a.rgb * a.a, a.a), float4(b.rgb * b.a, b.a), (float4)(m));
}
float3 glow(float4 c_, float knee)
{
    float lum = dot(c_.rgb, float3(0.2126, 0.7152, 0.0722));
    return c_.rgb * smoothstep(knee, knee + max(0.3 * (1.0 - knee), 1e-3), lum);
}
float4 transition(float2 uv)
{
    float p = progress;
    float amount = 4.0 * p * (1.0 - p);
    float peak = amount * amount;
    float flood = peak * peak * peak;
    float m = smoothstep(0.44, 0.56, p);
    if (amount <= 0.0)
    {
        return m < 0.5 ? getFromColor(uv) : getToColor(uv);
    }
    float4 c_ = image(uv, m);
    if (c_.a <= 0.0)
    {
        return ((float4)(0.0));
    }
    c_.rgb /= c_.a;
    float knee = threshold * (1.0 - 0.3 * peak) * (1.0 - flood);
    float radius = spread * amount;
    float2 cell = floor(uv * float2(ratio, 1.0) * 997.0);
    float spin = 6.2831853 * hash12(cell);
    float shift = hash12(cell + 71.0);
    float3 bloom = ((float3)(0.0));
    float4 soft = ((float4)(0.0));
    float total = 0.0;
    for (int i = 0; i < PAIRS; i++)
    {
        float s = (((float)(i)) + shift) / ((float)(PAIRS));
        float r = s * s;
        float a = ((float)(i)) * GOLDEN_ANGLE + spin;
        float2 offset = radius * r * float2(cos(a) / ratio, sin(a));
        float4 i0 = image(mirror(uv + offset), m);
        float4 i1 = image(mirror(uv - offset), m);
        float3 l = glow(i0, knee) + glow(i1, knee);
        float w = 1.0 - 0.75 * s;
        bloom += w * lerp(((float3)(1.0)), tint, (float3)(smoothstep(0.0, 0.5, r))) * l;
        total += w;
        float sw = (1.0 - s) * (1.0 - s);
        soft += sw * (i0 + i1);
    }
    bloom /= 2.0 * total;
    float3 blurred = soft.a > 0.0 ? soft.rgb / soft.a : c_.rgb;
    float3 base = lerp(c_.rgb, blurred, (float3)(0.7 * flood));
    bloom *= intensity * peak * (1.0 + 2.0 * flood);
    bloom = 0.92 * (1.0 - exp(-bloom));
    base = min(base * (1.0 + 0.25 * peak), (float3)(1.0));
    return float4(base + bloom - base * bloom, c_.a);
}
