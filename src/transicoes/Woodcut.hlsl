// Woodcut, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float carveDensity = 54.0;
static const float4 inkColor = float4(0.08, 0.06, 0.05, 1.0);
static const float4 paperColor = float4(0.95, 0.91, 0.82, 1.0);
float hash21(float2 p)
{
    p = frac(p * float2(127.1, 311.7));
    p += dot(p, p + 34.5);
    return frac(p.x * p.y);
}
float valueNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = hash21(i);
    float b = hash21(i + float2(1.0, 0.0));
    float c_ = hash21(i + float2(0.0, 1.0));
    float d = hash21(i + float2(1.0, 1.0));
    return lerp(lerp(a, b, f.x), lerp(c_, d, f.x), f.y);
}
float luma(float3 c_)
{
    return dot(c_, float3(0.299, 0.587, 0.114));
}
float4 transition(float2 uv)
{
    float env = smoothstep(0.0, 0.30, progress) * smoothstep(1.0, 0.70, progress);
    float morph = smoothstep(0.24, 0.76, progress);
    float4 cC = lerp(getFromColor(uv), getToColor(uv), (float4)(morph));
    float eps = 0.008;
    float lC = luma(cC.rgb);
    float lR = luma(lerp(getFromColor(clamp(uv + float2(eps, 0.0), (float2)(0.0), (float2)(1.0))).rgb, getToColor(clamp(uv + float2(eps, 0.0), (float2)(0.0), (float2)(1.0))).rgb, (float3)(morph)));
    float lU = luma(lerp(getFromColor(clamp(uv + float2(0.0, eps), (float2)(0.0), (float2)(1.0))).rgb, getToColor(clamp(uv + float2(0.0, eps), (float2)(0.0), (float2)(1.0))).rgb, (float3)(morph)));
    float2 grad = float2(lR - lC, lU - lC);
    float2 rawTan = float2(-grad.y, grad.x);
    float gLen = length(rawTan);
    float2 gradTan = rawTan / max(gLen, 0.0001);
    float2 tangent = normalize(lerp(float2(0.866, 0.5), gradTan, (float2)(smoothstep(0.02, 0.08, gLen))));
    float2 normal = float2(-tangent.y, tangent.x);
    float2 p = uv * float2(ratio, 1.0);
    float grain = valueNoise(p * 16.0);
    float across = dot(p, normal) * carveDensity;
    float along = dot(p, tangent) * carveDensity * 0.16;
    float strokeWave = 0.5 + 0.5 * sin(across + sin(along * 2.4 + grain * 3.8) * 0.65);
    float chiselDash = 0.70 + 0.30 * sin(along * 3.6 + grain * 5.5);
    float gouge = strokeWave * chiselDash;
    float paperMask = smoothstep(0.95 - lC * 1.15, 1.10 - lC * 1.15, gouge);
    float contourInk = smoothstep(0.05, 0.20, length(grad));
    paperMask *= (1.0 - contourInk * 0.85);
    float3 woodRgb = lerp(inkColor.rgb, paperColor.rgb * (0.96 + 0.06 * grain), (float3)(paperMask));
    return float4(lerp(cC.rgb, woodRgb, (float3)(env)), cC.a);
}
