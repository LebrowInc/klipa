// Pixelize, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int2 squaresMin = int2(20, 20);
static const int steps = 50;
float4 transition(float2 uv)
{
    float d = min(progress, 1.0 - progress);
    float dist = steps > 0 ? ceil(d * ((float)(steps))) / ((float)(steps)) : d;
    float2 squareSize = 2.0 * dist / ((float2)(squaresMin));
    float2 p = dist > 0.0 ? (floor(uv / squareSize) + 0.5) * squareSize : uv;
    return lerp(getFromColor(p), getToColor(p), (float4)(progress));
}
