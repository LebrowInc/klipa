// BandWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int bands = 8;
static const bool vertical = false;
static const float smoothness = 0.02;
static const float stagger = 0.1;
static const float AA = 0.0015;
float bandMask(float i, float n, float a, float l, float s)
{
    float k = vertical ? i : n - 1.0 - i;
    float g = clamp(stagger, 0.0, 0.95);
    float t = clamp((progress - g * k / max(n - 1.0, 1.0)) / (1.0 - g), 0.0, 1.0);
    t = lerp(t, t * t * (3.0 - 2.0 * t), 0.5);
    float x = gmod(i, 2.0) > 0.5 ? l - a : a;
    float c_ = lerp(-s, l + s, t);
    return 1.0 - smoothstep(c_ - s, c_ + s, x);
}
float4 transition(float2 uv)
{
    float n = ((float)(bands < 1 ? 1 : bands));
    float along = vertical ? uv.y : uv.x * ratio;
    float across = vertical ? uv.x : uv.y;
    float l = vertical ? 1.0 : ratio;
    float aaAcross = vertical ? AA / ratio : AA;
    float s = max(smoothness, AA);
    float f = across * n;
    float i = clamp(floor(f), 0.0, n - 1.0);
    float m = bandMask(i, n, along, l, s);
    float fr = f - i;
    float edge = min(fr, 1.0 - fr) / n;
    if (edge < aaAcross)
    {
        float j = clamp(fr < 0.5 ? i - 1.0 : i + 1.0, 0.0, n - 1.0);
        m = lerp(bandMask(j, n, along, l, s), m, 0.5 + 0.5 * smoothstep(0.0, aaAcross, edge));
    }
    if (m <= 0.0)
    {
        return getFromColor(uv);
    }
    if (m >= 1.0)
    {
        return getToColor(uv);
    }
    float4 a = getFromColor(uv);
    float4 b = getToColor(uv);
    float4 c_ = lerp(float4(a.rgb * a.a, a.a), float4(b.rgb * b.a, b.a), (float4)(m));
    return c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
}
