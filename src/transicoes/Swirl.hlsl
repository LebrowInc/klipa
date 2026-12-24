// Swirl, de Sergey Kosarevsky. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float strength = 1.0;
static const float radius = 0.9;
static const float2 center = float2(0.5, 0.5);
static const float PI = 3.141592653589793;
static const float TAU = 6.283185307179586;
static const float ZOOM = 0.12;
static const float BLUR = 0.05;
static const int TAPS = 12;
float2 mirrored(float2 v)
{
    float2 m = gmod(v, (float2)(2.0));
    return lerp(m, 2.0 - m, step((float2)(1.0), m));
}
float4 transition(float2 uv)
{
    float s = sin(PI * progress);
    float amount = s * s;
    float speed = PI * sin(TAU * progress);
    float reveal = smoothstep(0.3, 0.7, progress);
    float2 aspect = float2(ratio, 1.0);
    float2 d = (uv - center) * aspect;
    float x = clamp(length(d) / max(radius, 1e-3), 0.0, 1.0);
    float falloff = (1.0 - x) * (1.0 - x);
    float twist = strength * TAU * falloff;
    float angle = twist * amount;
    float spread = clamp(twist * speed * BLUR, -1.2, 1.2);
    d *= 1.0 - ZOOM * amount * falloff;
    float4 col = ((float4)(0.0));
    float total = 0.0;
    for (int i = 0; i < TAPS; i++)
    {
        float k = ((float)(i)) / ((float)(TAPS - 1)) - 0.5;
        float w = 1.0 - abs(k);
        float a = angle + spread * k;
        float c_ = cos(a);
        float sn = sin(a);
        float2 q = mirrored(center + float2(c_ * d.x - sn * d.y, sn * d.x + c_ * d.y) / aspect);
        col += lerp(getFromColor(q), getToColor(q), (float4)(reveal)) * w;
        total += w;
    }
    return col / total;
}
