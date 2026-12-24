// WindowSlices, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float count = 10.0;
static const float smoothness = 0.5;
float4 transition(float2 p)
{
    float pr = smoothstep(-smoothness, 0.0, p.x - progress * (1.0 + smoothness));
    float s = step(pr, frac(count * p.x));
    return lerp(getFromColor(p), getToColor(p), (float4)(s));
}
