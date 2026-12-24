// EyeBlink, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float blur = 0.5;
static const float softness = 0.12;
static const int blinks = 1;
static const float4 color = float4(0.03, 0.02, 0.02, 1.0);
static const int TAPS = 16;
static const float CURVE = 0.25;
static const float MEET = 0.44;
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float lidBlink(float t, float c_, float wc, float wo, float hold)
{
    return 1.0 - smoothstep(hold, t < c_ ? wc : wo, abs(t - c_));
}
float4 image(float2 uv, bool incoming)
{
    float4 c_ = incoming ? getToColor(uv) : getFromColor(uv);
    return float4(c_.rgb * c_.a, c_.a);
}
float4 transition(float2 uv)
{
    bool two = blinks > 1;
    float cut = two ? 0.3 : 0.42;
    float closed = two ? max(lidBlink(progress, cut, 0.26, 0.26, 0.015), lidBlink(progress, 0.7, 0.14, 0.24, 0.01)) : lidBlink(progress, cut, 0.36, 0.5, 0.02);
    bool incoming = progress >= cut;
    float soft = clamp(softness, 0.001, 0.3);
    float x = 2.0 * uv.x - 1.0;
    float rim = (1.0 - closed) * (1.31 + CURVE) - CURVE * x * x;
    float y = uv.y - MEET;
    float d = rim - max(y / (1.0 - MEET), -y / MEET);
    float s = 1.0 - smoothstep(0.0, soft, d);
    float lid = s * s;
    if (lid >= 1.0)
    {
        return color;
    }
    float f = progress < cut ? progress / cut : (1.0 - progress) / (1.0 - cut);
    f = clamp(f, 0.0, 1.0);
    f = max(f * (2.0 - f), closed) * blur;
    float4 c_ = (float4)0;
    if (f <= 0.0)
    {
        c_ = incoming ? getToColor(uv) : getFromColor(uv);
    }
    else
    {
        float r = 0.025 * f;
        c_ = ((float4)(0.0));
        for (int i = 0; i < TAPS; i++)
        {
            float k = ((float)(i)) + 0.5;
            float a = 2.39996 * k;
            float2 o = sqrt(k / ((float)(TAPS))) * float2(cos(a), sin(a)) * r;
            c_ += image(mirror(uv + o * float2(1.0 / ratio, 1.0)), incoming);
        }
        c_ /= ((float)(TAPS));
        c_ = c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
        c_.rgb *= 1.0 - 0.35 * f;
    }
    return lerp(c_, color, (float4)(lid));
}
