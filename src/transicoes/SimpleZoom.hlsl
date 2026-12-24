// SimpleZoom, de 0gust1. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float zoom_quickness = 0.8;
static const float2 center = float2(0.5, 0.5);
float2 zoom(float2 uv, float amount)
{
    return center + ((uv - center) * (1.0 - amount));
}
float4 transition(float2 uv)
{
    float nQuick = clamp(zoom_quickness, 0.2, 1.0);
    return lerp(getFromColor(zoom(uv, smoothstep(0.0, nQuick, progress))), getToColor(uv), (float4)(smoothstep(nQuick - 0.2, 1.0, progress)));
}
