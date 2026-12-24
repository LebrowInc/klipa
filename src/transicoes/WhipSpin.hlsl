// WhipSpin, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float turns = 1.0;
static const float blur = 0.5;
static const float chroma = 0.6;
static const float zoom = 0.25;
static const float2 center = float2(0.5, 0.5);
static const float PI = 3.141592653589793;
static const int SAMPLES = 24;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float2 mirror(float2 v)
{
    float2 m = gmod(v, (float2)(2.0));
    return lerp(m, 2.0 - m, step((float2)(1.0), m));
}
float rollAngle(float t)
{
    float halfTurn = PI * turns;
    if (t < 0.5)
    {
        float x = 2.0 * t;
        return halfTurn * x * x * x;
    }
    float x = 2.0 - 2.0 * t;
    return -halfTurn * x * x * x;
}
float4 transition(float2 uv)
{
    float p = progress;
    float h = 1.0 - abs(2.0 * p - 1.0);
    float shutter = blur * 0.1 * h;
    float scale = 1.0 + zoom * h * h * h;
    float2 q = (uv - center) * float2(ratio, 1.0);
    float jitter = hash(uv * float2(ratio, 1.0) * 731.0);
    float3 color = ((float3)(0.0));
    float3 weight = ((float3)(0.0));
    float alpha = 0.0;
    for (int i = 0; i < SAMPLES; i++)
    {
        float s = (((float)(i)) + jitter) / ((float)(SAMPLES)) - 0.5;
        float t = clamp(p + s * shutter, 0.0, 1.0);
        float a = rollAngle(t);
        float c_ = cos(a), sn = sin(a);
        float2 r = float2(c_ * q.x + sn * q.y, -sn * q.x + c_ * q.y) / scale;
        float2 suv = mirror(r / float2(ratio, 1.0) + center);
        float4 col = t < 0.5 ? getFromColor(suv) : getToColor(suv);
        float3 w = max(float3(1.0 - 4.0 * chroma * s, 1.0, 1.0 + 4.0 * chroma * s), (float3)(0.0));
        color += col.rgb * col.a * w;
        weight += col.a * w;
        alpha += col.a;
    }
    return float4(color / max(weight, ((float3)(1e-5))), alpha / ((float)(SAMPLES)));
}
