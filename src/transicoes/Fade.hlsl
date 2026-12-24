// Fade, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
float4 transition(float2 uv)
{
    return lerp(getFromColor(uv), getToColor(uv), (float4)(progress));
}
