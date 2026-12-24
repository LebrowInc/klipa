// Shockwave, de Gilad Levi, github @Giladx. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float tileSize = 0.035;
static const float scatter = 0.85;
static const float diagonal = 0.9;
static const float prism = 0.65;
static const float glow = 0.75;
float toseeHash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
}
float4 transition(float2 uv)
{
    float size = max(tileSize, 0.008);
    float2 grid = max(((float2)(1.0)), floor(float2(ratio, 1.0) / size));
    float2 cell = floor(uv * grid);
    float2 cellUV = frac(uv * grid);
    float2 centerUV = (cell + 0.5) / grid;
    float sweep = lerp(centerUV.x, 0.64 * centerUV.x + 0.36 * (1.0 - centerUV.y), clamp(diagonal, 0.0, 1.0));
    float noise_ = toseeHash(cell);
    float start = 0.62 * sweep + 0.07 * noise_;
    float t = clamp((progress - start) / 0.29, 0.0, 1.0);
    float movement = t * clamp(scatter, 0.0, 1.5);
    float wobble = toseeHash(cell + float2(19.3, 7.7)) * 2.0 - 1.0;
    float2 drift = float2(0.65 * wobble, -0.95) * movement;
    float2 movingCellUV = cellUV - drift;
    float inside = step(0.012, movingCellUV.x) * step(movingCellUV.x, 0.988) * step(0.012, movingCellUV.y) * step(movingCellUV.y, 0.988);
    float tileShape = lerp(1.0, inside, smoothstep(0.0, 0.13, t));
    float oldVisibility = 1.0 - smoothstep(0.48, 0.87, t);
    float oldMask = tileShape * oldVisibility;
    float2 oldUV = clamp(uv - drift / grid, (float2)(0.0), (float2)(1.0));
    float4 oldColor = getFromColor(oldUV);
    float flare = sin(3.14159265 * t);
    float2 shift = float2(0.006, -0.002) * prism * flare;
    float4 offsetColor = getFromColor(clamp(oldUV + shift, (float2)(0.0), (float2)(1.0)));
    oldColor.r = offsetColor.r;
    float4 result = lerp(getToColor(uv), oldColor, (float4)(oldMask));
    float edgeDistance = min(min(movingCellUV.x, 1.0 - movingCellUV.x), min(movingCellUV.y, 1.0 - movingCellUV.y));
    float edge = (1.0 - smoothstep(0.0, 0.10, edgeDistance)) * inside;
    float3 cyan = float3(0.12, 0.95, 1.0);
    float3 pink = float3(1.0, 0.20, 0.65);
    float3 rimColor = lerp(cyan, pink, (float3)(toseeHash(cell + float2(5.4, 28.6))));
    result.rgb = clamp(result.rgb + rimColor * edge * flare * glow * oldMask * 0.60, (float3)(0.0), (float3)(1.0));
    return result;
}
