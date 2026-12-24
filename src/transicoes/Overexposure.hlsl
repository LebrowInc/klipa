// Overexposure, de Ben Zhang. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float strength = 0.6;
static const float PI = 3.141592653589793;
float4 transition(float2 uv)
{
    float4 from = getFromColor(uv);
    float4 to = getToColor(uv);
    float from_m = 1.0 - progress + sin(PI * progress) * strength;
    float to_m = progress + sin(PI * progress) * strength;
    return float4(from.r * from.a * from_m + to.r * to.a * to_m, from.g * from.a * from_m + to.g * to.a * to_m, from.b * from.a * from_m + to.b * to.a * to_m, lerp(from.a, to.a, progress));
}
