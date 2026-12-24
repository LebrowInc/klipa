// EchoSlide, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(1.0, 0.0);
static const int echoes = 4;
static const float trail = 0.25;
static const float decay = 0.5;
static const float EDGE = 0.002;
static const int MAX_ECHOES = 7;
float easeInOut(float t)
{
    return t * t * (3.0 - 2.0 * t);
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float past(float s, float x)
{
    return x <= 0.0 ? 1.0 : x >= 1.0 ? 0.0 : clamp((s - x) / EDGE + 0.5, 0.0, 1.0);
}
float edgeAt(float t)
{
    return easeInOut(clamp(t, 0.0, 1.0));
}
float4 echoStep(float2 uv, float s, float2 shift, float j, float t0_, float lag, float n)
{
    float e0 = edgeAt(t0_ + j * lag);
    float e1 = edgeAt(t0_ + (j + 1.0) * lag);
    float4 a = getFromColor(mirror(uv - shift * e0));
    float4 b = getToColor(mirror(uv - shift * (e1 - 1.0)));
    float4 c_ = lerp(b, a, (float4)(pow((j + 0.5) / n, 0.5 + 2.0 * clamp(decay, 0.0, 1.0))));
    c_.rgb *= 1.0 - 0.25 * exp(-max(e1 - s, 0.0) / 0.02) * min((e1 - e0) / 0.02, 1.0);
    return c_;
}
float4 transition(float2 uv)
{
    float dl = length(direction);
    float2 d = dl > 1e-6 ? direction / dl : float2(1.0, 0.0);
    float ext = abs(d.x) + abs(d.y);
    float2 shift = d * ext;
    float s = 0.5 + dot(uv - 0.5, d) / ext;
    float n = clamp(((float)(echoes)), 1.0, ((float)(MAX_ECHOES)));
    float tr = clamp(trail, 0.05, 0.6);
    float lag = tr / n;
    float t0_ = progress >= 1.0 ? 1.0 : progress * (1.0 + tr) - tr;
    float eIn = edgeAt(t0_);
    float eOut = edgeAt(t0_ + tr);
    float wIn = 1.0 - past(s, eIn);
    float wOut = past(s, eOut);
    float wGap = max(1.0 - wIn - wOut, 0.0);
    float4 c_ = ((float4)(0.0));
    if (wGap > 0.0)
    {
        float jf = 0.0;
        for (int k = 1; k < MAX_ECHOES; k++)
        {
            float m = ((float)(k));
            if (m >= n)
            {
                break;
            }
            jf += past(s, edgeAt(t0_ + m * lag));
        }
        float j = floor(jf);
        c_ = echoStep(uv, s, shift, j, t0_, lag, n);
        if (jf > j)
        {
            c_ = lerp(c_, echoStep(uv, s, shift, j + 1.0, t0_, lag, n), (float4)(jf - j));
        }
        c_ *= wGap;
    }
    if (wIn > 0.0)
    {
        c_ += wIn * getToColor(mirror(uv - shift * (eIn - 1.0)));
    }
    if (wOut > 0.0)
    {
        c_ += wOut * getFromColor(mirror(uv - shift * eOut));
    }
    return c_;
}
