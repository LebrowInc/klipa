// FrostWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float spread = 0.5;
static const float scale = 5.0;
static const float blur = 0.5;
static const float4 color = float4(0.86, 0.93, 1.0, 1.0);
static const int TAPS = 12;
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
float ridged(float2 v)
{
    float sum = 0.0;
    float amp = 0.5;
    for (int i = 0; i < 4; i++)
    {
        float n = 1.0 - abs(2.0 * vnoise(v) - 1.0);
        sum += amp * n * n;
        v = mul(v, float2x2(1.6, 1.2, -1.2, 1.6)) + 4.7;
        amp *= 0.5;
    }
    return sum / 0.9375;
}
float4 grains(float2 v)
{
    float2 i = floor(v);
    float2 f = frac(v);
    float d1 = 8.0;
    float d2 = 8.0;
    float3 seed = ((float3)(0.0));
    for (int y = -1; y <= 1; y++)
    {
        for (int x = -1; x <= 1; x++)
        {
            float2 c_ = float2(((float)(x)), ((float)(y)));
            float2 o = c_ + float2(hash12(i + c_), hash12(i + c_ + 17.3)) - f;
            float d = dot(o, o);
            if (d < d1)
            {
                d2 = d1;
                d1 = d;
                seed = float3(hash12(i + c_ + 41.9), -o);
            }
            else
            {
                if (d < d2)
                {
                    d2 = d;
                }
            }
        }
    }
    return float4(sqrt(d2) - sqrt(d1), seed);
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float4 image(float2 uv, float m)
{
    if (m <= 0.0)
    {
        return getFromColor(uv);
    }
    if (m >= 1.0)
    {
        return getToColor(uv);
    }
    return lerp(getFromColor(uv), getToColor(uv), (float4)(m));
}
float4 transition(float2 uv)
{
    float p = progress;
    float h = 1.0 - abs(2.0 * p - 1.0);
    float a = clamp(h / 0.85, 0.0, 1.0);
    a = a * (1.6 - 0.6 * a);
    float m = smoothstep(0.47, 0.53, p);
    if (a <= 0.0)
    {
        return image(uv, m);
    }
    float2 q = uv * float2(ratio, 1.0);
    float2 dEdge = min(uv, 1.0 - uv) * float2(ratio, 1.0);
    float depth = min(dEdge.x, dEdge.y) / (0.5 * min(ratio, 1.0));
    depth = 1.0 - (1.0 - depth) * (1.0 - depth);
    float reach = 0.2 + 0.6 * clamp(spread, 0.0, 1.0);
    float front = lerp(-0.1, 1.0 + reach + 0.2, a);
    if (depth > front + 0.08)
    {
        return image(uv, m);
    }
    float2 gv = q * scale;
    float4 gr = grains(gv + 0.35 * float2(vnoise(gv * 1.7), vnoise(gv * 1.7 + 23.1)));
    float u = 2.0 * gr.y - 1.0;
    float2 dir = float2(1.0 - u * u, 2.0 * u) / (1.0 + u * u);
    float t = dot(gr.zw, dir) * 7.0;
    float needle = 1.0 - abs(2.0 * frac(t) - 1.0);
    float nh = frac(gr.y + 0.618034 * floor(t));
    float len = lerp(0.15, 0.6, nh);
    float r = ridged(gv * 1.3);
    float rf = ridged(gv * 4.0 + 11.0);
    float grow = min(gr.x * 3.5, gr.x / len * 0.5 + (1.0 - needle) * 1.2 + 0.2 * frac(nh * 13.7));
    float field = depth + reach * (0.8 * min(grow, 1.0) + 0.2 * (1.0 - r)) + 0.1 * (1.0 - rf);
    float inside = front - field;
    float f = smoothstep(0.0, 0.03, inside);
    float haze = 0.4 * smoothstep(0.9, 1.0, rf) * smoothstep(-0.08, 0.0, inside);
    float frost = max(f, haze);
    if (frost <= 0.0)
    {
        return image(uv, m);
    }
    float thick = smoothstep(0.0, 0.5, inside);
    float full = smoothstep(0.75, 0.95, h);
    float radius = (0.004 + 0.03 * blur) * frost * (0.5 + 0.5 * thick);
    float rot = 6.2831853 * hash12(floor(q * 90.0));
    float3 rgb = ((float3)(0.0));
    float alpha = 0.0;
    for (int i = 0; i < TAPS; i++)
    {
        float k = (((float)(i)) + 0.5) / ((float)(TAPS));
        float th = rot + ((float)(i)) * 2.3999632;
        float2 off = sqrt(k) * float2(cos(th), sin(th)) * radius;
        float4 c_ = image(mirror(uv + off / float2(ratio, 1.0)), m);
        rgb += c_.rgb * c_.a;
        alpha += c_.a;
    }
    alpha /= ((float)(TAPS));
    rgb = alpha > 0.0 ? rgb / (alpha * ((float)(TAPS))) : ((float3)(0.0));
    float stem = 1.0 - smoothstep(0.0, 0.03, gr.x);
    float needles = smoothstep(0.7, 1.0, needle) * (1.0 - smoothstep(0.0, len, gr.x));
    float glint = 0.4 + 0.6 * rf;
    float veins = clamp(glint * max(0.35 * stem, 0.55 * needles) + 0.3 * smoothstep(0.6, 0.95, r), 0.0, 1.0);
    float rim = smoothstep(0.0, 0.02, inside) * (1.0 - smoothstep(0.02, 0.07, inside));
    float3 ice = clamp(color.rgb * (0.82 + 0.25 * veins), (float3)(0.0), (float3)(1.0));
    float cover = frost * (0.35 + 0.3 * thick + 0.25 * veins);
    cover = clamp(lerp(cover, frost, full), 0.0, 1.0);
    float4 under = float4(rgb * lerp(((float3)(1.0)), color.rgb, (float3)(0.5 * frost)), alpha);
    float4 res = lerp(under, float4(ice, color.a), (float4)(cover));
    float2 sq = q * 36.0;
    float2 cell = floor(sq);
    float2 d = abs(sq - cell - 0.25 - 0.5 * float2(hash12(cell + 1.3), hash12(cell + 5.9)));
    float star = max(0.0, 1.0 - 9.0 * length(d)) + max(0.0, 1.0 - 4.0 * (d.x + d.y) - 30.0 * min(d.x, d.y));
    float tw = 0.5 + 0.5 * sin(6.2831853 * (hash12(cell + 9.1) + 2.0 * p));
    float sparkle = step(0.82, hash12(cell + 3.7)) * min(star, 1.0) * tw * f * (0.4 + 0.6 * veins);
    float light = clamp(0.4 * rim + 0.8 * sparkle, 0.0, 1.0);
    res = lerp(res, float4(lerp(color.rgb, ((float3)(1.0)), (float3)(0.6)), color.a), (float4)(light));
    return clamp(res, (float4)(0.0), (float4)(1.0));
}
