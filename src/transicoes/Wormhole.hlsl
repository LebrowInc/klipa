// Wormhole, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float swirl = 0.5;
static const float ring = 0.6;
static const float PI = 3.14159265;
static const int STEPS = 16;
float2 mirrored(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float skyRadius(float th)
{
    float k = 1.2 * max(th - 1.4, 0.0);
    return th < 1.4 ? tan(0.5 * th) : tan(0.7) + 0.7 * k / (1.0 + k);
}
float4 trace(float rs, float2 dir, float A, float field)
{
    float2 asp = float2(ratio, 1.0);
    float b = max(sin(A), 0.0);
    float l0 = cos(A);
    float al = 2.0 * atan(rs / (2.0 * field));
    float L = sin(al);
    float m2 = (L - b) * (L + b);
    bool through = m2 < 0.0;
    bool crit = l0 < 0.0 && abs(m2) < 0.3 * b * b;
    float x0 = 0.0, x1 = 1.0;
    if (!crit)
    {
        if (through)
        {
            x0 = -0.5 * PI;
            x1 = atan2(l0, sqrt(-m2));
        }
        else
        {
            float psi = asin(clamp(sqrt(m2) / max(abs(l0), 1e-4), 0.0, 1.0));
            x0 = l0 > 0.0 ? psi : 0.0;
            x1 = l0 > 0.0 ? PI : psi;
        }
    }
    float w = (x1 - x0) / ((float)(STEPS));
    float phi = 0.0;
    for (int i = 0; i < STEPS; i++)
    {
        float x = x0 + (((float)(i)) + 0.5) * w;
        float s = sin(x);
        float h = 1.0 - x;
        float l = x - l0 * h;
        phi += crit ? L / sqrt(max((l * l + b * b * h * h) * (l * l - m2 * h * h), 1e-9)) : L / sqrt(max(through ? b * b - L * L * s * s : m2 + b * b * s * s, 0.02 * b * b + 1e-9));
    }
    phi *= w;
    bool other = through || l0 < 0.0;
    float th = other ? phi : PI - phi;
    float bend = th - al;
    float a = swirl * 2.0 * bend / (1.0 + abs(bend));
    float2 e = mul(dir, float2x2(cos(a), sin(a), -sin(a), cos(a)));
    float2 q = e * ((float)sign(th)) * skyRadius(abs(th)) * 2.0 * field;
    if (other)
    {
        float2 k = 1.8 / asp * (1.0 - smoothstep(0.7, 2.7, A));
        q /= sqrt(1.0 + q * q * k * k);
    }
    float2 st = mirrored(0.5 + q / asp);
    float4 c_ = other ? getToColor(st) : getFromColor(st);
    float off = (L - b) / (0.03 + 0.1 * b);
    float edge = smoothstep(0.0, 0.12, b) * smoothstep(0.0, 0.3, l0);
    c_.rgb *= 1.0 - 0.35 * edge * exp(-abs(off) * 0.6) * (through ? 1.0 : 0.6);
    c_.rgb = min(c_.rgb + ring * edge * (0.25 + 0.75 * c_.rgb) * exp(-off * off * 5.0), (float3)(1.0));
    return float4(c_.rgb * c_.a, c_.a);
}
float4 transition(float2 uv)
{
    float p = progress;
    float A = PI * p * p * (2.0 - p);
    float2 asp = float2(ratio, 1.0);
    float field = 0.3 * length(asp);
    float2 d = (uv - 0.5) * asp;
    float rs = max(length(d), 1e-4);
    float2 dir = length(d) > 1e-5 ? normalize(d) : float2(1.0, 0.0);
    float rim = 2.0 * field * tan(0.5 * min(A, 1.6));
    float dr = 0.0014 * exp(-abs(rs - rim) / (0.02 + 0.06 * rim)) * smoothstep(0.0, 0.15, A) * (1.0 - smoothstep(1.4, 1.6, A));
    float4 c_ = trace(rs, dir, A, field);
    if (dr > 1e-4)
    {
        c_ += trace(max(abs(rs - dr), 1e-4), rs < dr ? -dir : dir, A, field) + trace(rs + dr, dir, A, field);
        c_ /= 3.0;
    }
    return c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
}
