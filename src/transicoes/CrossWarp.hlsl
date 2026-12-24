// CrossWarp, de Eke Péter <peterekepeter@gmail.com>. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
float4 transition(float2 p)
{
    float x = progress;
    x = smoothstep(0.0, 1.0, (x * 2.0 + p.x - 1.0));
    return lerp(getFromColor((p - 0.5) * (1.0 - x) + 0.5), getToColor((p - 0.5) * x + 0.5), (float4)(x));
}
