// GlitchMemories, de Gunnar Roth. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
float4 transition(float2 p)
{
    float2 block = floor(p.xy / ((float2)(16)));
    float2 uv_noise = block / ((float2)(64));
    uv_noise += floor(((float2)(progress)) * float2(1200.0, 3500.0)) / ((float2)(64));
    float2 dist = (frac(uv_noise) - 0.5) * 0.3 * (1.0 - progress) * smoothstep(0.0, 0.05, progress);
    float2 red = p + dist * 0.2;
    float2 green = p + dist * 0.3;
    float2 blue = p + dist * 0.5;
    float4 center = lerp(getFromColor(green), getToColor(green), (float4)(progress));
    return float4(lerp(getFromColor(red), getToColor(red), (float4)(progress)).r, center.g, lerp(getFromColor(blue), getToColor(blue), (float4)(progress)).b, center.a);
}
