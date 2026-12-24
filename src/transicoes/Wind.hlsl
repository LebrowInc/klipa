// Wind, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float size = 0.2;
static const bool reversed = false;
float rand(float2 co)
{
    return frac(sin(dot(co.xy, float2(12.9898, 78.233))) * 43758.5453);
}
float4 transition(float2 uv)
{
    float x = reversed ? 1.0 - uv.x : uv.x;
    float r = rand(float2(0, uv.y));
    float m = smoothstep(0.0, -size, x * (1.0 - size) + size * r - (progress * (1.0 + size)));
    return lerp(getFromColor(uv), getToColor(uv), (float4)(m));
}
