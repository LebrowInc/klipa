// PopIn, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.5);
static const float bounce = 1.0;
static const float corner = 0.12;
static const float shadow = 0.5;
static const float PI = 3.141592653589793;
float roundedBox(float2 p, float2 b, float r)
{
    float2 q = abs(p) - b + r;
    return length(max(q, (float2)(0.0))) + min(max(q.x, q.y), 0.0) - r;
}
float4 transition(float2 uv)
{
    float t = progress;
    float easeOut = 1.0 - (1.0 - t) * (1.0 - t) * (1.0 - t);
    float spring = 1.0 - exp(-1.5 * t) * cos(2.5 * PI * t) * (1.0 - t);
    float s = lerp(easeOut, spring, bounce);
    float2 asp = float2(ratio, 1.0);
    float side = min(ratio, 1.0);
    float2 cardCenter = center + (0.5 - center) * s;
    float2 halfSize = 0.5 * s * asp;
    float r = corner * s * side * (1.0 - t);
    float aa = 0.002;
    float d = roundedBox((uv - cardCenter) * asp, halfSize, r) - aa;
    float cover = clamp(0.5 - d / aa, 0.0, 1.0) * smoothstep(0.0, 0.08, t);
    float k = min(s, 1.0) * side;
    float blur = 0.05 * k + 1e-4;
    float2 offset = float2(0.0, -0.03 * k);
    float ds = roundedBox((uv - cardCenter - offset) * asp, halfSize, r);
    float shade = shadow * (1.0 - smoothstep(-blur, blur, ds)) * smoothstep(0.0, 0.15, t);
    float4 a = getFromColor(uv);
    a.rgb *= 1.0 - shade;
    float4 b = getToColor(clamp((uv - center) / max(s, 1e-4) + center, (float2)(0.0), (float2)(1.0)));
    float4 c_ = lerp(float4(a.rgb * a.a, a.a), float4(b.rgb * b.a, b.a), (float4)(cover));
    return c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
}
