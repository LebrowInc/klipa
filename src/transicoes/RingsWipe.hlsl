// RingsWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int count = 6;
static const float2 center = float2(0.5, 0.5);
static const float stagger = 0.5;
static const bool radial = false;
static const float borderWidth = 0.008;
static const float4 borderColor = float4(1.0, 1.0, 1.0, 1.0);
static const float smoothness = 0.004;
static const float PI = 3.141592653589793;
static const float AA = 0.0015;
float ringProgress(float i, float k, float d, float t)
{
    return clamp((t - i * k * d) / d, 0.0, 1.0);
}
float ringMask(float i, float lp, float w, float rad, float a, float s)
{
    bool odd = gmod(i, 2.0) > 0.5;
    if (radial)
    {
        float e = s / w;
        float f = lerp(-e, 1.0 + e, lp);
        float x = clamp((rad - i * w) / w, 0.0, 1.0);
        float dist = (odd ? f - (1.0 - x) : f - x) * w;
        return smoothstep(-s, s, dist);
    }
    float aa = odd ? 1.0 - a : a;
    float arc = 2.0 * PI * max(rad, s);
    float e = s / arc;
    float lo = lerp(e, -e, lp);
    float hi = lerp(-e, 1.0 + e, lp);
    float dist = max(min(aa - lo, hi - aa), min(aa - 1.0 - lo, hi - aa + 1.0));
    return smoothstep(-s, s, dist * arc);
}
float4 transition(float2 uv)
{
    float4 a = getFromColor(uv);
    float4 b = getToColor(uv);
    float n = ((float)(count < 1 ? 1 : count));
    float2 p = (uv - center) * float2(ratio, 1.0);
    float2 far = max(center, 1.0 - center) * float2(ratio, 1.0);
    float R = length(far) + AA;
    float w = R / n;
    float rad = length(p);
    float turn = rad > 0.0 ? frac(atan2(p.x, p.y) / (2.0 * PI)) : 0.0;
    float s = max(min(smoothness, 0.25 * w), AA);
    float t = lerp(progress, progress * progress * (3.0 - 2.0 * progress), 0.35);
    float k = clamp(stagger, 0.0, 1.0);
    float d = 1.0 / (1.0 + k * (n - 1.0));
    float j = floor(rad / w + 0.5);
    float inner = clamp(j - 1.0, 0.0, n - 1.0);
    float outer = clamp(j, 0.0, n - 1.0);
    float li = ringProgress(inner, k, d, t);
    float lo = ringProgress(outer, k, d, t);
    float m = lerp(ringMask(inner, li, w, rad, turn, s), ringMask(outer, lo, w, rad, turn, s), smoothstep(-AA, AA, rad - j * w));
    float4 c_ = lerp(float4(a.rgb * a.a, a.a), float4(b.rgb * b.a, b.a), (float4)(m));
    if (borderWidth > 0.0 && j >= 1.0 && j <= n - 1.0)
    {
        float on = min(1.0, 4.0 * li * (1.0 - lo));
        float hw = min(0.5 * borderWidth, 0.5 * w - AA);
        float line_ = (1.0 - smoothstep(hw - AA, hw + AA, abs(rad - j * w))) * min(1.0, borderWidth / (2.0 * AA));
        float o = borderColor.a * line_ * on;
        c_ = float4(borderColor.rgb * o, o) + c_ * (1.0 - o);
    }
    return c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
}
