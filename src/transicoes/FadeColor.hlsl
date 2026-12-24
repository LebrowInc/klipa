// FadeColor, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
#define color float4(c[3].rgb, 1)
static const float colorPhase = 0.4;
float4 transition(float2 uv)
{
    return lerp(lerp(color, getFromColor(uv), (float4)(smoothstep(1.0 - colorPhase, 0.0, progress))), lerp(color, getToColor(uv), (float4)(smoothstep(colorPhase, 1.0, progress))), (float4)(progress));
}
