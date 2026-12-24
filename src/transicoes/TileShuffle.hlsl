// TileShuffle, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int tiles = 5;
static const float gap = 0.05;
static const float shadow = 0.55;
static const float4 tray = float4(0.07, 0.07, 0.08, 1.0);
static const float MAX_TILES = 8.0;
static const int ROUNDS = 4;
static const float OPEN = 0.15;
static const float START = 0.07;
static const float WAVE = 0.4;
static const float JITTER = 0.15;
static const float GROW = 0.08;
static const float SINK = 0.03;
static const float SWING = 0.2;
static const float EDGE = 0.0015;
float hash12(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float boxDist(float2 p, float2 b, float r)
{
    float2 d = abs(p) - b + r;
    return length(max(d, (float2)(0.0))) + min(max(d.x, d.y), 0.0) - r;
}
float2 partner(float2 c_, float k, float2 n)
{
    bool rows = gmod(k, 2.0) < 0.5;
    float a = rows ? c_.x : c_.y;
    float len = rows ? n.x : n.y;
    float line_ = rows ? c_.y : c_.x;
    float par = len < 2.5 ? gmod(line_ + floor(0.5 * k), 2.0) : step(0.5, hash12(float2(line_, 7.0 * k + 1.0)));
    float b = gmod(a - par, 2.0) < 0.5 ? a + 1.0 : a - 1.0;
    if (a < par || b >= len)
    {
        b = a;
    }
    return rows ? float2(b, c_.y) : float2(c_.x, b);
}
bool differ(float2 a, float2 b)
{
    return abs(a.x - b.x) + abs(a.y - b.y) > 0.5;
}
float swapTime(float2 c_, float2 b, float k, float2 n, float2 sw)
{
    float2 m = 0.5 * (c_ + b);
    float t0_ = START + k * sw.y + sw.x * (WAVE * (m.x + n.y - 1.0 - m.y) + JITTER * hash12(min(c_, b) + 13.0 * k));
    return (progress - t0_) / sw.x;
}
float4 currentSwap(float2 c_, float2 n, float2 sw)
{
    for (int i = 0; i < ROUNDS; i++)
    {
        float k = ((float)(i));
        float2 b = partner(c_, k, n);
        if (differ(b, c_))
        {
            float u = swapTime(c_, b, k, n, sw);
            if (u < 1.0)
            {
                return float4(k, max(u, 0.0), b);
            }
        }
    }
    return float4(((float)(ROUNDS)), 0.0, c_);
}
float swapLift(float2 c_, float4 cur)
{
    if (cur.x >= ((float)(ROUNDS)))
    {
        return 0.0;
    }
    float u = cur.y;
    float bell = 16.0 * u * u * (1.0 - u) * (1.0 - u);
    bool over = (hash12(min(c_, cur.zw) + 13.0 * cur.x + 3.7) < 0.5) == (c_.x + c_.y < cur.z + cur.w);
    return over ? bell : -bell;
}
float2 swapPos(float2 c_, float4 cur, float lift)
{
    float u = cur.y;
    float e = u * u * u * (u * (6.0 * u - 15.0) + 10.0);
    float2 side = (cur.zw - c_).yx * (hash12(cur.zw + c_ + 1.9 * cur.x) < 0.5 ? 1.0 : -1.0);
    return lerp(c_, cur.zw, (float2)(e)) + 0.5 + SWING * max(lift, 0.0) * side;
}
bool outOfReach(float2 d, float reach)
{
    d = abs(d);
    return max(d.x, d.y) > 1.0 + reach || min(d.x, d.y) > SWING + reach;
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - abs(v));
}
float4 tileColor(float4 src, float w, float lift, float e, float sh)
{
    float4 c_ = w <= 0.0 ? getFromColor(mirror(src.xy)) : w >= 1.0 ? getToColor(mirror(src.zw)) : lerp(getFromColor(mirror(src.xy)), getToColor(mirror(src.zw)), (float4)(w));
    float up = max(lift, 0.0);
    float rim = 0.2 * up * (1.0 - smoothstep(0.0, 0.006, e));
    c_.rgb = lerp(clamp(c_.rgb * (1.0 + 0.06 * up + 0.1 * min(lift, 0.0)) * (1.0 - sh), (float3)(0.0), (float3)(1.0)), ((float3)(1.0)), (float3)(rim));
    return c_;
}
bool above(float2 a, float2 b)
{
    return a.x + 0.001 * a.y > b.x + 0.001 * b.y;
}
float shadowOn(float2 h, float z)
{
    return h.x > z + 0.01 ? h.y : 0.0;
}
float4 transition(float2 uv)
{
    float nl = clamp(((float)(tiles)), 2.0, MAX_TILES);
    float2 n = ratio >= 1.0 ? float2(nl, clamp(floor(nl / ratio + 0.5), 2.0, MAX_TILES)) : float2(clamp(floor(nl * ratio + 0.5), 2.0, MAX_TILES), nl);
    float2 cell = float2(ratio, 1.0) / n;
    float2 x = uv * float2(ratio, 1.0);
    float2 here = clamp(floor(uv * n), ((float2)(0.0)), n - 1.0);
    float open = smoothstep(0.0, OPEN, progress) * (1.0 - smoothstep(1.0 - OPEN, 1.0, progress));
    float g = clamp(gap, 0.0, 0.15) * open * min(cell.x, cell.y);
    float2 hb = ((float2)(0.5 * cell - 0.5 * g + EDGE * max(1.0 - 0.5 * g / EDGE, 0.0)));
    float rad = 0.6 * g;
    float gapK = 1.0 + WAVE + JITTER;
    float sd = (1.0 - 2.0 * START) / (((float)(ROUNDS - 1)) * gapK + 1.0 + WAVE * (n.x + n.y - 2.0) + JITTER);
    float2 sw = float2(sd, sd * gapK);
    float reach = 0.5 * (1.0 + GROW) + 0.16 + 0.006 / min(cell.x, cell.y);
    float z1 = -9.0, z2 = -9.0, m1 = 0.0, m2 = 0.0, l1 = 0.0, l2 = 0.0, w1 = 0.0, w2 = 0.0, e1 = 0.0, e2 = 0.0;
    float4 s1 = ((float4)(0.0)), s2 = ((float4)(0.0));
    float2 h1 = float2(-9.0, 0.0), h2 = h1, h3 = h1;
    float sh0 = 0.0;
    float2 light = float2(0.45, -0.75) * min(cell.x, cell.y);
    for (int j = 0; j < 5; j++)
    {
        for (int i = 0; i < 5; i++)
        {
            float2 o = float2(((float)(i)) - 2.0, ((float)(j)) - 2.0);
            float2 c_ = here + o;
            if (c_.x < 0.0 || c_.y < 0.0 || c_.x >= n.x || c_.y >= n.y || outOfReach(uv * n - c_ - 0.5, reach))
            {
                continue;
            }
            float4 cur = currentSwap(c_, n, sw);
            float lift = swapLift(c_, cur);
            float up = max(lift, 0.0);
            float sc = 1.0 + GROW * up - SINK * max(-lift, 0.0);
            float2 away = x - swapPos(c_, cur, lift) * cell;
            float2 q = away / sc;
            float e = -boxDist(q, hb, rad) * sc;
            float2 d = away - light * (0.15 * g / min(cell.x, cell.y) + 0.06 * up);
            float blur = 0.003 + 0.25 * g + 0.04 * up * min(cell.x, cell.y);
            float sdist = boxDist(d, hb * sc, rad);
            float2 cs = float2(lift, (1.0 - smoothstep(-blur, blur, sdist)) * (0.75 - 0.25 * up));
            sh0 = max(sh0, cs.y);
            if (cs.y > 0.0)
            {
                if (above(cs, h1))
                {
                    h3 = h2;
                    h2 = h1;
                    h1 = cs;
                }
                else
                {
                    if (above(cs, h2))
                    {
                        h3 = h2;
                        h2 = cs;
                    }
                    else
                    {
                        if (above(cs, h3))
                        {
                            h3 = cs;
                        }
                    }
                }
            }
            float cov = clamp(e / EDGE + 0.5, 0.0, 1.0);
            float z = lift + 0.001 * cov;
            if (cov <= 0.0 || z <= z2)
            {
                continue;
            }
            float2 s = c_, h = c_;
            float before = 0.0, after = 0.0;
            for (int k = ROUNDS - 1; k >= 0; k--)
            {
                if (((float)(k)) < cur.x)
                {
                    float2 b = partner(s, ((float)(k)), n);
                    if (differ(b, s))
                    {
                        before += 1.0;
                    }
                    s = b;
                }
            }
            for (int k = 0; k < ROUNDS; k++)
            {
                if (((float)(k)) >= cur.x)
                {
                    float2 b = partner(h, ((float)(k)), n);
                    if (differ(b, h))
                    {
                        after += 1.0;
                    }
                    h = b;
                }
            }
            float turn = floor(hash12(h + 21.3) * (before + after));
            float w = before + after < 0.5 ? smoothstep(1.0 - 2.0 * OPEN, 1.0 - START, progress) : before > turn ? 1.0 : before == turn ? smoothstep(0.35, 0.65, cur.y) : 0.0;
            float2 l = q / cell + 0.5;
            float4 src = float4((s + l) / n, (h + l) / n);
            if (z > z1)
            {
                z2 = z1;
                m2 = m1;
                l2 = l1;
                w2 = w1;
                e2 = e1;
                s2 = s1;
                z1 = z;
                m1 = cov;
                l1 = lift;
                w1 = w;
                e1 = e;
                s1 = src;
            }
            else
            {
                z2 = z;
                m2 = cov;
                l2 = lift;
                w2 = w;
                e2 = e;
                s2 = src;
            }
        }
    }
    float sh1 = shadowOn(h1, z1), sh2 = shadowOn(h1, z2);
    sh1 = max(sh1, max(shadowOn(h2, z1), shadowOn(h3, z1)));
    sh2 = max(sh2, max(shadowOn(h2, z2), shadowOn(h3, z2)));
    float k = clamp(shadow, 0.0, 1.0);
    float4 col = float4(tray.rgb * (1.0 - k * sh0), tray.a);
    if (m2 > 0.0 && m1 < 1.0)
    {
        col = lerp(col, tileColor(s2, w2, l2, e2, k * sh2), (float4)(m2));
    }
    if (m1 > 0.0)
    {
        col = lerp(col, tileColor(s1, w1, l1, e1, k * sh1), (float4)(m1));
    }
    return col;
}
