// ColorPanelWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(1.0, 0.0);
static const int panels = 3;
#define color1 float4(c[3].rgb, 1)
#define color2 float4(c[3].rgb * 0.45, 1)
#define color3 float4(c[3].rgb * 0.12, 1)
static const float stagger = 0.35;
static const float skew = 0.25;
static const float cut = 0.46;
static const float hold = 0.01;
static const float aa = 0.0015;
float ease(float t)
{
    float s = clamp(t, 0.0, 1.0);
    float u = 1.0 - s * s * (3.0 - 2.0 * s);
    return 1.0 - u * u * u;
}
float cover(float x, float back, float front)
{
    return smoothstep(back - aa, back + aa, x) * (1.0 - smoothstep(front - aa, front + aa, x));
}
float4 transition(float2 uv)
{
    float2 dir = length(direction) > 0.0 ? normalize(direction) : float2(1.0, 0.0);
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float k = clamp(skew, -1.0, 1.0);
    float2 a = (dir + k * float2(-dir.y, dir.x)) / sqrt(1.0 + k * k);
    float x = dot(p, a);
    float e = 0.5 * (abs(a.x) * ratio + abs(a.y));
    float start = -e - 2.0 * aa;
    float span = 2.0 * (e + 2.0 * aa);
    int n = panels < 1 ? 1 : panels > 3 ? 3 : panels;
    float m = ((float)(n - 1));
    float st = clamp(stagger, 0.0, 1.0);
    float2 d = float2(cut - hold, 1.0 - cut - hold) / (1.0 + m * st);
    float front0 = start + span * ease(progress / d.x);
    float back0 = start + span * ease((progress - 1.0 + d.y) / d.y);
    float4 c_ = lerp(getToColor(uv), getFromColor(uv), (float4)(step(0.5 * (front0 + back0), x)));
    c_ = lerp(c_, color1, (float4)(cover(x, back0, front0)));
    for (int i = 1; i < 3; i++)
    {
        if (i < n)
        {
            float2 t = ((float)(i)) * st * d;
            float front = start + span * ease((progress - t.x) / d.x);
            float back = start + span * ease((progress - 1.0 + d.y + t.y) / d.y);
            c_ = lerp(c_, i == 1 ? color2 : color3, (float4)(cover(x, back, front)));
        }
    }
    return c_.a > 0.0 ? c_ : ((float4)(0.0));
}
