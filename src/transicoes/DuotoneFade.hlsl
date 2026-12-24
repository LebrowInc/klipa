// DuotoneFade, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float4 shadowInk = float4(0.11, 0.09, 0.46, 1.0);
#define highlightInk float4(c[3].rgb, 1)
static const float contrast = 0.6;
static const float grain = 0.4;
float dfHash(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float dfLuma(float4 c_)
{
    return clamp(dot(c_.rgb, float3(0.299, 0.587, 0.114)), 0.0, 1.0);
}
float4 transition(float2 uv)
{
    float4 a = getFromColor(uv);
    float4 b = getToColor(uv);
    float la = dfLuma(a);
    float lb = dfLuma(b);
    float2 q = uv * 360.0 * float2(max(ratio, 1.0), max(1.0 / ratio, 1.0));
    float g = dfHash(floor(q)) - 0.5;
    float inks = smoothstep(0.0, 0.35, progress);
    float lift = smoothstep(0.65, 1.0, progress);
    float amount = min(clamp(inks * 1.35 - 0.35 * la, 0.0, 1.0), clamp((1.0 - lift) * 1.35 - 0.35 * lb, 0.0, 1.0));
    amount = amount * amount * (3.0 - 2.0 * amount);
    float x = smoothstep(0.25, 0.75, progress) * 1.6 - 0.3;
    float t = lb + 0.2 * grain * g;
    float s = smoothstep(t - 0.15, t + 0.15, x);
    float c_ = 0.4 * contrast;
    float tone = smoothstep(c_ + 0.03, 1.03 - c_, lerp(la, lb, s) + 0.08 * grain * g);
    float4 ink = lerp(shadowInk, highlightInk, (float4)(tone));
    float4 base = lerp(float4(a.rgb * a.a, a.a), float4(b.rgb * b.a, b.a), (float4)(s));
    if (base.a <= 0.0)
    {
        return ((float4)(0.0));
    }
    return float4(lerp(base.rgb / base.a, ink.rgb, (float3)(amount * ink.a)), base.a);
}
