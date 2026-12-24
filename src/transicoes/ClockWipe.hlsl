// ClockWipe, de Fernando Kuteken. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float startingAngle = 90.0;
static const float2 center = float2(0.5, 0.5);
float4 transition(float2 uv)
{
    float offset = startingAngle * 3.141592653589 / 180.0;
    float angle = atan2(uv.y - center.y, uv.x - center.x) + offset;
    float normalizedAngle = (angle + 3.141592653589) / (2.0 * 3.141592653589);
    normalizedAngle = normalizedAngle - floor(normalizedAngle);
    return lerp(getFromColor(uv), getToColor(uv), (float4)(step(normalizedAngle, progress)));
}
