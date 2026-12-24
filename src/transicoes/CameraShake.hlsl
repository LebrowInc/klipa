// CameraShake, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float strength = 0.5;
static const float jolts = 12.0;
static const float blur = 0.5;
static const float split = 0.5;
static const int TAPS = 10;
float hash12(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float3 jolt(float k)
{
    float a = 2.4 * k + 1.2 * hash12(float2(k, 11.0));
    float m = 0.55 + 0.45 * hash12(float2(k, 23.0));
    return float3(m * cos(a), m * sin(a), 2.0 * hash12(float2(k, 37.0)) - 1.0);
}
float envelope(float t)
{
    float h = clamp(1.6 * (1.0 - abs(2.0 * t - 1.0)), 0.0, 1.0);
    return h * h * (3.0 - 2.0 * h);
}
float4 shot(float2 uv, float t, bool incoming)
{
    float env = envelope(t);
    float s = (t - 0.5) * jolts;
    float k = floor(s);
    float g = 1.0 - (s - k);
    float e = 1.0 - g * g * g;
    float3 j = lerp(jolt(k), jolt(k + 1.0), (float3)(e)) * env;
    float omax = 0.14 * strength * env;
    float rmax = 0.07 * strength * env;
    float2 off = j.xy * omax;
    float roll = j.z * rmax;
    float zoom = (cos(rmax) + sin(rmax) * max(ratio, 1.0 / ratio)) / (1.0 - 2.0 * omax);
    float2 q = (uv - 0.5) * float2(ratio, 1.0);
    q = mul(q, float2x2(cos(roll), sin(roll), -sin(roll), cos(roll))) / zoom;
    float2 p = mirror(q / float2(ratio, 1.0) + 0.5 + off);
    float4 c_ = incoming ? getToColor(p) : getFromColor(p);
    return float4(c_.rgb * c_.a, c_.a);
}
float4 transition(float2 uv)
{
    float open = envelope(progress);
    float shutter = 0.8 * blur / jolts * open;
    float lag = 0.2 * split / jolts * open;
    float2 sumR = ((float2)(0.0));
    float2 sumG = ((float2)(0.0));
    float2 sumB = ((float2)(0.0));
    float wsum = 0.0;
    for (int i = 0; i < TAPS; i++)
    {
        float u = (((float)(i)) + 0.5) / ((float)(TAPS)) - 0.5;
        float t = progress + u * shutter;
        float w = 1.0 - 1.4 * abs(u);
        bool incoming = t >= 0.5;
        float4 r = shot(uv, t + lag, incoming);
        float4 c_ = shot(uv, t, incoming);
        float4 b = shot(uv, t - lag, incoming);
        sumR += w * r.ra;
        sumG += w * c_.ga;
        sumB += w * b.ba;
        wsum += w;
    }
    float alpha = (sumR.y + sumG.y + sumB.y) / (3.0 * wsum);
    if (alpha <= 0.0)
    {
        return ((float4)(0.0));
    }
    float3 color = float3(sumR.x / max(sumR.y, 1e-5), sumG.x / max(sumG.y, 1e-5), sumB.x / max(sumB.y, 1e-5));
    return float4(color, alpha);
}
