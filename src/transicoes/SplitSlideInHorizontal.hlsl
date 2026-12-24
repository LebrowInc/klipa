// SplitSlideInHorizontal, de OllyOllyOlly. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const bool reverse = false;
static const float2 boundMin = float2(0.0, 0.0);
static const float2 boundMax = float2(1.0, 1.0);
bool inBounds(float2 p)
{
    return all(((boundMin) < (p))) && all(((p) < (boundMax)));
}
float4 transition(float2 uv)
{
    float modifier = reverse ? -1.0 : 1.0;
    float2 toP = (uv.y > 0.5) ? float2((uv.x - (progress * modifier)) + modifier, uv.y) : float2((uv.x + (progress * modifier)) - modifier, uv.y);
    float2 fromP = uv;
    return inBounds(toP) ? getToColor(toP) : getFromColor(fromP);
}
