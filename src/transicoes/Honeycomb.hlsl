// Honeycomb, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float size = 6.0;
static const float2 center = float2(0.5, 0.5);
float hexDist(float2 p)
{
    p = abs(p);
    return max(p.x, dot(p, float2(0.5, 0.8660254)));
}
float2x2 rotation(float a)
{
    return float2x2(cos(a), sin(a), -sin(a), cos(a));
}
float hexMask(float2 local, float s, float a, float e)
{
    float r = (0.52 + e) * s;
    return 1.0 - smoothstep(r - e, r, hexDist(mul(local, rotation(-a))));
}
float2 hexUv(float2 uv, float2 local, float2 cellToUv, float s, float a)
{
    return uv + cellToUv * (mul(local, rotation(-a)) / max(s, 0.001) - local);
}
float4 transition(float2 uv)
{
    float2 toCells = float2(ratio, 1.0) * size / min(ratio, 1.0);
    float2 p = (uv - center) * toCells;
    const float2 grid = float2(1.0, 1.7320508);
    float2 a = (floor(p / grid) + 0.5) * grid;
    float2 b = (floor((p - 0.5 * grid) / grid) + 1.0) * grid;
    float2 cell = dot(p - a, p - a) < dot(p - b, p - b) ? a : b;
    float2 local = p - cell;
    float d = min(length(cell / toCells * float2(ratio, 1.0)) / length(max(center, 1.0 - center) * float2(ratio, 1.0)), 1.0);
    float t = clamp((progress - 0.6 * d) / 0.4, 0.0, 1.0);
    float s = 1.0 - smoothstep(0.1, 1.0, t);
    float turn = 1.8 * t * (2.0 - t);
    float4 fromTile = getFromColor(hexUv(uv, local, 1.0 / toCells, s, turn));
    fromTile.rgb *= 1.0 - 0.3 * t;
    float4 below = getToColor(uv);
    below.rgb *= 1.0 - 0.5 * hexMask(local - float2(0.06, -0.08) * s, s, turn, 0.2);
    return lerp(below, fromTile, (float4)(hexMask(local, s, turn, 0.03)));
}
