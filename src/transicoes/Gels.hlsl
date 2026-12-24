// Gels, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float density = 0.85;
static const float width = 0.5;
static const float4 color1 = float4(1.0, 0.25, 0.5, 1.0);
static const float4 color2 = float4(0.2, 0.8, 1.0, 1.0);
static const float4 color3 = float4(1.0, 0.85, 0.2, 1.0);
static const float4 color4 = float4(0.55, 0.45, 1.0, 1.0);
static const float4 color5 = float4(1.0, 0.55, 0.25, 1.0);
static const int SHEETS = 5;
static const float SOFT = 0.0035;
float4 gel(int i)
{
    return i == 0 ? color1 : i == 1 ? color2 : i == 2 ? color3 : i == 3 ? color4 : color5;
}
float4 transition(float2 uv)
{
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float drain = 1.0 - smoothstep(0.75, 1.0, progress);
    float swap = 0.0;
    float3 tint = ((float3)(1.0));
    float shade = 0.0;
    for (int i = 0; i < SHEETS; i++)
    {
        float k = ((float)(i));
        float t = clamp((progress - 0.09 * k) / 0.64, 0.0, 1.0);
        float e = lerp(t, t * t * (3.0 - 2.0 * t), 0.6);
        float angle = 2.4 * k + 0.5 + 0.55 * (1.0 - e);
        float2 n = float2(cos(angle), sin(angle));
        float span = abs(n.x) * ratio + abs(n.y);
        float sheet = width * span / (abs(n.x) * 16.0 / 9.0 + abs(n.y));
        float reach = 0.5 * span + 0.02;
        float d = dot(p, n) - lerp(-reach, reach, e);
        float covered = 1.0 - smoothstep(-SOFT, SOFT, d);
        swap = lerp(swap, 1.0 - swap, covered);
        float4 color = gel(i);
        float strength = color.a * drain * smoothstep(0.0, 0.12, t);
        float band = covered * smoothstep(-SOFT, SOFT, d + sheet);
        tint *= lerp(((float3)(1.0)), color.rgb, (float3)(band * density * strength));
        shade += (1.0 - covered) * exp(-max(d, 0.0) * 40.0) * strength;
    }
    float4 c_ = lerp(getFromColor(uv), getToColor(uv), (float4)(swap));
    float cut = 1.0 - min(tint.r, min(tint.g, tint.b));
    c_.rgb = c_.rgb * tint * (1.0 + 0.7 * cut) + 0.16 * tint * cut;
    c_.rgb *= 1.0 - 0.18 * min(shade, 1.0);
    return float4(min(c_.rgb, (float3)(1.0)), c_.a);
}
