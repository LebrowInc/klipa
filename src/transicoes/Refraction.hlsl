// Refraction, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float strength = 0.15;
static const float scale = 2.5;
static const float dispersion = 0.5;
static const float brightness = 1.0;
static const int TAPS = 7;
float surface(float2 q, float t)
{
    q += 0.45 * float2(sin(1.3 * q.y + 0.9 * t), sin(1.1 * q.x - 1.2 * t));
    float h = sin(q.x + 0.6 * t) * sin(1.2 * q.y - 0.8 * t);
    h += 0.5 * sin(dot(q, float2(1.6, -1.2)) + 1.4 * t);
    h += 0.3 * sin(dot(q, float2(-1.1, 2.9)) - 1.9 * t + 1.7 * sin(0.9 * q.x));
    h += 0.15 * sin(dot(q, float2(4.3, 3.1)) + 2.6 * t);
    return h;
}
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
float3 spectrum(float w)
{
    float3 c_ = float3(1.0 - smoothstep(0.0, 0.55, w) + 0.35 * smoothstep(0.75, 1.0, w), 1.0 - abs(2.0 * w - 1.0) * 1.2, smoothstep(0.45, 1.0, w));
    return clamp(c_, (float3)(0.0), (float3)(1.0));
}
float4 transition(float2 uv)
{
    float p = progress;
    float h = 1.0 - abs(2.0 * p - 1.0);
    float amount = h * h * (2.0 - h);
    float2 q = (uv - 0.5) * float2(ratio, 1.0) * scale;
    float t = 3.0 * p;
    float e = 0.01;
    float2 slope = float2(surface(q + float2(e, 0.0), t) - surface(q - float2(e, 0.0), t), surface(q + float2(0.0, e), t) - surface(q - float2(0.0, e), t)) / (2.0 * e);
    float2 offset = slope * strength * amount / scale;
    float wave = clamp(0.5 * surface(q, t), -1.0, 1.0);
    float m = smoothstep(-0.015, 0.015, p - 0.5 + 0.1 * wave);
    float3 color = ((float3)(0.0));
    float3 weights = ((float3)(0.0));
    float alpha = 0.0;
    float jitter = hash12(uv * float2(ratio, 1.0) * 1000.0) - 0.5;
    for (int i = 0; i < TAPS; i++)
    {
        float w = ((float)(i)) / ((float)(TAPS - 1));
        float wj = (((float)(i)) + jitter) / ((float)(TAPS - 1));
        float2 st = mirror(uv + offset * (1.0 + dispersion * (wj - 0.5) * 1.6));
        float4 c_ = lerp(getFromColor(st), getToColor(st), (float4)(m));
        float3 s = spectrum(w);
        color += s * c_.rgb * c_.a;
        weights += s;
        alpha += c_.a;
    }
    alpha /= ((float)(TAPS));
    color = color / weights / max(alpha, 1e-5);
    float flare = 2.0 * brightness * pow(h, 8.0);
    color = color * (1.0 + flare) / (1.0 + flare * color);
    color += 0.1 * flare * dot(color, ((float3)(0.3333)));
    return float4(clamp(color, (float3)(0.0), (float3)(1.0)), alpha);
}
