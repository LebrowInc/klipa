// PaintDissolve, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float brushSize = 0.3;
static const float angle = 25.0;
static const float crossing = 0.5;
static const float impasto = 0.6;
static const float PI = 3.141592653589793;
static const float ROW = 0.4;
float pdHash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float4 pdHash4(float2 p)
{
    float4 p4 = frac(((float4)(p.xyxy)) * float4(0.1031, 0.1030, 0.0973, 0.1099));
    p4 += dot(p4, p4.wzxy + 33.33);
    return frac((p4.xxyz + p4.yzzw) * p4.zywx);
}
float pdNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(pdHash(i), pdHash(i + float2(1.0, 0.0)), f.x), lerp(pdHash(i + float2(0.0, 1.0)), pdHash(i + float2(1.0, 1.0)), f.x), f.y);
}
float2 pdFold(float2 p)
{
    return 1.0 - abs(1.0 - gmod(p, (float2)(2.0)));
}
static const float MIN_SIZE = 0.042;
float2 pdCenter(float2 cell, float shift, float4 h)
{
    return float2(cell.x + 0.5 + shift + (h.x - 0.5) * 0.16, cell.y + 0.5 + (h.y - 0.5) * 0.1);
}
float2 pdToUv(float2 p, float2 off, float size, float2 dir)
{
    float2 l = (p - off) * float2(size, size * ROW);
    float2 q = dir * l.x + float2(-dir.y, dir.x) * l.y;
    return q / float2(ratio, 1.0) + 0.5;
}
float4 pdStroke(float2 p, float2 c_, float2 cell, float4 h, float size, float k, float2 off, float t0_, float spread, float dur, float dry, float2 dir)
{
    float2 d = (p - c_) * float2(1.0, ROW);
    float tilt = (h.z - 0.5) * 0.12;
    float a = d.x + tilt * d.y;
    float b = d.y - tilt * d.x - (h.w - 0.5) * 0.12 * a * a;
    float L = 0.66 + 0.1 * h.w;
    float W = 0.17 + 0.03 * h.z;
    float aa = 0.0025 / size;
    float bw = b / W;
    float u = clamp(a / L, -1.0, 1.0);
    if (abs(bw) > 1.0 - 0.2 * u * u + aa / W || a > L + 0.06 + aa || a < 0.12 * bw * bw - L - aa)
    {
        return ((float4)(0.0));
    }
    float2 world = (c_ - off) * float2(size, size * ROW);
    float order = 0.55 * pdNoise(world * 3.0 + k * 5.0) + 0.45 * pdHash(cell * 1.7 + float2(k * 9.0, 3.0));
    float start = t0_ + spread * clamp((order - 0.15) / 0.7, 0.0, 1.0);
    float s = clamp((progress - start) / dur, 0.0, 1.0);
    if (s <= 0.0)
    {
        return ((float4)(0.0));
    }
    s = 1.0 - (1.0 - s) * (1.0 - s);
    float seed = h.x * 37.0 + k * 11.0;
    float hairs = clamp(size * 50.0, 3.0, 16.0);
    float br = 0.6 * pdNoise(float2(bw * 0.4 * hairs + seed, a * 2.0)) + 0.4 * pdNoise(float2(bw * 0.8 * hairs - seed, a * 1.2 + 5.0));
    float width = (0.8 + 0.2 * (1.0 - u * u)) * (0.92 + 0.08 * pdNoise(float2(a * 6.0, seed))) - 0.1 * br;
    float side = 1.0 - smoothstep(width - aa / W, width + aa / W, abs(bw));
    float tail = smoothstep(-aa, aa, a + L - 0.12 * bw * bw);
    float head = lerp(-L - 0.1, L + 0.2, s);
    float lay = smoothstep(0.0, 0.25, (head - a) / 0.2 - 0.6 * br);
    float lift = smoothstep(-aa, aa, L + 0.12 * (br - 0.5) - a);
    if (side * lay * lift <= 0.0)
    {
        return ((float4)(0.0));
    }
    float fb = pdNoise(float2(bw * hairs + seed, a * 0.9 - seed));
    float dryness = dry * smoothstep(0.1, 1.0, u);
    float cover = side * tail * lay * lift * (1.0 - dryness * (1.0 - smoothstep(0.3, 0.6, fb)));
    float ridge = bw * (1.0 - 0.5 * abs(bw)) * 0.8 + (br - 0.5) + 0.7 * (fb - 0.5);
    float facing = dot(float2(-dir.y, dir.x), float2(-0.6, 0.8));
    return float4(cover, -ridge * facing, start, br);
}
float pdUnder(float4 x, float4 y)
{
    return y.z > x.z ? 1.0 - y.x : 1.0;
}
void pdLayer(inout float4 acc, inout float left, float2 q, float size, float k, float th, float t0_, float spread, float dur, bool solid, float4 detail)
{
    if (progress <= t0_ || abs(left) < 0.001)
    {
        return;
    }
    size = max(size, MIN_SIZE);
    float2 dir = float2(cos(th), sin(th));
    float2 off = float2(k * 0.37, k * 0.61);
    float2 p = float2(dot(q, dir), dot(q, float2(-dir.y, dir.x))) / float2(size, size * ROW) + off;
    float r = floor(p.y - 0.5);
    float sh0 = pdHash(float2(r, 7.3));
    float sh1 = pdHash(float2(r + 1.0, 7.3));
    float x0 = floor(p.x - sh0 - 0.5);
    float x1 = floor(p.x - sh1 - 0.5);
    float2 c0 = float2(x0, r);
    float2 c1 = float2(x0 + 1.0, r);
    float2 c2 = float2(x1, r + 1.0);
    float2 c3 = float2(x1 + 1.0, r + 1.0);
    float2 kk = float2(k * 41.0, k * 17.0);
    float4 h0 = pdHash4(c0 + kk);
    float4 h1 = pdHash4(c1 + kk);
    float4 h2 = pdHash4(c2 + kk);
    float4 h3 = pdHash4(c3 + kk);
    float2 m0 = pdCenter(c0, sh0, h0);
    float2 m1 = pdCenter(c1, sh0, h1);
    float2 m2 = pdCenter(c2, sh1, h2);
    float2 m3 = pdCenter(c3, sh1, h3);
    float dry = solid ? 0.85 : 0.4;
    float4 s0 = pdStroke(p, m0, c0, h0, size, k, off, t0_, spread, dur, dry, dir);
    float4 s1 = pdStroke(p, m1, c1, h1, size, k, off, t0_, spread, dur, dry, dir);
    float4 s2 = pdStroke(p, m2, c2, h2, size, k, off, t0_, spread, dur, dry, dir);
    float4 s3 = pdStroke(p, m3, c3, h3, size, k, off, t0_, spread, dur, dry, dir);
    float v0 = s0.x * pdUnder(s0, s1) * pdUnder(s0, s2) * pdUnder(s0, s3);
    float v1 = s1.x * pdUnder(s1, s0) * pdUnder(s1, s2) * pdUnder(s1, s3);
    float v2 = s2.x * pdUnder(s2, s0) * pdUnder(s2, s1) * pdUnder(s2, s3);
    float v3 = s3.x * pdUnder(s3, s0) * pdUnder(s3, s1) * pdUnder(s3, s2);
    float4 k0 = detail;
    float4 k1 = detail;
    float4 k2 = detail;
    float4 k3 = detail;
    if (solid)
    {
        if (v0 > 0.0)
        {
            k0 = getToColor(pdFold(pdToUv(m0, off, size, dir)));
        }
        if (v1 > 0.0)
        {
            k1 = getToColor(pdFold(pdToUv(m1, off, size, dir)));
        }
        if (v2 > 0.0)
        {
            k2 = getToColor(pdFold(pdToUv(m2, off, size, dir)));
        }
        if (v3 > 0.0)
        {
            k3 = getToColor(pdFold(pdToUv(m3, off, size, dir)));
        }
    }
    float relief = impasto * (solid ? 0.18 : 0.12) * (1.0 - smoothstep(0.7, 0.95, progress));
    k0.rgb *= 1.0 + relief * (s0.y + 0.5 * (s0.w - 0.5));
    k1.rgb *= 1.0 + relief * (s1.y + 0.5 * (s1.w - 0.5));
    k2.rgb *= 1.0 + relief * (s2.y + 0.5 * (s2.w - 0.5));
    k3.rgb *= 1.0 + relief * (s3.y + 0.5 * (s3.w - 0.5));
    float vis = v0 + v1 + v2 + v3;
    acc += left * (k0 * v0 + k1 * v1 + k2 * v2 + k3 * v3);
    left *= 1.0 - vis;
}
float4 transition(float2 uv)
{
    float2 q = (uv - 0.5) * float2(ratio, 1.0);
    float4 to = getToColor(uv);
    float sz = brushSize;
    float th = angle * PI / 180.0;
    float x = crossing * 0.6;
    float4 col = ((float4)(0.0));
    float left = 1.0;
    pdLayer(col, left, q, sz * 0.2, 4.0, th - x * 0.3, 0.68, 0.2, 0.08, false, to);
    pdLayer(col, left, q, sz * 0.22, 3.0, th + x * 0.4, 0.56, 0.22, 0.08, false, to);
    pdLayer(col, left, q, sz * 0.36, 2.0, th - x * 0.7, 0.38, 0.26, 0.09, true, to);
    pdLayer(col, left, q, sz * 0.6, 1.0, th + x, 0.2, 0.28, 0.1, true, to);
    pdLayer(col, left, q, sz, 0.0, th, 0.0, 0.3, 0.12, true, to);
    col += left * getFromColor(uv);
    col = lerp(col, to, (float4)(smoothstep(0.92, 1.0, progress)));
    return clamp(col, (float4)(0.0), (float4)(1.0));
}
