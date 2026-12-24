// CircleBurst, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.5);
#define color1 float4(c[3].rgb, 1)
#define color2 float4(c[3].rgb * 0.45, 1)
#define color3 float4(c[3].rgb * 0.12, 1)
static const float stagger = 0.3;
static const float AA = 0.0015;
static const float SW = 0.03;
static const float SO = 0.32;
float phase(float s, float d)
{
    return clamp((progress - s) / d, 0.0, 1.0);
}
float radius(float t, float R)
{
    float u = 1.0 - t;
    return lerp(-SW - AA, R, lerp(t, 1.0 - u * u * u, 0.8));
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(abs(v), (float2)(2.0)));
}
float4 layer(float4 p, float4 c_, float r, float x)
{
    float k = smoothstep(r - AA, r + AA, x);
    float s = SO * c_.a * k * (1.0 - smoothstep(0.0, SW, x - r));
    p = p * (1.0 - s) + float4(0.0, 0.0, 0.0, s);
    k = c_.a * (1.0 - k);
    return p * (1.0 - k) + float4(c_.rgb, 1.0) * k;
}
float4 transition(float2 uv)
{
    float2 asp = float2(ratio, 1.0);
    float x = length((uv - center) * asp);
    float R = length(max(center, 1.0 - center) * asp) + SW + AA;
    float k = clamp(stagger, 0.0, 1.0);
    float d = 1.0 / (1.0 + 3.0 * k);
    float t = phase(0.0, d);
    float4 a = getFromColor(mirror(center + (uv - center) / (1.0 + 0.06 * t * (2.0 - t))));
    float4 p = float4(a.rgb * a.a, a.a);
    p = layer(p, color1, radius(t, R), x);
    p = layer(p, color2, radius(phase(k * d, d), R), x);
    float r = radius(phase(2.0 * k * d, d), R);
    p = layer(p, color3, r, x);
    t = phase(3.0 * k * d, d);
    float h = radius(t, R);
    float u = 1.0 - t;
    float4 b = getToColor(mirror(center + (uv - center) / (1.0 + 0.14 * u * u * (1.0 - 2.4 * t))));
    float s = SO * color3.a * clamp((r - h) / SW, 0.0, 1.0) * (1.0 - smoothstep(0.0, SW, h - x));
    float4 q = float4(b.rgb * b.a * (1.0 - s), b.a * (1.0 - s) + s);
    p = lerp(p, q, (float4)(1.0 - smoothstep(h - AA, h + AA, x)));
    return p.a > 0.0 ? float4(p.rgb / p.a, p.a) : ((float4)(0.0));
}
