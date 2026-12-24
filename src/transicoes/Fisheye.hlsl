// Fisheye, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float strength = 0.8;
float4 transition(float2 uv)
{
    float h = smoothstep(0.0, 1.0, 1.0 - abs(2.0 * progress - 1.0));
    float k = 1.0 - pow(max(1.0 - strength, 0.01), h);
    float2 aspect = float2(ratio, 1.0);
    float2 c_ = (uv - 0.5) * aspect;
    float r = length(c_) / length(0.5 * aspect);
    float2 q = 0.5 + (uv - 0.5) * (1.0 - k + k * r * r);
    return lerp(getFromColor(q), getToColor(q), (float4)(smoothstep(0.38, 0.62, progress)));
}
