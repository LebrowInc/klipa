// DotMatrix, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float pixelCount = 64.0;
static const float4 darkShade = float4(0.06, 0.22, 0.06, 1.0);
static const float4 lightShade = float4(0.61, 0.74, 0.06, 1.0);
float4 transition(float2 uv)
{
    float lcdEnv = smoothstep(0.0, 0.28, progress) * smoothstep(1.0, 0.72, progress);
    float2 grid = float2(pixelCount * ratio, pixelCount);
    float2 cell = floor(uv * grid);
    float2 cellUv = frac(uv * grid);
    float2 pUv = clamp((cell + 0.5) / grid, (float2)(0.0), (float2)(1.0));
    float rowNorm = 1.0 - (cell.y + 0.5) / grid.y;
    float scanPos = rowNorm + (cell.x / grid.x) / grid.y;
    float wipeFront = lerp(-0.04, 1.04, smoothstep(0.20, 0.80, progress));
    float swapMask = smoothstep(scanPos - 0.012, scanPos + 0.012, wipeFront);
    float4 fromFull = getFromColor(uv);
    float4 toFull = getToColor(uv);
    float4 fullCol = lerp(fromFull, toFull, (float4)(swapMask));
    float4 fromPix = getFromColor(pUv);
    float4 toPix = getToColor(pUv);
    float4 pixCol = lerp(fromPix, toPix, (float4)(swapMask));
    float bx = gmod(cell.x, 2.0);
    float by = gmod(cell.y, 2.0);
    float bayer = (bx * 2.0 + by * 3.0 - bx * by * 4.0) * 0.25 - 0.375;
    float luma = dot(pixCol.rgb, float3(0.299, 0.587, 0.114));
    float shade = floor(clamp(luma + bayer * 0.16, 0.0, 0.999) * 4.0) / 3.0;
    float3 lcdRgb = lerp(darkShade.rgb, lightShade.rgb, (float3)(shade));
    float pixelBody = smoothstep(0.06, 0.14, cellUv.x) * smoothstep(0.06, 0.14, cellUv.y) * smoothstep(0.98, 0.90, cellUv.x) * smoothstep(0.98, 0.90, cellUv.y);
    float innerShadow = smoothstep(0.10, 0.26, cellUv.x) * smoothstep(0.90, 0.74, cellUv.y);
    float3 substrate = lerp(lightShade.rgb * 0.85, darkShade.rgb, (float3)(0.14));
    lcdRgb = lerp(substrate, lcdRgb * lerp(0.86, 1.0, innerShadow), (float3)(pixelBody));
    float3 finalRgb = lerp(fullCol.rgb, lcdRgb, (float3)(lcdEnv));
    float finalAlpha = lerp(fullCol.a, pixCol.a, lcdEnv);
    return float4(finalRgb, finalAlpha);
}
