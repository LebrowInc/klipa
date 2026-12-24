// PolkaDotsCurtain, de bobylito. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float SQRT_2 = 1.414213562373;
static const float dots = 20.0;
static const float2 center = float2(0.0, 0.0);
float4 transition(float2 uv)
{
    bool nextImage = distance(frac(uv * dots), float2(0.5, 0.5)) < (progress / distance(uv, center));
    return nextImage ? getToColor(uv) : getFromColor(uv);
}
