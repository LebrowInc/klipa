// WaterDrop, de Paweł Płóciennik. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float amplitude = 30.0;
static const float speed = 30.0;
static const float2 center = float2(0.5, 0.5);
static const float refraction = 0.015;
static const float highlight = 0.5;
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float wave(float s, float k, float lambda, float t)
{
    float env = smoothstep(-0.3 * lambda, 0.6 * lambda, s) * exp(-s / (3.5 * lambda));
    return env * sin(k * s + speed * t);
}
float4 transition(float2 uv)
{
    float k = 2.0 * max(amplitude, 1.0);
    float lambda = 6.2831853 / k;
    float2 q = (uv - center) * float2(ratio, 1.0);
    float r = length(q);
    float2 dir = r > 0.0 ? q / r : ((float2)(0.0));
    float2 far = max(center, 1.0 - center) * float2(ratio, 1.0);
    float R = length(far);
    float edge = 0.35 * lambda;
    float soft = 0.1 * lambda;
    float t = progress;
    float e = lerp(t, 1.0 - (1.0 - t) * (1.0 - t), 0.4);
    float front = lerp(-0.3 * lambda, R + edge + soft + 0.01, e);
    float s = front - r;
    float calm = 1.0 - smoothstep(0.55, 1.0, t);
    calm *= calm;
    float d = 0.02 * lambda;
    float r0 = max(r - d, 0.0);
    float slope = calm * (wave(front - r - d, k, lambda, t) - wave(front - r0, k, lambda, t)) / ((r + d - r0) * k);
    float2 offset = dir * slope * refraction / float2(ratio, 1.0);
    float4 ca = getFromColor(mirror(uv - offset));
    float4 cb = getToColor(mirror(uv - offset));
    float m = smoothstep(edge - soft, edge + soft, s);
    float4 c_ = lerp(float4(ca.rgb * ca.a, ca.a), float4(cb.rgb * cb.a, cb.a), (float4)(m));
    float h = calm * wave(s, k, lambda, t);
    float lit_ = -dot(dir, normalize(float2(-0.6, 0.8))) * slope;
    float glint = highlight * (0.2 * h + 0.6 * smoothstep(0.2, 0.9, lit_) - 0.3 * smoothstep(0.2, 0.9, -lit_));
    c_.rgb = clamp(c_.rgb + glint * c_.a, (float3)(0.0), (float3)(c_.a));
    return c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
}
