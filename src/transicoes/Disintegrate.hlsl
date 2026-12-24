// Disintegrate, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float particleSize = 0.008;
static const float2 direction = float2(1.0, -0.15);
static const float spread = 0.75;
static const int NEAR = 17;
static const int CANDIDATES = 35;
static const float LIFE = 0.45;
float hash12(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float noise_(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash12(i);
    float b = hash12(i + float2(1.0, 0.0));
    float c_ = hash12(i + float2(0.0, 1.0));
    float d = hash12(i + float2(1.0, 1.0));
    return 2.0 * lerp(lerp(a, b, f.x), lerp(c_, d, f.x), f.y) - 1.0;
}
float gust(float x)
{
    float i = floor(x);
    float f = frac(x);
    f = f * f * (3.0 - 2.0 * f);
    return 2.0 * lerp(hash12(float2(i, 7.0)), hash12(float2(i + 1.0, 7.0)), f) - 1.0;
}
float release(float2 center, float h, float halfLength, float s)
{
    float front = 1.0 - (center.x + halfLength) / (2.0 * halfLength) + 0.14 * noise_(center * s * 6.0) + 0.08 * (h - 0.5);
    return clamp((front + 0.12) / 1.24, 0.0, 1.0) * (1.0 - LIFE);
}
float4 transition(float2 uv)
{
    float2 d = length(direction) > 0.0 ? normalize(direction) : float2(1.0, 0.0);
    float2 n = float2(-d.y, d.x);
    float2 fp = (uv - 0.5) * float2(ratio, 1.0);
    float s = particleSize;
    float2 g = float2(dot(fp, d), dot(fp, n)) / s;
    float halfLength = 0.5 * (ratio * abs(d.x) + abs(d.y)) / s;
    float reach = min(spread * 0.45 / s, 60.0);
    float px = floor(g.x);
    float2 own = floor(g);
    float4 under = progress > release(own + 0.5, hash12(own), halfLength, s) ? getToColor(uv) : getFromColor(uv);
    float2 grainUV = ((float2)(0.5));
    float cover = 0.0;
    for (int i = 0; i < CANDIDATES; i++)
    {
        float fi = ((float)(i));
        float cx = px - fi;
        if (i >= NEAR + 9)
        {
            cx = floor(px / 4.0) * 4.0 - 4.0 * (fi - ((float)(NEAR + 9)) + 8.0);
        }
        else
        {
            if (i >= NEAR)
            {
                cx = floor(px / 2.0) * 2.0 - 2.0 * (fi - ((float)(NEAR)) + 8.0);
            }
        }
        float visible = gmod(cx, 4.0) < 0.5 ? 63.0 : gmod(cx, 2.0) < 0.5 ? 31.0 : 15.0;
        float drift = 0.3 * gust(cx * s * 4.0);
        float2 cell = float2(cx, floor(g.y - drift * (g.x - cx - 0.5)));
        float2 center = cell + 0.5;
        float2 cuv = (center.x * d + center.y * n) * s / float2(ratio, 1.0) + 0.5;
        if (cuv.x < 0.0 || cuv.x > 1.0 || cuv.y < 0.0 || cuv.y > 1.0)
        {
            continue;
        }
        float h = hash12(cell);
        float t = (progress - release(center, h, halfLength, s)) / LIFE;
        if (t <= 0.0 || t >= 1.0)
        {
            continue;
        }
        float r2 = frac(h * 13.7);
        float travel = reach * (0.4 + 0.6 * r2) * t * (0.2 + 0.8 * t);
        float crumble = smoothstep(0.0, 0.25, t);
        float2 pos = center + float2(travel + (frac(h * 71.1) - 0.5) * 0.3 * crumble, drift * travel);
        float2 local = abs(g - pos);
        float size = lerp(0.5, 0.3 * (1.0 - 0.5 * t) * (0.6 + 0.4 * h), crumble);
        float feather = 0.001 + 0.12 * crumble;
        float a = (1.0 - smoothstep(size - feather, size, max(local.x, local.y))) * (1.0 - smoothstep(0.15, 1.0, t)) * (1.0 - smoothstep(0.6 * visible, visible, travel));
        if (a > cover)
        {
            cover = a;
            grainUV = cuv;
        }
    }
    return lerp(under, getFromColor(grainUV), (float4)(cover));
}
