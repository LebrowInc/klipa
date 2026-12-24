// DiamondWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.5);
static const float smoothness = 0.03;
float4 transition(float2 uv)
{
    float2 d = abs(uv - center) * float2(ratio, 1.0);
    float2 far = max(center, 1.0 - center) * float2(ratio, 1.0);
    float dist = (d.x + d.y) / (far.x + far.y);
    float s = max(smoothness, 0.001);
    float m = smoothstep(0.0, s, progress * (1.0 + s) - dist);
    return lerp(getFromColor(uv), getToColor(uv), (float4)(m));
}
