// HorizontalOpen, de martiniti. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
float4 transition(float2 uv)
{
    float regress = 1.0 - progress;
    float s = 2.0 - abs((uv.y - 0.5) / (regress - 1.0)) - 2.0 * regress;
    return lerp(getFromColor(uv), getToColor(uv), (float4)(smoothstep(0.0, 0.5, s)));
}
