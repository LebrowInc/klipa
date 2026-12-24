// SpeedLines, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.5);
static const float4 lineColor = float4(1.0, 1.0, 1.0, 1.0);
static const float density = 110.0;
static const float focus = 0.35;
static const float zoom = 0.12;
static const float PI = 3.141592653589793;
static const float AA = 0.0012;
float hash12(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float reachOf(float h)
{
    float d = 0.05 * h;
    float a = 1.0 - clamp((progress - d) / 0.4, 0.0, 1.0);
    float b = clamp((progress - 0.5 - d) / 0.4, 0.0, 1.0);
    return (1.0 - a * a * a) * (1.0 - b * b * b);
}
float layer(float a, float e, float r, float n, float seed, float E)
{
    float cell = gmod(floor(a * n), n);
    float h1 = hash12(float2(cell, seed));
    float h2 = hash12(float2(cell, seed + 7.0));
    float h3 = hash12(float2(cell, seed + 13.0));
    float on = step(0.22, h1);
    float h4 = hash12(float2(cell, seed + 50.0 + floor(progress * 12.0)));
    float len = 1.0 - 0.85 * h2 * h2 - 0.15 * h4;
    float tipPeak = E * (1.0 - (1.0 - focus) * (0.55 + 0.45 * len));
    float tip = lerp(E + 0.05, tipPeak, reachOf(h3));
    float t = clamp((e - tip) / max(E * (0.2 + 0.5 * h2), 1e-4), 0.0, 1.0);
    float cellWidth = 2.0 * PI * r / n;
    float offset = 0.3 + 0.4 * h3;
    float width = min(cellWidth * (0.06 + 0.22 * h1) * sqrt(t), (0.5 - abs(offset - 0.5)) * cellWidth - AA);
    float across = abs(frac(a * n) - offset) * cellWidth;
    return on * (1.0 - smoothstep(width - AA, width + AA, across)) * step(tip, e);
}
float4 transition(float2 uv)
{
    float p = progress;
    float2 asp = float2(ratio, 1.0);
    float2 d = (uv - center) * asp;
    float r = length(d);
    float a = atan2(d.y, d.x + 1e-6) / (2.0 * PI) + 0.5;
    float e = length((uv - center) * 2.0);
    float2 w = uv - center;
    float2 room = float2(w.x > 0.0 ? 1.0 - center.x : center.x, w.y > 0.0 ? 1.0 - center.y : center.y);
    float2 exits = room / max(abs(w), ((float2)(1e-6)));
    float E = e * min(exits.x, exits.y);
    float k = p < 0.5 ? smoothstep(0.0, 0.5, p) : 1.0 - smoothstep(0.5, 1.0, p);
    float s = 1.0 - zoom * k * k;
    float2 q = center + (uv - center) * s;
    float4 c_ = p < 0.5 ? getFromColor(q) : getToColor(q);
    float n = max(floor(density), 2.0);
    float l = layer(a, e, r, n, 1.0, E);
    l = max(l, layer(frac(a + 0.5 / n), e, r, n, 31.0, E));
    l *= lineColor.a;
    float4 pc = float4(c_.rgb * c_.a, c_.a);
    pc = pc * (1.0 - l) + float4(lineColor.rgb, 1.0) * l;
    return pc.a > 0.0 ? float4(pc.rgb / pc.a, pc.a) : ((float4)(0.0));
}
