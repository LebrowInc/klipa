// FlowDissolve, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(1.0, 0.0);
static const float travel = 0.4;
static const float swirl = 1.0;
static const float seed = 0.0;
static const int STEPS = 16;
static const float PI = 3.141592653589793;
static const float CELL = 0.5;
static const float R = 0.17;
static const float GAMMA = 9.0;
static const float FRONT_TIME = 1.12;
float3 hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yxz + 33.33);
    return frac((p3.xxy + p3.yzz) * p3.zyx);
}
float3 eddy(float2 c_)
{
    float3 h = hash(c_ + 47.0 * seed);
    return float3((c_ + 0.5 + 0.4 * (h.xy - 0.5)) * CELL, (h.z < 0.5 ? -1.0 : 1.0) * (0.7 + 0.6 * abs(h.z - 0.5)));
}
float3x3 eddies(float2 c_)
{
    float3 l = eddy(c_ - float2(1.0, 0.0));
    float3 m = eddy(c_);
    float3 r = eddy(c_ + float2(1.0, 0.0));
    return float3x3(l.x, m.x, r.x, l.y, m.y, r.y, l.z, m.z, r.z);
}
float2 stir(float2 x, float3x3 e)
{
    float3 rx = x.x - e[0];
    float3 ry = x.y - e[1];
    float3 g = e[2] * exp(-(rx * rx + ry * ry) / (R * R));
    return float2(-dot(g, ry), dot(g, rx));
}
float2 flow(float2 x, float2 drift, inout float2 cell, inout float3x3 e0, inout float3x3 e1, inout float3x3 e2)
{
    float2 c_ = floor(x / CELL);
    if (any((c_) != (cell)))
    {
        cell = c_;
        e0 = eddies(c_ - float2(0.0, 1.0));
        e1 = eddies(c_);
        e2 = eddies(c_ + float2(0.0, 1.0));
    }
    return drift + swirl * GAMMA * (stir(x, e0) + stir(x, e1) + stir(x, e2));
}
float2 fold(float2 p, float2 s)
{
    float2 u = p / s + 0.5;
    return 1.0 - abs(1.0 - gmod(u, (float2)(2.0)));
}
float4 transition(float2 uv)
{
    float2 d = normalize(direction);
    float2 s = float2(ratio, 1.0) / min(ratio, 1.0);
    float2 x = (uv - 0.5) * s;
    float e = progress * progress * (3.0 - 2.0 * progress);
    float ha = -travel * e / ((float)(STEPS));
    float hb = travel * (1.0 - e) / ((float)(STEPS));
    float hf = -FRONT_TIME / ((float)(STEPS)) * sin(PI * progress);
    float2 cell = ((float2)(1e5));
    float3x3 e0 = float3x3(0.0, 0, 0, 0, 0.0, 0, 0, 0, 0.0), e1 = float3x3(0.0, 0, 0, 0, 0.0, 0, 0, 0, 0.0), e2 = float3x3(0.0, 0, 0, 0, 0.0, 0, 0, 0, 0.0);
    float2 xf = x;
    for (int i = 0; i < STEPS; i++)
    {
        float2 mid = xf + 0.5 * hf * flow(xf, ((float2)(0.0)), cell, e0, e1, e2);
        xf += hf * flow(mid, ((float2)(0.0)), cell, e0, e1, e2);
    }
    float ext = 0.5 * dot(abs(d), s) + 0.02;
    float f = lerp(-ext, ext, 0.5 * (progress + e)) - dot(xf, d);
    float m = smoothstep(-0.006, 0.006, f);
    float2 xa = x, xb = x;
    float4 a = ((float4)(0.0)), b = ((float4)(0.0));
    float wsum = 0.0;
    for (int i = 1; i <= STEPS; i++)
    {
        float t = ((float)(i)) / ((float)(STEPS));
        float t2_ = t * t, t4 = t2_ * t2_;
        float w = 0.02 + t4 * t4;
        wsum += w;
        if (m < 1.0)
        {
            xa += ha * flow(xa, 0.5 * d, cell, e0, e1, e2);
            float4 c_ = getFromColor(fold(xa, s));
            a += w * float4(c_.rgb * c_.a, c_.a);
        }
        if (m > 0.0)
        {
            xb += hb * flow(xb, 0.5 * d, cell, e0, e1, e2);
            float4 c_ = getToColor(fold(xb, s));
            b += w * float4(c_.rgb * c_.a, c_.a);
        }
    }
    float4 c_ = lerp(a, b, (float4)(m)) / wsum;
    c_.rgb *= 1.0 - 0.3 * (1.0 - m) * exp(-abs(f) / 0.03) * sin(PI * progress);
    return c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
}
