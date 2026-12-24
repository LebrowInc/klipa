// Gallery, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float direction = 1.0;
static const float tilt = 0.6;
static const float gap = 0.15;
static const float zoom = 2.0;
static const float reflection = 0.3;
static const float4 background = float4(0.07, 0.07, 0.08, 1.0);
static const float FOCAL = 1.6;
static const float MAX_ANGLE = 1.4;
static const float NEIGHBOUR = 0.3;
static const float AA = 0.002;
float4 premultiply(float4 c_)
{
    return float4(c_.rgb * c_.a, c_.a);
}
float offset(float k, float camQ, float spacing)
{
    return clamp((k * spacing - camQ) / spacing, -1.0, 1.0);
}
float4 slideHit(float3 o, float3 d, float k, float s, float camQ, float spacing, float aa)
{
    float a = -s * MAX_ANGLE * tilt * offset(k, camQ, spacing);
    float3 c_ = float3(s * k * spacing, 0.0, 0.0);
    float3 tg = float3(cos(a), 0.0, sin(a));
    float3 n = float3(-tg.z, 0.0, tg.x);
    float dn = dot(d, n);
    if (abs(dn) < 1e-5)
    {
        return float4(0.0, 0.0, -1.0, 0.0);
    }
    float t = dot(c_ - o, n) / dn;
    float3 q = o + d * t - c_;
    float lx = dot(q, tg) + 0.5 * ratio;
    float ly = q.y + 0.5;
    float jx = abs(t * (tg.x - dot(d, tg) * n.x / dn));
    float ex = min(lx, ratio - lx) / max(jx, 1e-6);
    float ey = min(ly, 1.0 - ly) / max(t, 1e-6);
    float cov = t > 0.0 ? clamp(0.5 + min(ex, ey) / aa, 0.0, 1.0) : 0.0;
    return float4(lx / ratio, ly, t, cov);
}
float4 slideColor(float4 h, float k, float camQ, float spacing, float refl, float4 bg)
{
    if (h.w <= 0.0)
    {
        return ((float4)(0.0));
    }
    float2 st = clamp(h.xy, (float2)(0.0), (float2)(1.0));
    float4 c_ = premultiply(k < 0.5 ? getFromColor(st) : getToColor(st));
    c_.rgb *= 1.0 - 0.3 * tilt * abs(offset(k, camQ, spacing));
    if (k < -0.5 || k > 1.5)
    {
        c_ = lerp(bg, c_, (float4)(NEIGHBOUR));
    }
    float f = refl > 0.0 ? refl * (1.0 - smoothstep(0.0, 0.6, st.y)) : 1.0;
    return c_ * (h.w * f);
}
float sceneCover(float3 o, float3 d, float s, float camQ, float spacing, float aa)
{
    float kc = floor(s * (o.x + d.x * o.z / -d.z) / spacing + 0.5);
    float w0 = slideHit(o, d, kc - 1.0, s, camQ, spacing, aa).w;
    float w1 = slideHit(o, d, kc, s, camQ, spacing, aa).w;
    float w2 = slideHit(o, d, kc + 1.0, s, camQ, spacing, aa).w;
    return 1.0 - (1.0 - w0) * (1.0 - w1) * (1.0 - w2);
}
float4 scene(float3 o, float3 d, float s, float camQ, float spacing, float aa, float refl, float4 bg)
{
    float wallQ = s * (o.x + d.x * o.z / -d.z);
    float kc = floor(wallQ / spacing + 0.5);
    float4 h0 = slideHit(o, d, kc - 1.0, s, camQ, spacing, aa);
    float4 h1 = slideHit(o, d, kc, s, camQ, spacing, aa);
    float4 h2 = slideHit(o, d, kc + 1.0, s, camQ, spacing, aa);
    float4 c0 = slideColor(h0, kc - 1.0, camQ, spacing, refl, bg);
    float4 c1 = slideColor(h1, kc, camQ, spacing, refl, bg);
    float4 c2 = slideColor(h2, kc + 1.0, camQ, spacing, refl, bg);
    float t0_ = h0.w > 0.0 ? h0.z : 1e6;
    float t1_ = h1.w > 0.0 ? h1.z : 1e6;
    float t2_ = h2.w > 0.0 ? h2.z : 1e6;
    float4 tc = (float4)0;
    float tt = 0;
    if (t0_ < t1_)
    {
        tc = c0;
        c0 = c1;
        c1 = tc;
        tt = t0_;
        t0_ = t1_;
        t1_ = tt;
    }
    if (t1_ < t2_)
    {
        tc = c1;
        c1 = c2;
        c2 = tc;
        tt = t1_;
        t1_ = t2_;
        t2_ = tt;
    }
    if (t0_ < t1_)
    {
        tc = c0;
        c0 = c1;
        c1 = tc;
    }
    float4 col = c0;
    col = c1 + col * (1.0 - c1.a);
    col = c2 + col * (1.0 - c2.a);
    return col;
}
float4 transition(float2 uv)
{
    float p = progress;
    float s = direction < 0.0 ? -1.0 : 1.0;
    float spacing = ratio * (1.0 + gap);
    float back = smoothstep(0.0, 0.42, p) * (1.0 - smoothstep(0.58, 1.0, p));
    float m = clamp((p - 0.18) / 0.64, 0.0, 1.0);
    float glide = m * m * m * (m * (m * 6.0 - 15.0) + 10.0);
    float camQ = spacing * glide;
    float3 o = float3(s * camQ, 0.0, FOCAL * (1.0 + zoom * back));
    float3 d = float3((uv - 0.5) * float2(ratio, 1.0), -FOCAL);
    float amount = min(1.0, 40.0 * back);
    float aa = max(AA * amount, 1e-6);
    float4 bg = premultiply(background);
    float4 col = scene(o, d, s, camQ, spacing, aa, 0.0, bg);
    if (col.a < 1.0)
    {
        float4 under = bg;
        if (d.y < 0.0 && reflection > 0.0)
        {
            float4 r = scene(float3(o.x, -1.0 - o.y, o.z), float3(d.x, -d.y, d.z), s, camQ, spacing, aa, reflection, bg);
            under = r + bg * (1.0 - r.a);
        }
        col += under * (lerp(1.0, amount, sceneCover(o, d, s, camQ, spacing, aa)) * (1.0 - col.a));
    }
    return col.a > 0.0 ? float4(col.rgb / col.a, col.a) : ((float4)(0.0));
}
