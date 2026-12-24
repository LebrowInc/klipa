// SplitFlap, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int2 size = int2(8, 6);
static const float stagger = 0.6;
static const float randomness = 0.3;
static const int flaps = 1;
static const float gap = 0.004;
static const float perspective = 0.35;
static const float shading = 0.4;
static const float4 background = float4(0.0, 0.0, 0.0, 1.0);
static const float PI = 3.141592653589793;
static const float EDGE = 0.001;
float hash12(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float cellTime(float2 cell, float2 grid)
{
    float wave = (cell.x + 0.5 * (grid.y - 1.0 - cell.y)) / max(grid.x - 1.0 + 0.5 * (grid.y - 1.0), 1.0);
    float order = lerp(wave, hash12(cell + 17.0), randomness);
    float delay = clamp(stagger, 0.0, 0.99);
    return clamp((progress - order * delay) / (1.0 - delay), 0.0, 1.0);
}
float flapIndex(float t, float n)
{
    return min(floor(t * n), n - 1.0);
}
float flapAngle(float t, float n)
{
    float u = t * n - flapIndex(t, n);
    return PI * u * (0.3 + 0.7 * u);
}
float4 card(float i, float n, float2 cell, float2 grid, float2 lc)
{
    if (i < 0.5)
    {
        return getFromColor((cell + lc) / grid);
    }
    float2 src = cell;
    if (i < n - 0.5)
    {
        src = floor(float2(hash12(cell * 3.7 + i * 11.3), hash12(cell * 5.3 + i * 7.9 + 1.7)) * grid);
    }
    return getToColor((src + lc) / grid);
}
float cardMask(float x, float f, float2 cellSize, float g)
{
    if (g <= 0.0)
    {
        return 1.0;
    }
    float e = EDGE * min(1.0, g / max(gap, 1e-4));
    float d = min(min(x, 1.0 - x) * cellSize.x, min(2.0 * f, 0.5 - f) * cellSize.y);
    return smoothstep(0.5 * g - e, 0.5 * g + e, d);
}
float4 transition(float2 uv)
{
    float2 grid = max(((float2)(size)), (float2)(1.0));
    float n = max(((float)(flaps)), 1.0);
    float2 cellSize = float2(ratio, 1.0) / grid / min(ratio, 1.0);
    float2 cell = floor(uv * grid);
    float2 l = uv * grid - cell;
    float g = gap * smoothstep(0.0, 0.12, progress) * (1.0 - smoothstep(0.88, 1.0, progress));
    float w = l.y - 0.5;
    bool upper = w >= 0.0;
    float t = cellTime(cell, grid);
    float k = flapIndex(t, n);
    float a = flapAngle(t, n);
    bool started = t * n > k;
    bool landed = t >= 1.0;
    float4 color = card(k + (upper ? (started ? 1.0 : 0.0) : (landed ? 1.0 : 0.0)), n, cell, grid, l);
    if (started && !landed)
    {
        color.rgb *= 1.0 - 0.45 * shading * max(upper ? cos(a) : -cos(a), 0.0);
    }
    color = lerp(background, color, (float4)(cardMask(l.x, abs(w), cellSize, g)));
    float nearest = -1.0;
    for (int d = -1; d <= 1; d++)
    {
        float2 nc = cell + float2(((float)(d)), 0.0);
        if (nc.x < 0.0 || nc.x > grid.x - 1.0)
        {
            continue;
        }
        float nt = d == 0 ? t : cellTime(nc, grid);
        float na = d == 0 ? a : flapAngle(nt, n);
        float fc = cos(na);
        float fs = sin(na);
        if (abs(fc) < 1e-5 || (w >= 0.0) != (fc > 0.0))
        {
            continue;
        }
        float f = w / fc;
        if (f > 0.5)
        {
            continue;
        }
        float z = f * fs;
        if (z <= nearest)
        {
            continue;
        }
        float lx = 0.5 + (l.x - ((float)(d)) - 0.5) * (1.0 - perspective * z);
        if (lx < 0.0 || lx > 1.0)
        {
            continue;
        }
        bool front = fc > 0.0;
        float2 lc = float2(lx, front ? 0.5 + f : 0.5 - f);
        float m = cardMask(lx, f, cellSize, g);
        if (m <= 0.0)
        {
            continue;
        }
        float4 img = card(flapIndex(nt, n) + (front ? 0.0 : 1.0), n, nc, grid, lc);
        float lambert = (front ? 0.92 * fc - 0.4 * fs : 0.4 * fs - 0.92 * fc) / 0.92;
        img.rgb *= lerp(1.0 - shading, 1.0, clamp(lambert, 0.0, 1.0));
        color = lerp(color, img, (float4)(m));
        nearest = z;
    }
    return color;
}
