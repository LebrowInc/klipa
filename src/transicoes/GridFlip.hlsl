// GridFlip, de TimDonselaar. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int2 size = int2(4, 4);
static const float pause = 0.1;
static const float dividerWidth = 0.05;
static const float4 bgcolor = float4(0.0, 0.0, 0.0, 1.0);
static const float randomness = 0.1;
static const float PI = 3.141592653589793;
static const float EDGE = 0.0012;
static const float EYE = 2.2;
static const float STAGGER = 0.55;
static const float2 LIGHT = float2(-0.45, 0.3);
float hash12(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float easeInOut(float t)
{
    return lerp(t, t * t * (3.0 - 2.0 * t), 0.7);
}
float pausePart()
{
    return clamp(pause, 0.05, 0.4);
}
float flipTime(float2 cell, float2 grid, float q, float stagger)
{
    float wave = (cell.x + (grid.y - 1.0 - cell.y)) / max(grid.x + grid.y - 2.0, 1.0);
    float order = lerp(wave, hash12(cell + 7.31), clamp(randomness, 0.0, 1.0));
    return easeInOut(clamp((q - order * stagger) / (1.0 - stagger), 0.0, 1.0));
}
float gapAmount()
{
    float pp = pausePart();
    return smoothstep(0.0, pp, progress) * (1.0 - smoothstep(1.0 - pp, 1.0, progress));
}
float aa(float d, float e)
{
    return clamp(d / max(2.0 * e, 1e-6) + 0.5, 0.0, 1.0);
}
float boxShadow(float2 p, float2 halfSize, float blur)
{
    float2 d = abs(p) - halfSize;
    float dist = length(max(d, (float2)(0.0))) + min(max(d.x, d.y), 0.0);
    return 1.0 - smoothstep(-blur, blur, dist);
}
float4 transition(float2 uv)
{
    float2 grid = max(((float2)(size)), (float2)(1.0));
    float2 frame = float2(ratio, 1.0);
    float2 tileSize = frame / grid;
    float2 cell = clamp(floor(uv * grid), ((float2)(0.0)), grid - 1.0);
    float2 pos = uv * frame;
    float gapOpen = gapAmount();
    float minSide = min(tileSize.x, tileSize.y);
    float gap = clamp(dividerWidth, 0.0, 0.4) * minSide * gapOpen;
    float2 halfTile = 0.5 * tileSize - gap;
    float eye = EYE * max(tileSize.x, tileSize.y);
    float pp = 0.6 * pausePart();
    float q = clamp((progress - pp) / (1.0 - 2.0 * pp), 0.0, 1.0);
    float stagger = grid.x * grid.y > 1.5 ? STAGGER : 0.0;
    float4 c1 = ((float4)(0.0));
    float4 c2 = ((float4)(0.0));
    float m1 = 0.0;
    float m2 = 0.0;
    float z1 = 1e9;
    float z2 = 1e9;
    bool rest1 = true;
    bool rest2 = true;
    float shadowBg = 0.0;
    float shadowFlip = 0.0;
    for (int j = -1; j <= 1; j++)
    {
        for (int i = -1; i <= 1; i++)
        {
            float2 nc = cell + float2(((float)(i)), ((float)(j)));
            if (nc.x < 0.0 || nc.y < 0.0 || nc.x > grid.x - 1.0 || nc.y > grid.y - 1.0)
            {
                continue;
            }
            float t = flipTime(nc, grid, q, stagger);
            float a = PI * t;
            float ca = cos(a);
            float sa = sin(a);
            bool rest = t <= 0.0 || t >= 1.0;
            if (rest)
            {
                ca = t <= 0.0 ? 1.0 : -1.0;
                sa = 0.0;
            }
            float2 center = (nc + 0.5) * tileSize;
            float2 q_l = pos - center;
            float lift = 0.05 * gapOpen * minSide + 0.35 * halfTile.x * sa;
            float2 shOffset = -LIGHT * lift;
            float2 shHalf = float2(halfTile.x * abs(ca) + 0.5 * lift, halfTile.y);
            float sh = boxShadow(q_l - shOffset, shHalf, 0.01 * minSide + 0.5 * lift);
            shadowBg = 1.0 - (1.0 - shadowBg) * (1.0 - 0.45 * gapOpen * sh);
            shadowFlip = max(shadowFlip, 0.45 * sa * sa * sh);
            float den = eye * ca - q_l.x * sa;
            if (abs(den) < 1e-6)
            {
                continue;
            }
            float s = eye * ca / den;
            if (s <= 0.0)
            {
                continue;
            }
            float3 hit = float3(s * q_l.x, s * q_l.y, eye * (1.0 - s));
            float u = hit.x * ca - hit.z * sa;
            float xa = halfTile.x * ca * eye / (eye + halfTile.x * sa);
            float xb = -halfTile.x * ca * eye / (eye - halfTile.x * sa);
            float dx = min(q_l.x - min(xa, xb), max(xa, xb) - q_l.x);
            float dy = (halfTile.y - abs(hit.y)) / s;
            float e = max(min(EDGE, gap), EDGE * min(8.0 * sa, 1.0));
            float m = aa(min(dx, dy), e);
            if (m <= 0.0)
            {
                continue;
            }
            bool front = ca > 0.0;
            float2 src = (center + float2(front ? u : -u, hit.y)) / frame;
            float4 col = front ? getFromColor(src) : getToColor(src);
            if (!rest)
            {
                float nx = front ? sa : -sa;
                float lit_ = abs(ca) + nx * LIGHT.x;
                col.rgb *= lerp(0.35, 1.0, clamp(lit_, 0.0, 1.0)) + 0.25 * max(lit_ - 1.0, 0.0);
                col.rgb += 0.12 * sa * (1.0 - smoothstep(0.0, 3.0 * EDGE, min(dx, dy)));
            }
            if (s < z1)
            {
                c2 = c1;
                m2 = m1;
                z2 = z1;
                rest2 = rest1;
                c1 = col;
                m1 = m;
                z1 = s;
                rest1 = rest;
            }
            else
            {
                if (s < z2)
                {
                    c2 = col;
                    m2 = m;
                    z2 = s;
                    rest2 = rest;
                }
            }
        }
    }
    float4 color = bgcolor;
    color.rgb *= 1.0 - clamp(max(shadowBg, shadowFlip), 0.0, 1.0);
    if (rest2)
    {
        c2.rgb *= 1.0 - shadowFlip;
    }
    if (rest1)
    {
        c1.rgb *= 1.0 - shadowFlip;
    }
    color = lerp(color, c2, (float4)(m2));
    color = lerp(color, c1, (float4)(m1));
    return color;
}
