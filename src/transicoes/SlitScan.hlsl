// SlitScan, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float ribbonWidth = 0.24;
static const float slitGlow = 0.75;
static const float PI = 3.14159265359;
float4 transition(float2 uv)
{
    float pad = 0.06;
    float slitX = lerp(-pad, 1.0 + ribbonWidth + pad, progress);
    float trailX = slitX - ribbonWidth;
    float inRibbon = clamp((uv.x - trailX) / max(ribbonWidth, 0.001), 0.0, 1.0);
    float aheadMask = smoothstep(slitX - 0.004, slitX + 0.004, uv.x);
    float behindMask = smoothstep(trailX + 0.004, trailX - 0.004, uv.x);
    float ribbonMask = clamp(1.0 - aheadMask - behindMask, 0.0, 1.0);
    float scanWave = sin(uv.y * 28.0 + progress * 10.0) * 0.004 * ribbonMask;
    float fromSampleX = lerp(uv.x, clamp(slitX + scanWave, 0.0, 1.0), ribbonMask * 0.92);
    float toSampleX = lerp(uv.x, clamp(trailX - scanWave, 0.0, 1.0), ribbonMask * 0.85);
    float4 fromCol = getFromColor(float2(fromSampleX, uv.y));
    float4 toCol = getToColor(float2(toSampleX, uv.y));
    float chromaShift = 0.006 * ribbonMask * sin(inRibbon * PI);
    float fromR = getFromColor(float2(clamp(fromSampleX + chromaShift, 0.0, 1.0), uv.y)).r;
    float fromB = getFromColor(float2(clamp(fromSampleX - chromaShift, 0.0, 1.0), uv.y)).b;
    fromCol.r = lerp(fromCol.r, fromR, 0.65);
    fromCol.b = lerp(fromCol.b, fromB, 0.65);
    float ribbonMix = smoothstep(0.72, 0.12, inRibbon);
    float4 ribbonCol = lerp(fromCol, toCol, (float4)(ribbonMix));
    float4 result = fromCol * aheadMask + toCol * behindMask + ribbonCol * ribbonMask;
    float bDist = (uv.x - slitX) / 0.014;
    float hDist = (uv.x - slitX) / 0.055;
    float beam = exp(-bDist * bDist);
    float halo = exp(-hDist * hDist) * 0.35;
    float glowEnv = smoothstep(0.0, 0.05, progress) * smoothstep(1.0, 0.95, progress);
    float3 slitLight = float3(1.0, 0.96, 0.88) * (beam + halo) * slitGlow * glowEnv;
    result.rgb += slitLight * result.a;
    return result;
}
