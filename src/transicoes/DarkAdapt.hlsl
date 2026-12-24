// DarkAdapt, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float darkness = 0.9;
static const float grain = 0.35;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float3 seen(float3 c_, float d, float rodOnly, float n)
{
    float3 cone = c_ * (1.0 - d * float3(0.95, 0.55, 0.15));
    float rod = max(dot(c_, float3(-0.08, 0.62, 0.46)), 0.0);
    float3 moon = float3(0.66, 0.84, 1.2) * rod * (1.0 + n);
    return lerp(cone, moon, (float3)(rodOnly));
}
float4 transition(float2 uv)
{
    float p = progress;
    float d = darkness * sin(3.14159265 * p);
    float rodOnly = smoothstep(0.35, 0.85, d);
    float m = smoothstep(0.38, 0.62, p);
    float2 q = (uv - 0.5) * float2(ratio, 1.0);
    float frame = floor(p * 48.0);
    float n = grain * rodOnly * (hash(floor((q + 0.5) * 260.0) + frame * 17.0) - 0.5) * 1.6;
    float4 c_ = lerp(getFromColor(uv), getToColor(uv), (float4)(m));
    float3 col = seen(c_.rgb, d, rodOnly, n);
    float fovea = smoothstep(0.03, 0.22, length(q));
    col *= lerp(1.0, lerp(0.7, 1.0, fovea), rodOnly);
    col *= 1.0 - 0.2 * d * d;
    return float4(clamp(col, (float3)(0.0), (float3)(1.0)), c_.a);
}
