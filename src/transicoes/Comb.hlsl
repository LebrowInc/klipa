// Comb, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int strips = 10;
static const bool vertical = false;
float4 transition(float2 uv)
{
    float a = vertical ? uv.y : uv.x;
    float b = vertical ? uv.x : uv.y;
    float dir = gmod(floor(b * ((float)(strips))), 2.0) < 0.5 ? 1.0 : -1.0;
    float t = lerp(progress, progress * progress * (3.0 - 2.0 * progress), 0.6);
    float fa = a - dir * t;
    if (fa >= 0.0 && fa <= 1.0)
    {
        return getFromColor(vertical ? float2(b, fa) : float2(fa, b));
    }
    float ta = fa + dir;
    return getToColor(vertical ? float2(b, ta) : float2(ta, b));
}
