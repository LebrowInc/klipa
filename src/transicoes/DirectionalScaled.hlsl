// DirectionalScaled, de Thibaut Foussard. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(0.0, 1.0);
static const float scale = 0.7;
float parabola(float x)
{
    float y = pow(sin(x * acos(-1.0)), 1.0);
    return y;
}
float4 transition(float2 uv)
{
    float easedProgress = pow(sin(progress * acos(-1.0) / 2.0), 3.0);
    float2 p = uv + easedProgress * ((float2)sign(direction));
    float2 f = frac(p);
    float s = 1.0 - (1.0 - (1.0 / scale)) * parabola(progress);
    f = (f - 0.5) * s + 0.5;
    float mixer = step(0.0, p.y) * step(p.y, 1.0) * step(0.0, p.x) * step(p.x, 1.0);
    float4 col = lerp(getToColor(f), getFromColor(f), (float4)(mixer));
    float border = step(0.0, f.x) * step(0.0, (1.0 - f.x)) * step(0.0, f.y) * step(0.0, 1.0 - f.y);
    col *= border;
    return col;
}
