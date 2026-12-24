// FadeGrayscale, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float intensity = 0.3;
float3 grayscale(float3 color)
{
    return ((float3)(0.2126 * color.r + 0.7152 * color.g + 0.0722 * color.b));
}
float4 transition(float2 uv)
{
    float4 fc = getFromColor(uv);
    float4 tc = getToColor(uv);
    return lerp(lerp(float4(grayscale(fc.rgb), fc.a), fc, (float4)(smoothstep(1.0 - intensity, 0.0, progress))), lerp(float4(grayscale(tc.rgb), tc.a), tc, (float4)(smoothstep(intensity, 1.0, progress))), (float4)(progress));
}
