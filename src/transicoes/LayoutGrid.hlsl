// LayoutGrid, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float gutter = 0.04;
static const float overlap = 0.55;
static const float band = 0.22;
static const float shadow = 0.4;
static const float4 paper = float4(0.96, 0.95, 0.91, 1.0);
#define accent float4(c[3].rgb, 1)
static const int PANELS = 6;
static const float OPEN = 0.28;
static const float START = 0.1;
static const float EDGE = 0.0025;
float4 panelRect(int i, bool portrait)
{
    if (portrait)
    {
        if (i == 0)
        {
            return float4(0.0, 0.68, 0.62, 1.0);
        }
        if (i == 1)
        {
            return float4(0.62, 0.68, 1.0, 1.0);
        }
        if (i == 2)
        {
            return float4(0.0, 0.36, 1.0, 0.68);
        }
        if (i == 3)
        {
            return float4(0.0, 0.0, 0.46, 0.36);
        }
        if (i == 4)
        {
            return float4(0.46, 0.17, 1.0, 0.36);
        }
        return float4(0.46, 0.0, 1.0, 0.17);
    }
    if (i == 0)
    {
        return float4(0.0, 0.42, 0.4, 1.0);
    }
    if (i == 1)
    {
        return float4(0.4, 0.64, 1.0, 1.0);
    }
    if (i == 2)
    {
        return float4(0.4, 0.0, 0.7, 0.64);
    }
    if (i == 3)
    {
        return float4(0.7, 0.32, 1.0, 0.64);
    }
    if (i == 4)
    {
        return float4(0.7, 0.0, 1.0, 0.32);
    }
    return float4(0.0, 0.0, 0.4, 0.42);
}
float2 panelDir(int i, bool portrait)
{
    if (portrait)
    {
        if (i == 0)
        {
            return float2(1.0, 0.0);
        }
        if (i == 1)
        {
            return float2(0.0, -1.0);
        }
        if (i == 2)
        {
            return float2(-1.0, 0.0);
        }
        if (i == 3)
        {
            return float2(0.0, 1.0);
        }
        if (i == 4)
        {
            return float2(1.0, 0.0);
        }
        return float2(-1.0, 0.0);
    }
    if (i == 0)
    {
        return float2(0.0, -1.0);
    }
    if (i == 1)
    {
        return float2(-1.0, 0.0);
    }
    if (i == 2)
    {
        return float2(0.0, 1.0);
    }
    if (i == 3)
    {
        return float2(1.0, 0.0);
    }
    if (i == 4)
    {
        return float2(-1.0, 0.0);
    }
    return float2(1.0, 0.0);
}
float easeInOut(float t)
{
    return t < 0.5 ? 4.0 * t * t * t : 1.0 - 4.0 * (1.0 - t) * (1.0 - t) * (1.0 - t);
}
float span1(float x, float lo, float hi, float aa)
{
    return smoothstep(lo - aa, lo + aa, x) * (1.0 - smoothstep(hi - aa, hi + aa, x));
}
float boxDist(float2 p, float2 lo, float2 hi)
{
    float2 d = abs(p - 0.5 * (lo + hi)) - 0.5 * (hi - lo);
    return length(max(d, (float2)(0.0))) + min(max(d.x, d.y), 0.0);
}
float4 transition(float2 uv)
{
    bool portrait = ratio < 1.0;
    float2 aspect = float2(ratio, 1.0) / min(ratio, 1.0);
    float2 p = uv * aspect;
    float open = smoothstep(0.0, OPEN, progress) * (1.0 - smoothstep(1.0 - OPEN, 1.0, progress));
    float g = gutter * open;
    float ov = clamp(overlap, 0.0, 0.9);
    float span = (1.0 - 2.0 * START) / (1.0 + ((float)(PANELS - 1)) * (1.0 - ov));
    float4 color = ((float4)(0.0));
    float cover = 0.0;
    float shade = 0.0;
    for (int i = 0; i < PANELS; i++)
    {
        float4 r = panelRect(i, portrait);
        float2 lo = r.xy * aspect + 0.5 * g;
        float2 hi = r.zw * aspect - 0.5 * g;
        lo = lerp(lo, ((float2)(-1.0)), step(r.xy, ((float2)(0.0))));
        hi = lerp(hi, aspect + 1.0, step(((float2)(1.0)), r.zw));
        float t = clamp((progress - START - ((float)(i)) * span * (1.0 - ov)) / span, 0.0, 1.0);
        float lift = 1.0 + 1.2 * sin(3.141592653589793 * t);
        float sd = boxDist(p - float2(0.2, -0.35) * g * lift, lo, hi);
        shade = max(shade, (1.0 - smoothstep(-0.2 * g, 0.6 * g * lift + 1e-4, sd)) / sqrt(lift));
        float inside = span1(p.x, lo.x, hi.x, EDGE) * span1(p.y, lo.y, hi.y, EDGE);
        if (inside > 0.0)
        {
            float2 dir = panelDir(i, portrait);
            float4 c_ = (float4)0;
            if (t <= 0.0)
            {
                c_ = getFromColor(uv);
            }
            else
            {
                if (t >= 1.0)
                {
                    c_ = getToColor(uv);
                }
                else
                {
                    float e = easeInOut(t);
                    float len = abs(dot(r.zw - r.xy, dir));
                    float w = band * len;
                    float2 q = uv - dir * e * (len + w);
                    float a = dot(q - (dir.x + dir.y < 0.0 ? r.zw : r.xy), dir);
                    float af = a * abs(dot(aspect, dir));
                    float wf = w * abs(dot(aspect, dir));
                    float fromW = smoothstep(-EDGE, 0.0, af);
                    float toW = 1.0 - smoothstep(-wf, -wf + EDGE, af);
                    float bandShade = 1.0 - shadow * 0.5 * (1.0 - smoothstep(-wf, -wf + 0.35 * wf + 1e-4, af));
                    float4 b = float4(accent.rgb * bandShade, accent.a);
                    c_ = lerp(b, getFromColor(clamp(q, r.xy, r.zw)), (float4)(fromW));
                    c_ = lerp(c_, getToColor(clamp(q + dir * (len + w), r.xy, r.zw)), (float4)(toW));
                }
            }
            color += c_ * inside;
            cover += inside;
        }
    }
    color /= max(cover, 1.0);
    cover = min(cover, 1.0);
    float4 bg = float4(paper.rgb * (1.0 - shadow * shade * open), paper.a);
    return color + bg * (1.0 - cover);
}
