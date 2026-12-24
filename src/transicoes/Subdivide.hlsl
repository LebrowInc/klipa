// Subdivide, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float gap = 0.05;
static const float shadow = 0.5;
static const float4 background = float4(0.8, 0.8, 0.78, 1.0);
static const int LEVELS = 5;
static const float CUT = 0.08;
static const float FLIP = 0.12;
static const float CLOSE = 0.06;
static const float PERSPECTIVE = 0.6;
float hash(float n)
{
    float3 p = frac(((float3)(n)) * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.x + p.y) * p.z);
}
float opening(float t, float l)
{
    float u = clamp((t - 0.03 - l * 0.07) / CUT, 0.0, 1.0) - 1.0;
    float c_ = clamp((t - 0.77 - (((float)(LEVELS - 1)) - l) * 0.04) / CLOSE, 0.0, 1.0);
    return (1.0 + 2.4 * u * u * u + 1.4 * u * u) * (1.0 - c_ * c_);
}
float3x3 descend(float2 p, float t, float aa)
{
    float2 lo = ((float2)(0.0)), hi = float2(ratio, 1.0), off = ((float2)(0.0));
    float node = 1.0, cov = 1.0, edge = 1.0, g = gap;
    for (int l = 0; l < LEVELS; l++)
    {
        float2 size = hi - lo;
        float2 ax = size.x > size.y ? float2(1.0, 0.0) : float2(0.0, 1.0);
        float cut = dot(lo + (0.32 + 0.36 * hash(node)) * size, ax);
        float s = g * opening(t, ((float)(l)));
        float d = dot(p - off, ax) - cut;
        float side = step(0.0, d);
        float dg = abs(d) - 0.5 * s;
        float fade = clamp(s / aa, 0.0, 1.0);
        cov = min(cov, lerp(1.0, clamp(0.5 + dg / aa, 0.0, 1.0), fade));
        edge = min(edge, dg + 1.0 - fade);
        off += ax * (side - 0.5) * s;
        lo = lerp(lo, lo * (1.0 - ax) + cut * ax, (float2)(side));
        hi = lerp(hi * (1.0 - ax) + cut * ax, hi, (float2)(side));
        node = 2.0 * node + side;
        g *= 0.8;
    }
    return float3x3(lo, hi.x, hi.y, off, cov, edge, node);
}
float turn(float node, float t)
{
    float n = exp2(((float)(LEVELS)));
    float u = clamp((t - 0.4 - 0.26 * (2.0 * n - 1.0 - node) / (n - 1.0)) / FLIP, 0.0, 1.0);
    return u * u * (3.0 - 2.0 * u);
}
float4 cardPoint(float2 p, float3x3 m, float t, float aa)
{
    float2 lo = m[0].xy, hi = float2(m[0].z, m[1].x);
    float2 hs = 0.5 * (hi - lo);
    float2 q = p - 0.5 * (lo + hi) - m[1].yz;
    bool alongX = hs.x > hs.y;
    float2 lq = alongX ? q : q.yx;
    float2 lh = alongX ? hs : hs.yx;
    float a = 3.14159265 * turn(m[2].z, t);
    float c_ = cos(a), s = sin(a);
    float k = PERSPECTIVE * s;
    float m0 = 1.0 - lh.x * k;
    float den = c_ * m0 - lq.x * k;
    float x = lq.x / (abs(den) < 1e-6 ? 1e-6 : den);
    float w = (1.0 + x * k) / m0;
    float2 l = float2(x, lq.y * w) / lh;
    float2 e = (1.0 - abs(l)) * lh * float2(abs(c_), 1.0) / w;
    float vis = lerp(1.0, clamp(0.5 + min(e.x, e.y) / aa, 0.0, 1.0), min(20.0 * s, 1.0));
    return float4(alongX ? l : l.yx, c_, vis);
}
float4 transition(float2 uv)
{
    float t = progress;
    float2 p = uv * float2(ratio, 1.0);
    float aa = 1.0 / 300.0;
    float3x3 m = descend(p, t, aa);
    float4 cp = cardPoint(p, m, t, aa);
    float cov = m[2].x * cp.w;
    float2 lo = m[0].xy, hi = float2(m[0].z, m[1].x);
    float2 c_ = 0.5 * (lo + hi), h = 0.5 * (hi - lo);
    bool back = cp.z < 0.0;
    float2 lp = back ? (h.x > h.y ? float2(-cp.x, cp.y) : float2(cp.x, -cp.y)) : cp.xy;
    float2 src = clamp((c_ + clamp(lp, (float2)(-1.0), (float2)(1.0)) * h) / float2(ratio, 1.0), (float2)(0.0), (float2)(1.0));
    float4 card = back ? getToColor(src) : getFromColor(src);
    float lift = smoothstep(0.02, 0.18, t) * (1.0 - smoothstep(0.72, 0.99, t));
    float bevel = lift * (1.0 - smoothstep(0.0, 0.005, m[2].y));
    card.rgb = lerp(card.rgb, card.rgb * 0.7 + 0.3, (float3)(0.5 * bevel));
    card.rgb *= 0.55 + 0.45 * abs(cp.z);
    float2 sp = p + float2(-0.012, 0.018) * lift;
    float3x3 ms = descend(sp, t, 0.03);
    float sh = ms[2].x * cardPoint(sp, ms, t, 0.03).w;
    float4 bg = background;
    bg.rgb *= 1.0 - shadow * sh * lift;
    return lerp(bg, card, (float4)(cov));
}
