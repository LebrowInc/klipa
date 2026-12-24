// StripDatamoshGlitch, de bread. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float strength = 1.0;
static const float horizontalBars = 42.0;
static const float verticalSlits = 18.0;
static const float tear = 0.18;
static const float chroma = 0.032;
static const float residue = 0.62;
static const float noiseAmount = 0.16;
static const float scanAmount = 0.13;
static const float flashAmount = 0.2;
static const float PI = 3.141592653589793;
float hash(float n)
{
    return frac(sin(n) * 43758.5453123);
}
float hash(float2 p)
{
    return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453123);
}
float sat(float v)
{
    return clamp(v, 0.0, 1.0);
}
float burst()
{
    return pow(max(0.0, sin(progress * PI)), 0.42) * strength;
}
float2 safeUv(float2 uv)
{
    return clamp(uv, ((float2)(0.0)), ((float2)(1.0)));
}
float stripeY(float2 uv, float density, float seed, float minWidth, float maxWidth)
{
    float y = uv.y * density + seed * 0.137;
    float id = floor(y);
    float f = frac(y);
    float c_ = hash(float2(id, seed));
    float w = lerp(minWidth, maxWidth, hash(float2(id + 9.17, seed + 2.31)));
    return 1.0 - smoothstep(w, w + 0.018, abs(f - c_));
}
float stripeX(float2 uv, float density, float seed, float minWidth, float maxWidth)
{
    float x = uv.x * density + seed * 0.091;
    float id = floor(x);
    float f = frac(x);
    float c_ = hash(float2(id, seed + 41.0));
    float w = lerp(minWidth, maxWidth, hash(float2(id + 4.7, seed + 8.9)));
    return 1.0 - smoothstep(w, w + 0.012, abs(f - c_));
}
float brokenGate(float2 uv, float row, float rnd, float frame)
{
    float segs = lerp(1.0, 9.0, hash(float2(row, frame + 44.0)));
    float seg = floor(uv.x * segs);
    return step(0.16, hash(float2(seg, row + frame * 3.0 + rnd)));
}
float horizontalMask(float2 uv, float frame)
{
    float r1 = floor((uv.y + hash(frame) * 0.031) * horizontalBars * 0.38);
    float r2 = floor((uv.y + hash(frame + 2.0) * 0.013) * horizontalBars);
    float r3 = floor((uv.y + hash(frame + 7.0) * 0.006) * horizontalBars * 3.4);
    float thick = stripeY(uv, horizontalBars * 0.38, frame + 1.0, 0.035, 0.22);
    float mid = stripeY(uv, horizontalBars, frame + 4.0, 0.014, 0.11);
    float hair = stripeY(uv, horizontalBars * 3.4, frame + 9.0, 0.004, 0.035);
    thick *= step(0.42, hash(float2(r1, frame + 10.0)));
    mid *= step(0.48, hash(float2(r2, frame + 20.0)));
    hair *= step(0.62, hash(float2(r3, frame + 30.0)));
    thick *= brokenGate(uv, r1, hash(float2(r1, frame)), frame);
    mid *= brokenGate(uv, r2, hash(float2(r2, frame)), frame + 3.0);
    return sat(max(thick, max(mid, hair)));
}
float verticalMask(float2 uv, float frame)
{
    float col = floor((uv.x + hash(frame + 12.0) * 0.017) * verticalSlits);
    float slit = stripeX(uv, verticalSlits, frame + 13.0, 0.01, 0.075);
    slit *= step(0.66, hash(float2(col, frame + 19.0)));
    return sat(slit);
}
float4 chromaFrom(float2 uv, float2 s)
{
    uv = safeUv(uv);
    float4 center = getFromColor(uv);
    return float4(getFromColor(safeUv(uv + s)).r, center.g, getFromColor(safeUv(uv - s)).b, center.a);
}
float4 chromaTo(float2 uv, float2 s)
{
    uv = safeUv(uv);
    float4 center = getToColor(uv);
    return float4(getToColor(safeUv(uv - s)).r, center.g, getToColor(safeUv(uv + s)).b, center.a);
}
float2 distortUv(float2 uv, float dir, float b, float h, float v, float frame)
{
    float row = floor(uv.y * horizontalBars);
    float col = floor(uv.x * verticalSlits);
    float rowRnd = hash(float2(row, frame));
    float colRnd = hash(float2(col, frame + 27.0));
    float xTear = (rowRnd - 0.5) * 2.0 * tear * b * h;
    xTear += sin(uv.y * 120.0 + progress * 95.0) * 0.006 * b;
    float yDrag = (colRnd - 0.5) * 0.13 * b * v;
    float micro = (hash(float2(row, col + frame)) - 0.5) * 0.018 * b * max(h, v);
    return uv + float2(xTear * dir + micro, yDrag);
}
float4 transition(float2 uv)
{
    float b = burst();
    float frame = floor(progress * 30.0);
    float h = horizontalMask(uv, frame);
    float v = verticalMask(uv, frame);
    float glitch = sat(max(h, v * 0.75));
    float row = floor(uv.y * horizontalBars);
    float rowRnd = hash(float2(row, frame + 5.0));
    float bandDelay = (rowRnd - 0.5) * 0.30 * h;
    float reveal = smoothstep(0.18, 0.84, progress + bandDelay);
    float2 split = float2(chroma * b * (1.0 + 1.7 * glitch), chroma * 0.22 * b * v);
    float2 fromUv = distortUv(uv, 1.0, b, h, v, frame);
    float2 toUv = distortUv(uv, -1.0, b, h, v, frame);
    float4 color = lerp(chromaFrom(fromUv, split), chromaTo(toUv, split), (float4)(reveal));
    float2 smearUv = uv;
    smearUv.x += (rowRnd - 0.5) * 0.46 * b * h;
    smearUv.y += (hash(float2(row, frame + 31.0)) - 0.5) * 0.045 * b * h;
    float sliceReveal = smoothstep(0.28, 0.78, progress + (rowRnd - 0.5) * 0.22);
    float4 sliceColor = lerp(chromaFrom(smearUv, split * 1.65), chromaTo(smearUv - float2((rowRnd - 0.5) * 0.18 * b, 0.0), split * 1.65), (float4)(sliceReveal));
    color = lerp(color, sliceColor, (float4)(h * b * residue));
    float hairLine = stripeY(uv, 190.0, frame + 55.0, 0.002, 0.012);
    hairLine *= step(0.70, hash(float2(floor(uv.y * 190.0), frame + 56.0)));
    color.rgb += float3(0.72, 0.90, 1.0) * hairLine * b * 0.28;
    float scan = 0.5 + 0.5 * sin(uv.y * 980.0 + progress * 130.0);
    color.rgb *= 1.0 - scanAmount * b * scan;
    float2 nCell = floor(uv * float2(360.0 * ratio, 210.0));
    float n = hash(nCell + float2(frame * 7.0, frame * 13.0));
    color.rgb += (n - 0.5) * noiseAmount * b * (0.55 + glitch);
    float luma = dot(color.rgb, float3(0.299, 0.587, 0.114));
    color.rgb = lerp(color.rgb, ((float3)(luma)), (float3)(0.18 * b * glitch));
    float strobe = step(0.78, hash(float2(frame, 3.14))) * pow(b, 1.65);
    color.rgb += ((float3)(strobe * flashAmount));
    return float4(clamp(color.rgb, ((float3)(0.0)), ((float3)(1.0))), color.a);
}
