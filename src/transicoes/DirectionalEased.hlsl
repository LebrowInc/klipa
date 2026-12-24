// DirectionalEased, de Max Plotnikov. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(0.0, 1.0);
float4 transition(float2 uv)
{
    float easing = sqrt((2.0 - progress) * progress);
    float2 p = uv + easing * ((float2)sign(direction));
    float2 f = frac(p);
    return lerp(getToColor(f), getFromColor(f), (float4)(step(0.0, p.y) * step(p.y, 1.0) * step(0.0, p.x) * step(p.x, 1.0)));
}
