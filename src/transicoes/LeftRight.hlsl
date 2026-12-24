// LeftRight, de zhmy. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float4 black = ((float4)(0.0));
static const float2 boundMin = float2(0.0, 0.0);
static const float2 boundMax = float2(1.0, 1.0);
bool inBounds(float2 p)
{
    return all(((boundMin) < (p))) && all(((p) < (boundMax)));
}
float4 transition(float2 uv)
{
    float2 spfr = (float2)0, spto = ((float2)(-1.0));
    float size = lerp(1.0, 3.0, progress * 0.2);
    spto = (uv + float2(-0.5, -0.5)) * float2(size, size) + float2(0.5, 0.5);
    spfr = (uv - float2(1.0 - progress, 0.0));
    if (inBounds(spfr))
    {
        return getToColor(spfr);
    }
    else
    {
        if (inBounds(spto))
        {
            return getFromColor(spto) * (1.0 - progress);
        }
        else
        {
            return black;
        }
    }
}
