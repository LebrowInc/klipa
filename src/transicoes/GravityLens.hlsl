// GravityLens, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.5);
static const float strength = 0.6;
static const float glow = 0.6;
static const float4 hole = float4(0.0, 0.0, 0.0, 1.0);
static const float OVERSHOOT = 0.12;
static const float PEAK = 0.55;
static const float AA = 0.002;
static const float3 WARM = float3(1.0, 0.86, 0.68);
float2 mirrored(float2 v)
{
    float2 m = gmod(v, (float2)(2.0));
    return lerp(m, 2.0 - m, step((float2)(1.0), m));
}
float4 transition(float2 uv)
{
    bool swallowing = progress < PEAK;
    float u = swallowing ? progress / PEAK : (1.0 - progress) / (1.0 - PEAK);
    float u2 = u * u;
    float k = u2 * (0.6 + 0.4 * u2);
    float2 aspect = float2(ratio, 1.0);
    float2 far = max(center, 1.0 - center) * aspect;
    float rh = length(far) * (1.0 + OVERSHOOT) * k;
    float re = rh * (1.0 + max(strength, 0.0));
    float2 d = (uv - center) * aspect;
    float r = max(length(d), 1e-5);
    float2 q = mirrored(center + d * (1.0 - re * re / (r * r)) / aspect);
    float4 c_ = swallowing ? getFromColor(q) : getToColor(q);
    float amount = smoothstep(0.0, 0.04, rh);
    float inner = clamp((r - rh) / (re - rh + 1e-4), 0.0, 1.0);
    c_.rgb *= 1.0 - 0.7 * amount * (1.0 - inner * inner * (3.0 - 2.0 * inner));
    float g = max(glow, 0.0) * amount;
    float einstein = (r - re) / (0.3 * (re - rh) + 0.01);
    float photon = max(r - rh, 0.0) / (0.006 + 0.012 * rh);
    float light = g * (0.7 * exp(-einstein * einstein) + 1.6 * exp(-photon * photon));
    c_.rgb = min(c_.rgb * (1.0 + light) + WARM * (0.35 * light * c_.a), ((float3)(1.0)));
    float cov = clamp((rh - r) / (2.0 * AA), 0.0, 1.0);
    return lerp(c_, hole, (float4)(cov));
}
