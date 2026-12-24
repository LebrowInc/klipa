// SketchDissolve, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float lineWidth = 1.5;
static const float edges = 1.0;
static const float hatching = 0.6;
static const float4 paper = float4(0.96, 0.94, 0.89, 1.0);
static const float4 ink = float4(0.16, 0.16, 0.2, 1.0);
float sdHash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float sdNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(sdHash(i), sdHash(i + float2(1.0, 0.0)), f.x), lerp(sdHash(i + float2(0.0, 1.0)), sdHash(i + float2(1.0, 1.0)), f.x), f.y);
}
float2 sdTone(float2 uv)
{
    float4 c_ = getToColor(uv);
    return float2(dot(c_.rgb, float3(0.299, 0.587, 0.114)), c_.a);
}
float sdHatch(float2 q, float2 d, float dark)
{
    float s = dot(q, d) * 60.0 + 0.5 * sdNoise(q * 9.0 + d * 13.0);
    float row = floor(s);
    float along = dot(q, float2(-d.y, d.x)) * 8.0 + sdHash(float2(row, d.y * 7.0)) * 5.0;
    float cell = floor(along);
    float k = sdHash(float2(row, cell) + d * 31.0);
    float gap = smoothstep(0.0, 0.12, frac(along)) * (1.0 - smoothstep(0.75 - 0.2 * k, 1.0, frac(along)));
    float w = 0.5 * clamp(dark, 0.0, 1.0) * (0.7 + 0.3 * k);
    return (1.0 - smoothstep(w - 0.24, w, abs(frac(s) - 0.5))) * gap * (0.6 + 0.4 * k);
}
float4 transition(float2 uv)
{
    float2 q = float2(uv.x * ratio, uv.y);
    float2 wob = (float2(sdNoise(q * 6.0), sdNoise(q * 6.0 + 17.0)) - 0.5) * 0.004;
    float2 su = uv + wob * (1.0 - progress);
    float2 dx = float2(0.001 * lineWidth / ratio, 0.0);
    float2 dy = float2(0.0, 0.001 * lineWidth);
    float2 tl = sdTone(su - dx + dy), tm = sdTone(su + dy), tr = sdTone(su + dx + dy);
    float2 ml = sdTone(su - dx), mr = sdTone(su + dx);
    float2 bl = sdTone(su - dx - dy), bm = sdTone(su - dy), br = sdTone(su + dx - dy);
    float2 gx = (tr + 2.0 * mr + br) - (tl + 2.0 * ml + bl);
    float2 gy = (tl + 2.0 * tm + tr) - (bl + 2.0 * bm + br);
    float g = max(length(float2(gx.x, gy.x)), length(float2(gx.y, gy.y))) * max(edges, 0.0);
    float outline = smoothstep(0.12, 0.5, g);
    float4 toC = getToColor(uv);
    float l = clamp((tm.x + bm.x + ml.x + mr.x) * 0.25, 0.0, 1.0);
    float grain = 0.65 + 0.35 * sdNoise(q * float2(180.0, 60.0));
    float order = sdNoise(q * 3.0 + 4.0);
    float fine = sdNoise(q * 24.0);
    float drawOutline = smoothstep(0.0, 0.1, progress - (0.22 * order + 0.05 * fine));
    float drawHatch = smoothstep(0.0, 0.12, progress - (0.2 + 0.2 * order + 0.05 * fine));
    float fill = smoothstep(0.0, 0.22, progress - (0.4 + 0.25 * l + 0.1 * order));
    float dark = 1.0 - l;
    float h1 = sdHatch(q, float2(0.7071, 0.7071), smoothstep(0.35, 0.9, dark));
    float h2 = sdHatch(q, float2(0.7071, -0.7071), smoothstep(0.65, 1.0, dark));
    float hatch = hatching * 0.8 * max(h1, 0.8 * h2) * toC.a;
    hatch *= drawHatch * (1.0 - 0.6 * fill);
    float pencil = max(outline * drawOutline, hatch) * grain;
    pencil *= 1.0 - smoothstep(0.7, 1.0, progress);
    float4 base = lerp(getFromColor(uv), paper, (float4)(smoothstep(0.02, 0.38, progress)));
    float sat = smoothstep(0.55, 1.0, progress);
    float4 tone = float4(paper.rgb * lerp(0.3, 1.0, l), paper.a * toC.a);
    float4 col = lerp(tone, toC, (float4)(sat));
    base = lerp(base, col, (float4)(fill));
    return lerp(base, ink, (float4)(pencil));
}
