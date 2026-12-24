// TvRoll, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int rolls = 3;
static const float barHeight = 0.12;
static const float4 barColor = float4(0.0, 0.0, 0.0, 1.0);
float4 picture(float2 uv, float y, float m)
{
    float period = 1.0 + barHeight;
    y = gmod(y, period);
    if (y > 1.0)
    {
        return barColor;
    }
    float2 q = float2(uv.x, y);
    return lerp(getFromColor(q), getToColor(q), (float4)(m));
}
float4 transition(float2 uv)
{
    float period = 1.0 + barHeight;
    float s = progress * progress * (3.0 - 2.0 * progress);
    float offset = period * frac(((float)(rolls)) * s);
    float speed = 4.0 * progress * (1.0 - progress);
    float m = smoothstep(0.42, 0.58, progress);
    float2 p = uv + float2(0.004 * speed * sin(uv.y * 9.0 + progress * 30.0), 0.0);
    float4 c_ = ((float4)(0.0));
    for (int i = 0; i < 5; i++)
    {
        c_ += picture(p, p.y + offset - 0.0015 * ((float)(rolls)) * speed * ((float)(i)), m);
    }
    c_ /= 5.0;
    float scan = 0.5 + 0.5 * sin(uv.y * 400.0);
    float flicker = 0.08 * (0.5 + 0.5 * sin(progress * 97.0));
    c_.rgb *= 1.0 - speed * (0.08 * scan + flicker);
    return c_;
}
