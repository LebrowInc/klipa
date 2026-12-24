// CrossZoom, de rectalogic. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float strength = 0.4;
static const float PI = 3.141592653589793;
float Linear_ease(float begin, float change, float duration, float time)
{
    return change * time / duration + begin;
}
float Exponential_easeInOut(float begin, float change, float duration, float time)
{
    if (time == 0.0)
    {
        return begin;
    }
    else
    {
        if (time == duration)
        {
            return begin + change;
        }
    }
    time = time / (duration / 2.0);
    if (time < 1.0)
    {
        return change / 2.0 * pow(2.0, 10.0 * (time - 1.0)) + begin;
    }
    return change / 2.0 * (-pow(2.0, -10.0 * (time - 1.0)) + 2.0) + begin;
}
float Sinusoidal_easeInOut(float begin, float change, float duration, float time)
{
    return -change / 2.0 * (cos(PI * time / duration) - 1.0) + begin;
}
float rand(float2 co)
{
    return frac(sin(dot(co.xy, float2(12.9898, 78.233))) * 43758.5453);
}
float4 crossFade(float2 uv, float dissolve)
{
    return lerp(getFromColor(uv), getToColor(uv), (float4)(dissolve));
}
float4 transition(float2 uv)
{
    float2 texCoord = uv.xy / ((float2)(1.0)).xy;
    float2 center = float2(Linear_ease(0.25, 0.5, 1.0, progress), 0.5);
    float dissolve = Exponential_easeInOut(0.0, 1.0, 1.0, progress);
    float strength_l = Sinusoidal_easeInOut(0.0, strength, 0.5, progress);
    float4 color = ((float4)(0.0));
    float total = 0.0;
    float2 toCenter = center - texCoord;
    float offset = rand(uv);
    for (float t = 0.0; t <= 40.0; t++)
    {
        float percent = (t + offset) / 40.0;
        float weight = 4.0 * (percent - percent * percent);
        color += crossFade(texCoord + toCenter * percent * strength_l, dissolve) * weight;
        total += weight;
    }
    return color / total;
}
