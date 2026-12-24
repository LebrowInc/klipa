// LightWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(1.0, -0.35);
static const float width = 0.04;
static const float intensity = 1.2;
#define color c[3].rgb
static const int TAPS = 12;
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float ease(float t)
{
    return 0.5 * (t + t * t * (3.0 - 2.0 * t));
}
float4 frame(float2 st, float m)
{
    return lerp(getFromColor(st), getToColor(st), (float4)(m));
}
float3 highlight(float4 c_)
{
    float lum = dot(c_.rgb, float3(0.2126, 0.7152, 0.0722));
    return c_.rgb * c_.a * smoothstep(0.45, 1.0, lum);
}
float4 transition(float2 uv)
{
    float2 dir = length(direction) > 0.0 ? normalize(direction) : float2(1.0, 0.0);
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float e = 0.5 * (abs(dir.x) * ratio + abs(dir.y));
    float w = max(width, 0.001);
    float s = 0.35 * w;
    float margin = s + 2.0 * w;
    float pos = -e - margin + 2.0 * (e + margin) * ease(progress);
    float d = dot(p, dir) - pos;
    float m = 1.0 - smoothstep(-s, s, d);
    float env = smoothstep(0.0, 0.2, progress) * (1.0 - smoothstep(0.8, 1.0, progress));
    float core = exp(-d * d / (w * w));
    float g = (d + 2.2 * w) / (0.3 * w);
    float glint = 0.45 * exp(-g * g);
    float halo = 0.35 * exp(-abs(d) / (5.0 * w));
    float band = (core + glint + halo) * env * intensity;
    float glow = (core + glint) * env * intensity;
    float4 c_ = frame(uv, m);
    float3 bloom = ((float3)(0.0));
    float spread = min(3.0 * w, 0.12);
    for (int i = 0; i < TAPS; i++)
    {
        float t = (((float)(i)) + 0.5) / ((float)(TAPS)) * 2.0 - 1.0;
        float2 st = mirror((p + dir * (t * spread)) / float2(ratio, 1.0) + 0.5);
        float dq = dot((st - 0.5) * float2(ratio, 1.0), dir) - pos;
        bloom += (1.0 - abs(t)) * highlight(frame(st, 1.0 - smoothstep(-s, s, dq)));
    }
    bloom /= 0.5 * ((float)(TAPS));
    float3 hue = lerp(color, ((float3)(1.0)), (float3)(core * core));
    float lum = dot(c_.rgb, float3(0.2126, 0.7152, 0.0722));
    float3 light = hue * band * (0.3 + 0.9 * lum) + hue * bloom * glow * 4.0 + hue * core * env * intensity * 1.6;
    float3 rgb = 1.0 - (1.0 - c_.rgb) * exp(-light);
    return float4(rgb, c_.a);
}
