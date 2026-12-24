// SpotlightWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.5);
static const float size = 0.3;
static const float darkness = 0.85;
static const float3 warmth = float3(1.0, 0.93, 0.8);
static const float FLAT = 0.72;
static const float LIT = 0.74;
float2 path(float t, float2 c_)
{
    float2 a = float2(0.08, 0.3);
    float2 b = float2(0.35, 1.15);
    float2 d = float2(1.05, 0.95);
    float s = 1.0 - t;
    return s * s * s * a + 3.0 * s * s * t * b + 3.0 * s * t * t * d + t * t * t * c_;
}
float4 transition(float2 uv)
{
    float2 asp = float2(ratio, 1.0);
    float p = progress;
    float t = clamp(p / 0.5, 0.0, 1.0);
    t = t * t * (3.0 - 2.0 * t);
    float2 c_ = path(t, center);
    float2 far = max(center, 1.0 - center) * asp;
    float full = length(float2(far.x, far.y / FLAT)) / LIT;
    float g = smoothstep(0.44, 1.0, p);
    float radius = lerp(0.5 * size, full, g * (0.3 + 0.7 * g));
    float2 q = (uv - c_) * asp;
    float r = length(float2(q.x, q.y / FLAT)) / radius;
    float core = 1.0 - smoothstep(0.72, 1.08, r);
    float ring = (r - 0.9) / 0.09;
    float spot = max(core * (1.0 - 0.1 * r * r), 0.12 * (1.0 - smoothstep(0.9, 2.4, r))) + 0.16 * exp(-ring * ring);
    float s = darkness * smoothstep(0.0, 0.18, p) * (1.0 - smoothstep(0.72, 1.0, p));
    float3 light = 1.0 - s + s * spot * warmth;
    float lit_ = smoothstep(0.42, 0.58, p) * (1.0 - smoothstep(LIT, 1.0, r));
    float4 col = lerp(getFromColor(uv), getToColor(uv), (float4)(lit_));
    return float4(col.rgb * light, col.a);
}
