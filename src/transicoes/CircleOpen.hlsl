// CircleOpen, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float smoothness = 0.3;
static const bool opening = true;
static const float2 center = float2(0.5, 0.5);
float4 transition(float2 uv)
{
    float x = opening ? progress : 1.0 - progress;
    float d = distance(center, uv) / length(max(center, 1.0 - center));
    float m = smoothstep(-smoothness, 0.0, d - x * (1.0 + smoothness));
    return lerp(getFromColor(uv), getToColor(uv), (float4)(opening ? 1.0 - m : m));
}
