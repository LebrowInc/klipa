// Condensation, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float droplets = 8.0;
static const float milk = 0.7;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yxz + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float noise_(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash(i), hash(i + float2(1.0, 0.0)), f.x), lerp(hash(i + float2(0.0, 1.0)), hash(i + 1.0), f.x), f.y);
}
float fbm(float2 p)
{
    return 0.5 * noise_(p) + 0.3 * noise_(p * 2.1 + 3.7) + 0.2 * noise_(p * 4.3 - 1.9);
}
float4 scene(float2 uv, float m)
{
    uv = gmod(uv, (float2)(2.0));
    uv = min(uv, 2.0 - uv);
    float4 a = getFromColor(uv);
    float4 b = getToColor(uv);
    return lerp(float4(a.rgb * a.a, a.a), float4(b.rgb * b.a, b.a), (float4)(m));
}
float front()
{
    float e = clamp(progress / 0.3, 0.0, 1.0);
    return lerp(-0.4, 1.6, 1.0 - (1.0 - e) * (1.0 - e));
}
float reach(float2 q, float jitter)
{
    return length((q - float2(0.06, -0.04)) * float2(0.85, 1.0)) / (0.5 * length(float2(ratio, 1.0))) + 0.35 * (jitter - 0.5);
}
float beadSize(float rr, float lag)
{
    float end = 0.8 + 0.2 * clamp(1.0 - rr, 0.0, 1.0);
    return smoothstep(0.0, 0.3, front() - lag - rr) * sqrt(clamp((end - progress) / 0.3, 0.0, 1.0));
}
float4 bead(float2 g, float2 ctr, float r, float cell)
{
    float rs = max(r, 1e-3);
    float2 d = (g - ctr) * float2(1.0, 1.08);
    float w = max(1.0 - dot(d, d) / (rs * rs), 0.0);
    float sw = sqrt(w);
    float2 slope = -d * sw / (rs * (w + 0.01)) * min(r * 1000.0, 1.0);
    return float4(w > 0.0 ? r * sw : -1.0, slope, length(slope) / cell);
}
float4 merge(float4 a, float4 b)
{
    float k = 0.03;
    float h = clamp(0.5 + 0.5 * (b.x - a.x) / k, 0.0, 1.0);
    float4 c_ = lerp(a, b, (float4)(h));
    c_.x += k * h * (1.0 - h);
    return c_;
}
float4 beads(float4 acc, float2 q, float cell, float fill, float lag, float grow, float salt)
{
    float2 g = q / cell;
    float2 base = floor(g);
    for (int j = -1; j <= 1; j++)
    {
        for (int i = -1; i <= 1; i++)
        {
            float2 c_ = base + float2(((float)(i)), ((float)(j))) + salt;
            float h = hash(c_);
            float2 ctr = c_ - salt + 0.2 + 0.6 * float2(hash(c_ + 17.0), hash(c_ + 31.0));
            float size = beadSize(reach(ctr * cell, hash(c_ + 71.0)), lag) * grow;
            float r = (0.16 + 0.34 * h * h) * size * step(1.0 - fill, hash(c_ + 53.0));
            acc = merge(acc, bead(g, ctr, r, cell));
        }
    }
    return acc;
}
float4 transition(float2 uv)
{
    float p = progress;
    float2 q = (uv - 0.5) * float2(ratio, 1.0);
    float n = fbm(q * 3.0 + 2.0);
    float rr = length((q - float2(0.06, -0.04)) * float2(0.85, 1.0)) / (0.5 * length(float2(ratio, 1.0))) + 0.35 * (n - 0.5);
    float fr = front();
    float back = 1.6 - 2.7 * clamp((p - 0.42) / 0.58, 0.0, 1.0);
    float fog = smoothstep(0.0, 0.3, fr - rr) * smoothstep(0.0, 0.3, back - rr);
    float m = smoothstep(0.34, 0.5, p);
    float cell = 1.0 / droplets;
    float grow = smoothstep(0.08, 0.45, p);
    float4 water = beads(float4(-1.0, 0.0, 0.0, 0.0), q, cell, 0.6, 0.2, grow, 0.0);
    water = beads(water, q, cell * 0.4, 0.5, 0.05, 1.0, 71.0);
    float cw = 2.3 * cell;
    float col = floor(q.x / cw);
    float hk = hash(float2(col, 7.0));
    float t0_ = 0.24 + 0.16 * hash(float2(col, 13.0));
    float slide = smoothstep(t0_, t0_ + 0.55, p);
    float y0 = 0.45 - 0.6 * hash(float2(col, 29.0));
    float yr = y0 - 1.4 * slide;
    float xr = (col + 0.5) * cw + 0.25 * cell * sin(q.y * 9.0 + hk * 6.0);
    float xh = (col + 0.5) * cw + 0.25 * cell * sin(yr * 9.0 + hk * 6.0);
    float rRun = 0.36 * grow * beadSize(reach(float2(xh, yr), hk), 0.2) * step(0.35, hk);
    float trail = (1.0 - smoothstep(0.15, 0.3, abs(q.x - xr) / cell)) * step(yr, q.y) * (1.0 - smoothstep(y0 - 0.02, y0 + 0.02, q.y)) * smoothstep(0.0, 0.1, rRun);
    water = merge(lerp(water, float4(-1.0, 0.0, 0.0, 0.0), (float4)(trail)), bead(q / cell, float2(xh, yr) / cell, rRun, cell));
    float dens = fog * (0.6 + 0.9 * fbm(q * 2.2 + 9.0)) * (0.8 + 0.4 * fbm(q * 8.0 - 4.0)) * (1.0 - trail);
    dens *= 1.0 - 0.5 * smoothstep(0.0, 0.05, water.x);
    dens = clamp(dens, 0.0, 1.0);
    float rad = 0.035 * dens;
    float4 c_ = ((float4)(0.0));
    for (int k = 0; k < 12; k++)
    {
        float fk = ((float)(k));
        float a = fk * 2.39996;
        c_ += scene(uv + rad * sqrt((fk + 0.5) / 12.0) * float2(cos(a) / ratio, sin(a)), m);
    }
    c_ /= 12.0;
    float3 rgb = c_.a > 0.0 ? c_.rgb / c_.a : ((float3)(0.0));
    float3 haze = lerp(((float3)(dot(rgb, float3(0.299, 0.587, 0.114)))), ((float3)(1.0)), (float3)(0.65)) * float3(0.95, 0.97, 1.0);
    rgb = lerp(rgb, haze, (float3)(clamp(milk * dens, 0.0, 1.0)));
    float T_ = 0.03;
    float aa = clamp(water.w * 0.0015, 1e-4, 0.4 * T_);
    float inside = smoothstep(-aa, aa, water.x - T_);
    float2 slope = water.yz * 1.3;
    float3 nrm = normalize(float3(-slope, 1.0));
    float4 lc = scene(uv - nrm.xy * float2(0.35 / ratio, 0.35), m);
    float3 drop = lc.a > 0.0 ? lc.rgb / lc.a : ((float3)(0.0));
    float steep = 1.0 - nrm.z;
    float3 L = normalize(float3(-0.45, 0.6, 0.66));
    float spec = pow(max(dot(nrm, normalize(L + float3(0.0, 0.0, 1.0))), 0.0), 80.0);
    float caustic = smoothstep(0.1, 0.4, steep) * max(dot(slope, -L.xy), 0.0) / max(length(slope), 1e-3);
    drop = drop * (1.0 - 0.8 * smoothstep(0.45, 0.8, steep)) + 0.3 * caustic * (1.0 - smoothstep(0.5, 0.75, steep));
    drop += 0.9 * spec + 0.12 * smoothstep(0.75, 0.9, steep);
    rgb *= 1.0 - 0.25 * smoothstep(0.5 * T_, T_, water.x) * (1.0 - inside);
    float aOut = lerp(c_.a, lc.a, inside);
    return float4(lerp(rgb, drop, (float3)(inside)), aOut);
}
