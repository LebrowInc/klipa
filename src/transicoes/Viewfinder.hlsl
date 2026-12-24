// Viewfinder, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float prismRadius = 0.14;
static const float prismShift = 0.042;
static const float4 hudColor = float4(0.95, 0.97, 0.92, 1.0);
float4 softSample(float2 uv, float radius, float cutMix)
{
    float4 acc = lerp(getFromColor(uv), getToColor(uv), (float4)(cutMix));
    float2 aspect = float2(1.0 / ratio, 1.0);
    for (int i = 0; i < 6; i++)
    {
        float a = ((float)(i)) * 1.04719755;
        float2 off = float2(cos(a), sin(a)) * radius * aspect;
        float2 suv = clamp(uv + off, (float2)(0.0), (float2)(1.0));
        acc += lerp(getFromColor(suv), getToColor(suv), (float4)(cutMix));
    }
    return acc / 7.0;
}
float4 transition(float2 uv)
{
    float hudEnv = smoothstep(0.0, 0.14, progress) * smoothstep(1.0, 0.86, progress);
    float misalign = smoothstep(0.0, 0.38, progress) * (1.0 - smoothstep(0.56, 0.74, progress));
    float focusLock = smoothstep(0.68, 0.76, progress) * smoothstep(0.95, 0.82, progress);
    float2 centered = (uv - 0.5) * float2(ratio, 1.0);
    float r = length(centered);
    float collarOuter = prismRadius * 1.42;
    float inPrism = smoothstep(prismRadius + 0.003, prismRadius - 0.003, r);
    float inCollar = smoothstep(collarOuter + 0.003, collarOuter - 0.003, r) * (1.0 - inPrism);
    float halfSign = uv.y >= 0.5 ? 1.0 : -1.0;
    float2 prismOffset = float2(halfSign * prismShift * misalign * inPrism, 0.0);
    float2 sampleUV = clamp(uv + prismOffset, (float2)(0.0), (float2)(1.0));
    float cutMix = smoothstep(0.42, 0.54, progress);
    float outerBlur = 0.014 * misalign * (1.0 - inPrism * 0.7);
    float4 base = softSample(sampleUV, outerBlur, cutMix);
    float2 microCell = frac(centered * 85.0) - 0.5;
    float microDiamond = smoothstep(0.32, 0.18, abs(microCell.x) + abs(microCell.y));
    float microShimmer = inCollar * misalign * (microDiamond - 0.5) * 0.22;
    float3 col = base.rgb * (1.0 + microShimmer);
    float vig = 1.0 - 0.26 * dot(uv - 0.5, uv - 0.5) * 2.2 * hudEnv;
    col *= vig;
    float thirdsX = smoothstep(0.0022, 0.0005, min(abs(uv.x - 0.3333), abs(uv.x - 0.6667)));
    float thirdsY = smoothstep(0.0022, 0.0005, min(abs(uv.y - 0.3333), abs(uv.y - 0.6667)));
    float gridMask = max(thirdsX, thirdsY) * 0.22;
    float2 corner = abs(uv - 0.5);
    float bracketBox = step(0.32, max(corner.x, corner.y)) * step(max(corner.x, corner.y), 0.43);
    float bracketArmH = smoothstep(0.0035, 0.001, abs(corner.y - 0.42)) * step(0.34, corner.x) * step(corner.x, 0.42);
    float bracketArmV = smoothstep(0.0035, 0.001, abs(corner.x - 0.42)) * step(0.34, corner.y) * step(corner.y, 0.42);
    float cornerBrackets = max(bracketArmH, bracketArmV) * bracketBox * 0.85;
    float innerRing = smoothstep(0.0032, 0.001, abs(r - prismRadius)) * 0.85;
    float outerRing = smoothstep(0.0028, 0.0008, abs(r - collarOuter)) * 0.55;
    float splitLine = smoothstep(0.0022, 0.0006, abs(centered.y)) * inPrism * 0.65;
    float hudMask = clamp(max(max(gridMask, cornerBrackets), max(max(innerRing, outerRing), splitLine)), 0.0, 1.0);
    col = lerp(col, hudColor.rgb, (float3)(hudMask * hudEnv * base.a));
    float lockDot = smoothstep(0.014, 0.009, length((uv - float2(0.86, 0.12)) * float2(ratio, 1.0)));
    col = lerp(col, float3(0.25, 0.95, 0.45), (float3)(lockDot * focusLock * base.a));
    return float4(col, base.a);
}
