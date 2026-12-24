// Shatter, de lbl. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.5);
static const float shards = 6.0;
static const float gravity = 1.0;
static const float seed = 0.0;
static const float EYE = 2.5;
static const float JITTER = 0.32;
static const float EDGE = 0.0012;
static const float CRACK_WIDTH = 0.0025;
static const float BEVEL = 0.006;
float3 hash32(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yxz + 33.33);
    return frac((p3.xxy + p3.yzz) * p3.zyx);
}
float cellSize()
{
    return 1.0 / clamp(shards, 3.0, 8.0);
}
float2 seedOffset()
{
    return float2(37.0, 17.0) * floor(seed);
}
float2 corner(float2 p)
{
    return (p + JITTER * (2.0 * hash32(p + seedOffset()).xy - 1.0)) * cellSize();
}
float side(float2 q, float2 a, float2 b)
{
    float2 d = b - a;
    return (d.x * (q.y - a.y) - d.y * (q.x - a.x)) / length(d);
}
bool diagonalUp(float2 c_)
{
    return hash32(c_ + seedOffset() + 0.5).z > 0.5;
}
float triangleDist(float2 q, float2 p0, float2 p1, float2 p2)
{
    return min(min(side(q, p0, p1), side(q, p1, p2)), side(q, p2, p0));
}
float4 locate(float2 q)
{
    float2 c_ = floor(q / cellSize());
    float2 a = (float2)0, b = (float2)0, cc = (float2)0, d = (float2)0;
    for (int i = 0; i < 2; i++)
    {
        a = corner(c_);
        b = corner(c_ + float2(1.0, 0.0));
        cc = corner(c_ + 1.0);
        d = corner(c_ + float2(0.0, 1.0));
        c_.x += side(q, d, a) < 0.0 ? -1.0 : (side(q, b, cc) < 0.0 ? 1.0 : 0.0);
        a = corner(c_);
        b = corner(c_ + float2(1.0, 0.0));
        cc = corner(c_ + 1.0);
        d = corner(c_ + float2(0.0, 1.0));
        c_.y += side(q, a, b) < 0.0 ? -1.0 : (side(q, cc, d) < 0.0 ? 1.0 : 0.0);
    }
    a = corner(c_);
    b = corner(c_ + float2(1.0, 0.0));
    cc = corner(c_ + 1.0);
    d = corner(c_ + float2(0.0, 1.0));
    bool up = diagonalUp(c_);
    float d0 = up ? triangleDist(q, a, b, cc) : triangleDist(q, a, b, d);
    float d1 = up ? triangleDist(q, a, cc, d) : triangleDist(q, b, cc, d);
    return float4(c_, d1 > d0 ? 1.0 : 0.0, abs(max(d0, d1)));
}
float3 rotate(float3 v, float3 k, float c_, float s)
{
    return v * c_ + cross(k, v) * s + k * dot(k, v) * (1.0 - c_);
}
float2 impact()
{
    return clamp(center, (float2)(0.0), (float2)(1.0)) * float2(ratio, 1.0);
}
float reach()
{
    float2 c_ = impact();
    return length(max(c_, float2(ratio, 1.0) - c_));
}
float fallMargin()
{
    return 0.1 + 1.5 * cellSize();
}
float releaseTime(float2 mid, float dn, float h, float g, float margin)
{
    float latest = max(0.98 - sqrt(2.0 * (mid.y + margin) / g), 0.04);
    return 0.04 + (latest - 0.04) * (0.8 * pow(dn, 0.8) + 0.2 * h);
}
float flash(float2 q)
{
    float f = sin(3.141592653589793 * clamp(progress / 0.12, 0.0, 1.0));
    float2 d = q - impact();
    return 0.6 * f * exp(-dot(d, d) / (0.004 + 0.02 * progress));
}
float4 transition(float2 uv)
{
    float s = cellSize();
    float2 a = float2(uv.x * ratio, uv.y);
    float3 eye = float3(0.5 * ratio, 0.5, -EYE);
    float3 ray = float3(a, 0.0) - eye;
    float3 light = normalize(float3(-0.35, 0.55, -1.0));
    float3 halfway = normalize(light - normalize(ray));
    float g = 12.0 * clamp(gravity, 0.5, 3.0);
    float2 imp = impact();
    float rch = reach();
    float margin = fallMargin();
    float crackTime = clamp(0.6 * (0.94 - sqrt(2.0 * (1.0 + margin) / g)), 0.05, 0.22);
    float4 pane = ((float4)(0.0));
    float paneDepth = 1e9;
    float4 here = locate(a);
    float2 hc = here.xy;
    float2 ha = corner(hc), hb = corner(hc + float2(1.0, 0.0)), hcc = corner(hc + 1.0), hd = corner(hc + float2(0.0, 1.0));
    bool hup = diagonalUp(hc);
    float2 hcenter = here.z < 0.5 ? (hup ? ha + hb + hcc : ha + hb + hd) : (hup ? ha + hcc + hd : hb + hcc + hd);
    float3 hh = hash32(hc + float2(0.31, 0.57) * (here.z + 1.0) + seedOffset());
    hcenter /= 3.0;
    if (progress < releaseTime(hcenter, clamp(length(hcenter - imp) / rch, 0.0, 1.0), hh.x, g, margin))
    {
        float4 col = getFromColor(uv);
        float crack = clamp((progress - crackTime * length(a - imp) / rch) / 0.03, 0.0, 1.0);
        float tilt = 0.06 * crack * (hh.x - 0.5);
        float3 n = rotate(float3(0.0, 0.0, -1.0), normalize(float3(hh.yz - 0.5, 0.0) + 1e-4), cos(tilt), sin(tilt));
        col.rgb *= 1.0 + 1.2 * (dot(n, light) + light.z);
        col.rgb += crack * 0.35 * pow(max(dot(n, halfway), 0.0), 400.0) * col.a;
        float line_ = crack * (1.0 - smoothstep(0.0, CRACK_WIDTH, here.w));
        col.rgb = lerp(col.rgb, float3(0.95, 0.98, 1.0) * col.a, (float3)(0.85 * line_));
        pane = col;
        paneDepth = 1.0;
    }
    float t1_ = 1e9, t2_ = 1e9;
    float4 c1 = ((float4)(0.0)), c2 = ((float4)(0.0));
    float a1 = 0.0, a2 = 0.0;
    float shadow = 0.0;
    float2 look = a - 0.06 * progress * (a - imp) / rch - (a - eye.xy) * 0.06 * progress;
    float2 g0 = floor(look / s) - 1.0;
    float rows = ceil(1.0 / s);
    float j0 = max(g0.y, -1.0);
    float highest = g0.y + min(10.5, 4.0 + (0.5 * g * progress * progress + 0.25 * progress) / s);
    float raySq = dot(ray, ray);
    for (int ci = 0; ci < 3; ci++)
    {
        float2 cd = corner(float2(g0.x + ((float)(ci)), j0)), ccc = corner(float2(g0.x + ((float)(ci)) + 1.0, j0));
        for (int ri = 0; ri < 11; ri++)
        {
            float2 c_ = float2(g0.x + ((float)(ci)), j0 + ((float)(ri)));
            if (c_.y > rows || c_.y > highest)
            {
                break;
            }
            float2 ca = cd, cb = ccc;
            cd = corner(c_ + float2(0.0, 1.0));
            ccc = corner(c_ + 1.0);
            bool up = diagonalUp(c_);
            for (int k = 0; k < 2; k++)
            {
                float2 p0 = (k == 1 && !up) ? cb : ca;
                float2 p1 = k == 0 ? cb : ccc;
                float2 p2 = (k == 0 && up) ? ccc : cd;
                float2 mid = (p0 + p1 + p2) / 3.0;
                float3 h1 = hash32(c_ + float2(0.31, 0.57) * ((float)(k + 1)) + seedOffset());
                float2 away = mid - imp;
                float dist = length(away);
                float dn = clamp(dist / rch, 0.0, 1.0);
                float e = progress - releaseTime(mid, dn, h1.x, g, margin);
                if (e <= 0.0)
                {
                    continue;
                }
                float2 d0 = p0 - mid, d1 = p1 - mid, d2 = p2 - mid;
                float size2 = max(dot(d0, d0), max(dot(d1, d1), dot(d2, d2)));
                if (abs(mid.y - 0.5 * g * e * e - a.y) > 1.25 * sqrt(size2) + 0.36 * e)
                {
                    continue;
                }
                float near = 1.0 - dn;
                float3 vel = float3(away / max(dist, 1e-3) * (0.03 + 0.08 * h1.y) * (0.4 + near), -(0.05 + 0.2 * near * h1.z));
                float3 pos = float3(mid, 0.0) + vel * e - float3(0.0, 0.5 * g * e * e, 0.0);
                if (pos.y + 1.5 * s < -0.05)
                {
                    continue;
                }
                float3 missed = cross(pos - eye, ray);
                float3 unlit = cross(pos - float3(a, 0.0), light);
                bool seen = dot(missed, missed) < size2 * raySq;
                bool lit_ = dot(unlit, unlit) < size2;
                if (!seen && !lit_)
                {
                    continue;
                }
                float3 h2 = hash32(c_ + float2(0.73, 0.19) * ((float)(k + 1)) + seedOffset());
                float3 axis = normalize(float3(h2.x - 0.5, h2.y - 0.5, 0.3 * (h2.z - 0.5)) + 1e-4);
                float angle = (3.0 + 5.0 * h2.z) * (h2.x < 0.5 ? -1.0 : 1.0) * e;
                float cs = cos(angle), sn = sin(angle);
                float3 n = rotate(float3(0.0, 0.0, -1.0), axis, cs, sn);
                float rel = smoothstep(0.0, 0.04, e);
                float den = dot(ray, n);
                float t = dot(pos - eye, n) / (abs(den) > 1e-4 ? den : 1e-4);
                if (seen && t > 0.0 && t < t2_ && t < paneDepth)
                {
                    float2 q = mid + rotate(eye + t * ray - pos, axis, cs, -sn).xy;
                    float border = min(min(q.x, ratio - q.x), min(q.y, 1.0 - q.y));
                    float inside = triangleDist(q, p0, p1, p2);
                    float ed = min(inside, border);
                    if (ed > 0.0)
                    {
                        float3 nf = den > 0.0 ? -n : n;
                        float4 col = getFromColor(float2(q.x / ratio, q.y));
                        col.rgb *= lerp(1.0, clamp(dot(nf, light) / -light.z, 0.45, 1.1), rel);
                        float glint = max(dot(nf, halfway), 0.0);
                        col.rgb += rel * 0.3 * pow(glint, 60.0) * col.a;
                        float line_ = 0.85 * (1.0 - smoothstep(0.0, CRACK_WIDTH, inside)) * (1.0 - rel);
                        float bevel = 0.8 * rel * (1.0 - smoothstep(0.0, BEVEL, ed)) * (0.3 + 0.7 * pow(glint, 6.0));
                        col.rgb = lerp(col.rgb, float3(0.92, 0.97, 0.97) * col.a, (float3)(max(line_, bevel)));
                        float cover = lerp(1.0, smoothstep(0.0, 2.0 * EDGE, ed), rel);
                        if (t < t1_)
                        {
                            t2_ = t1_;
                            c2 = c1;
                            a2 = a1;
                            t1_ = t;
                            c1 = col;
                            a1 = cover;
                        }
                        else
                        {
                            t2_ = t;
                            c2 = col;
                            a2 = cover;
                        }
                    }
                }
                float lden = dot(light, n);
                float ts = dot(pos - float3(a, 0.0), n) / (abs(lden) > 1e-4 ? lden : 1e-4);
                if (lit_ && ts > 0.0)
                {
                    float2 qs = mid + rotate(float3(a, 0.0) + ts * light - pos, axis, cs, -sn).xy;
                    float eds = min(triangleDist(qs, p0, p1, p2), min(min(qs.x, ratio - qs.x), min(qs.y, 1.0 - qs.y)));
                    if (eds > 0.0)
                    {
                        shadow = max(shadow, rel * smoothstep(0.0, 0.004 + 0.08 * ts, eds) * 0.45 * (1.0 - smoothstep(0.1, 0.9, ts)));
                    }
                }
            }
        }
    }
    float4 back = getToColor(uv);
    back.rgb *= 1.0 - shadow;
    pane.rgb *= 1.0 - shadow;
    if (paneDepth == 1.0)
    {
        back = pane;
    }
    float4 color = c1 * a1 + c2 * min(a2, 1.0 - a1) + back * max(1.0 - a1 - a2, 0.0);
    color.rgb += flash(a) * color.a;
    return color;
}
