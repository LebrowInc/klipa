// Hologram, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
#define tint c[3].rgb
static const float4 background = float4(0.0, 0.02, 0.05, 1.0);
static const float scanlines = 150.0;
static const float jitter = 0.04;
static const float flicker = 0.6;
static const float PI = 3.14159265;
static const float STEPS = 32.0;
float hash(float2 p)
{
    p = frac(p * float2(443.897, 441.423));
    p += dot(p, p.yx + 19.19);
    return frac((p.x + p.y) * p.x);
}
float luma(float3 c_)
{
    return dot(c_, float3(0.299, 0.587, 0.114));
}
float4 premultiplied(float4 c_)
{
    return float4(c_.rgb * c_.a, c_.a);
}
float4 source(float2 uv, float m)
{
    return m > 0.5 ? getToColor(uv) : getFromColor(uv);
}
float4 transition(float2 uv)
{
    float p = progress;
    float h = smoothstep(0.0, 0.3, p) * (1.0 - smoothstep(0.7, 1.0, p));
    float b = smoothstep(0.0, 1.0, 1.0 - abs(p - 0.5) / 0.22);
    float f = floor(p * STEPS);
    float band = floor(uv.y * 36.0);
    float jump = step(1.0 - (0.2 + 0.6 * b) * h, hash(float2(band, f)));
    float offset = (hash(float2(band, f + 0.37)) - 0.5) * 2.0 * jitter * jump * (0.3 + 0.7 * b);
    offset += sin(uv.y * 23.0 + f * 1.7) * 0.0015 * h;
    float2 q = uv + float2(offset, 0.0);
    float m = step(hash(float2(floor(uv.y * 24.0), 7.0)), (p - 0.35) / 0.3);
    float4 c_ = source(clamp(q, (float2)(0.0), (float2)(1.0)), m);
    float2 dx = float2(0.003 + 0.01 * b, 0.0);
    float l = luma(c_.rgb);
    float4 cr = source(clamp(q + dx, (float2)(0.0), (float2)(1.0)), m);
    float4 cb = source(clamp(q - dx, (float2)(0.0), (float2)(1.0)), m);
    float lr = luma(cr.rgb) * cr.a;
    float lb = luma(cb.rgb) * cb.a;
    float3 g = smoothstep((float3)(0.05), (float3)(0.9), float3(lr, l, lb));
    float3 holo = tint * (0.06 + 1.25 * g) + 0.45 * g * g * g;
    float roll = frac(uv.y + 2.0 * p);
    holo += tint * 0.35 * smoothstep(0.85, 1.0, roll) * (1.0 - smoothstep(0.98, 1.0, roll));
    holo = clamp(holo, (float3)(0.0), (float3)(1.0));
    float inside = step(0.0, q.x) * step(q.x, 1.0);
    float lines = 0.5 + 0.5 * sin((uv.y * scanlines - p * 6.0) * 2.0 * PI);
    float vis = lerp(1.0, 0.15 + 0.85 * lines, h);
    vis *= 1.0 - flicker * (0.25 + 0.75 * b) * hash(float2(f, 3.1)) * h;
    float gap = step(hash(float2(floor(uv.y * 90.0), f + 0.71)), flicker * 0.45 * b);
    vis *= 1.0 - gap;
    float4 layer = float4(holo, c_.a * vis * inside);
    float4 plain = premultiplied(source(uv, m));
    float4 back = premultiplied(float4(background.rgb, background.a * max(plain.a, layer.a)));
    float4 holoColor = premultiplied(layer) + back * (1.0 - layer.a);
    float4 o = lerp(plain, holoColor, (float4)(h));
    return o.a > 0.0 ? float4(o.rgb / o.a, o.a) : ((float4)(0.0));
}
