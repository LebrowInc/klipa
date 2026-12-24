// SplitSlideOutVertical, de OllyOllyOlly. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const bool reverse = false;
static const float2 boundMin = float2(0.0, 0.0);
static const float2 boundMax = float2(1.0, 1.0);
bool inBounds(float2 p)
{
    return all(((boundMin) < (p))) && all(((p) < (boundMax)));
}
float4 transition(float2 uv)
{
    float modifier = (uv.x > 0.5 ? 1.0 : -1.0) * (reverse ? -1.0 : 1.0);
    float2 p = float2(uv.x, uv.y + (progress * modifier));
    return inBounds(p) ? getFromColor(p) : getToColor(uv);
}
