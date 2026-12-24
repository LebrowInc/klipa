// WhipPan, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(-1.0, 0.0);
static const float blur = 0.4;
static const int SAMPLES = 24;
float4 strip(float2 q, float2 d)
{
    float2 qt = q + d;
    if (dot(q - 0.5, -d) < 0.5 * dot(d, d))
    {
        return getFromColor(clamp(q, (float2)(0.0), (float2)(1.0)));
    }
    return getToColor(clamp(qt, (float2)(0.0), (float2)(1.0)));
}
float rand(float2 co)
{
    return frac(sin(dot(co, float2(12.9898, 78.233))) * 43758.5453);
}
float4 transition(float2 uv)
{
    float2 d = ((float2)sign(direction));
    float p = progress;
    float h = 1.0 - abs(2.0 * p - 1.0);
    float e = 0.5 * h * (0.1 + 0.9 * h * h);
    float pos = p < 0.5 ? e : 1.0 - e;
    float len = blur * h * (0.1 + 2.7 * h * h) / 2.8;
    float2 q = uv - d * pos;
    float jitter = rand(uv);
    float3 color = ((float3)(0.0));
    float alpha = 0.0;
    for (int i = 0; i < SAMPLES; i++)
    {
        float t = (((float)(i)) + jitter) / ((float)(SAMPLES)) - 0.5;
        float4 c_ = strip(q + d * t * len, d);
        color += c_.rgb * c_.a;
        alpha += c_.a;
    }
    return float4(color / max(alpha, 1e-5), alpha / ((float)(SAMPLES)));
}
