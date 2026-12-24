// SlideProjector, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float bounce = 0.5;
static const float defocus = 0.5;
static const float flicker = 0.5;
static const float4 lampColor = float4(1.0, 0.95, 0.84, 1.0);
static const float PI = 3.14159265;
static const float MOUNT = 0.07;
static const float CLEAR = 1.0 + MOUNT;
static const int TAPS = 16;
float hash(float n)
{
    float3 p3 = frac(((float3)(n)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float liftOut(float p)
{
    float u = clamp((p - 0.05) / 0.3, 0.0, 1.0);
    float d = clamp(p / 0.12, 0.0, 1.0);
    float s = sin(PI * d);
    return CLEAR * u * u * (0.6 + 0.4 * u) - (0.004 + 0.012 * bounce) * s * s;
}
float dropIn(float p)
{
    float v = clamp((p - 0.37) / 0.19, 0.0, 1.0);
    float y = CLEAR * (1.0 - v * v);
    float w = clamp((p - 0.56) / 0.22, 0.0, 1.0);
    float h = 0.06 * bounce;
    float s1 = clamp(w / 0.72, 0.0, 1.0);
    float s2 = clamp((w - 0.72) / 0.28, 0.0, 1.0);
    return y + h * 4.0 * s1 * (1.0 - s1) + h * 0.15 * 4.0 * s2 * (1.0 - s2);
}
float blurAmount(float p)
{
    float s = clamp((p - 0.56) / 0.4, 0.0, 1.0);
    float k = 1.0 - s;
    float hunt = abs(cos(s * PI * 1.5)) * k;
    return smoothstep(0.04, 0.3, p) * (p < 0.56 ? 1.0 : hunt);
}
float band(float y, float a, float b, float aa)
{
    return clamp((min(y - a, b - y)) / aa + 0.5, 0.0, 1.0);
}
float4 gate(float2 q, float yf, float yt, float light, float shade)
{
    float af = 0.0015 * min(abs(yf) * 400.0, 1.0) + 1e-6;
    float at = 0.0015 * min(abs(yt) * 400.0, 1.0) + 1e-6;
    float4 c_ = float4(lampColor.rgb * lampColor.a * light, lampColor.a);
    float mf = band(q.y, yf - MOUNT, yf + 1.0 + MOUNT, af);
    float mt = band(q.y, yt - MOUNT, yt + 1.0 + MOUNT, at);
    c_.rgb *= 1.0 - 0.96 * max(mf, mt);
    float pf = band(q.y, yf, yf + 1.0, af);
    if (pf > 0.0)
    {
        float4 t = getFromColor(float2(q.x, q.y - yf));
        c_ = lerp(c_, float4(t.rgb * t.a * shade, t.a), (float4)(pf));
    }
    float pt = band(q.y, yt, yt + 1.0, at);
    if (pt > 0.0)
    {
        float4 t = getToColor(float2(q.x, q.y - yt));
        c_ = lerp(c_, float4(t.rgb * t.a * shade, t.a), (float4)(pt));
    }
    return c_;
}
float4 transition(float2 uv)
{
    float p = progress;
    float yf = liftOut(p);
    float yt = dropIn(p);
    float dp = 0.004;
    float vf = (liftOut(p + dp) - liftOut(p - dp)) / (2.0 * dp);
    float vt = (dropIn(p + dp) - dropIn(p - dp)) / (2.0 * dp);
    float smear = min(max(abs(vf), abs(vt)) * 0.012, 0.07);
    float b = blurAmount(p);
    float radius = defocus * 0.02 * b;
    float zoom = 1.0 + 0.025 * defocus * b;
    float2 c0 = (uv - 0.5) / zoom + 0.5;
    float env = smoothstep(0.0, 0.12, p) * (1.0 - smoothstep(0.72, 1.0, p));
    float fc = p * 30.0;
    float fl = lerp(hash(floor(fc)), hash(floor(fc) + 1.0), smoothstep(0.3, 0.7, frac(fc)));
    float2 d = (uv - 0.5) * float2(ratio, 1.0) / (0.5 * sqrt(ratio * ratio + 1.0));
    float light = (1.0 - 0.3 * dot(d, d)) * (1.0 - 0.3 * flicker * fl * env);
    float shade = lerp(1.0, 0.92 * light, env);
    float4 c_ = (float4)0;
    if (radius + smear < 1e-4)
    {
        c_ = gate(c0, yf, yt, light, shade);
        return c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
    }
    c_ = ((float4)(0.0));
    for (int i = 0; i < TAPS; i++)
    {
        float fi = ((float)(i));
        float a = fi * 2.39996;
        float2 o = sqrt((fi + 0.5) / ((float)(TAPS))) * float2(cos(a) / ratio, sin(a)) * radius;
        o.y += ((fi + 0.5) / ((float)(TAPS)) - 0.5) * smear;
        float2 q = 1.0 - abs(1.0 - abs(c0 + o));
        c_ += gate(q, yf, yt, light, shade);
    }
    c_ /= ((float)(TAPS));
    return c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
}
