// DirectionalWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(1.0, -1.0);
static const float smoothness = 0.5;
static const float2 center = float2(0.5, 0.5);
float4 transition(float2 uv)
{
    float2 v = normalize(direction);
    v /= abs(v.x) + abs(v.y);
    float d = v.x * center.x + v.y * center.y;
    float m = (1.0 - step(progress, 0.0)) * (1.0 - smoothstep(-smoothness, 0.0, v.x * uv.x + v.y * uv.y - (d - 0.5 + progress * (1.0 + smoothness))));
    return lerp(getFromColor(uv), getToColor(uv), (float4)(m));
}
