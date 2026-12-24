// CircleIris, de Fernando Kuteken. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.5);
static const float4 backColor = float4(0.1, 0.1, 0.1, 1.0);
float4 transition(float2 uv)
{
    float distance_ = length(uv - center);
    float radius = sqrt(8.0) * abs(progress - 0.5);
    if (distance_ > radius)
    {
        return backColor;
    }
    else
    {
        if (progress < 0.5)
        {
            return getFromColor(uv);
        }
        else
        {
            return getToColor(uv);
        }
    }
}
