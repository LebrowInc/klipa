// FlashFade, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
#define color c[3].rgb
float4 transition(float2 uv)
{
    return lerp(getFromColor(uv) + float4(progress * color, 0.0), getToColor(uv) + float4((1.0 - progress) * color, 0.0), (float4)(progress));
}
