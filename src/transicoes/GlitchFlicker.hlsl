// GlitchFlicker, de bread. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float frameRate = 24.0;
static const float rgbOffset = 0.014;
static const float blockAmount = 0.72;
static const float ghostAmount = 0.62;
static const float redCyan = 0.58;
static const float scanline = 0.075;
float sat(float x)
{
    return clamp(x, 0.0, 1.0);
}
float hash12(float2 p)
{
    p = frac(p * float2(443.8975, 397.2973));
    p += dot(p, p.yx + 19.19);
    return frac(p.x * p.y);
}
float2 safeUv(float2 uv)
{
    return clamp(uv, ((float2)(0.001)), ((float2)(0.999)));
}
float frameReveal(float f)
{
    if (f < 0.5)
    {
        return 0.00;
    }
    if (f < 1.5)
    {
        return 0.28;
    }
    if (f < 2.5)
    {
        return 0.43;
    }
    if (f < 3.5)
    {
        return 0.46;
    }
    if (f < 4.5)
    {
        return 0.38;
    }
    if (f < 5.5)
    {
        return 0.48;
    }
    if (f < 6.5)
    {
        return 0.26;
    }
    if (f < 7.5)
    {
        return 0.10;
    }
    if (f < 8.5)
    {
        return 0.00;
    }
    if (f < 9.5)
    {
        return 0.00;
    }
    if (f < 10.5)
    {
        return 0.30;
    }
    if (f < 11.5)
    {
        return 0.58;
    }
    if (f < 12.5)
    {
        return 1.00;
    }
    if (f < 13.5)
    {
        return 0.70;
    }
    if (f < 14.5)
    {
        return 0.42;
    }
    if (f < 15.5)
    {
        return 0.55;
    }
    if (f < 16.5)
    {
        return 0.72;
    }
    if (f < 17.5)
    {
        return 0.88;
    }
    if (f < 18.5)
    {
        return 0.34;
    }
    if (f < 19.5)
    {
        return 0.48;
    }
    if (f < 20.5)
    {
        return 0.56;
    }
    if (f < 21.5)
    {
        return 0.76;
    }
    if (f < 22.5)
    {
        return 0.93;
    }
    return 1.00;
}
float frameGlitch(float f)
{
    if (f < 0.5)
    {
        return 0.00;
    }
    if (f < 6.5)
    {
        return 0.92;
    }
    if (f < 10.5)
    {
        return 0.38;
    }
    if (f < 11.5)
    {
        return 0.78;
    }
    if (f < 12.5)
    {
        return 0.12;
    }
    if (f < 17.5)
    {
        return 0.74;
    }
    if (f < 22.5)
    {
        return 0.88;
    }
    if (f < 23.5)
    {
        return 0.28;
    }
    return 0.00;
}
float4 chromaFrom(float2 uv, float amt)
{
    float2 o = float2(amt, 0.0);
    float4 center = getFromColor(safeUv(uv));
    return float4(getFromColor(safeUv(uv + o)).r, center.g, getFromColor(safeUv(uv - o)).b, center.a);
}
float4 chromaTo(float2 uv, float amt)
{
    float2 o = float2(amt, 0.0);
    float4 center = getToColor(safeUv(uv));
    return float4(getToColor(safeUv(uv - o)).r, center.g, getToColor(safeUv(uv + o)).b, center.a);
}
float blockMask(float2 uv, float f)
{
    float2 big = floor(uv * float2(4.0, 2.0));
    float2 small = floor(uv * float2(8.0, 4.0));
    float wide = step(0.48, hash12(float2(big.x, f * 1.37)));
    float chunks = step(0.56, hash12(small + float2(f * 2.11, f * 0.73)));
    float verticalCut = smoothstep(-0.035, 0.035, uv.x - lerp(0.18, 0.78, hash12(float2(f, 4.7))));
    return sat(lerp(wide, chunks, 0.38) * 0.72 + verticalCut * 0.28);
}
float4 transition(float2 uv)
{
    float f = floor(progress * frameRate);
    float step24 = f * 24.0 / max(frameRate, 1.0);
    float reveal = frameReveal(step24);
    float glitch = frameGlitch(step24) * (1.0 - smoothstep(0.96, 1.0, progress));
    float rnd = hash12(float2(f, 9.13));
    float2 jitter = float2((rnd - 0.5) * 0.042, (hash12(float2(f, 2.71)) - 0.5) * 0.010) * glitch;
    float2 fromUv = safeUv(uv + jitter);
    float2 toUv = safeUv(uv - jitter * 0.55);
    float block = blockMask(uv, f);
    float localReveal = sat(reveal + (block - 0.5) * blockAmount * glitch + (hash12(float2(f, floor(uv.y * 9.0))) - 0.5) * 0.18 * glitch);
    localReveal = smoothstep(0.22, 0.78, localReveal);
    float4 oldClip = chromaFrom(fromUv, rgbOffset * glitch);
    float4 newClip = chromaTo(toUv, rgbOffset * glitch);
    float4 color = lerp(oldClip, newClip, (float4)(localReveal));
    float leftWash = (1.0 - smoothstep(0.10, 0.78, uv.x)) * glitch;
    float cyanWash = smoothstep(0.08, 0.62, uv.x) * (1.0 - smoothstep(0.86, 1.0, uv.x)) * glitch;
    float3 redGhost = oldClip.rgb * float3(1.34, 0.42, 0.38);
    float3 cyanGhost = newClip.rgb * float3(0.48, 1.12, 1.24);
    color.rgb = lerp(color.rgb, redGhost, (float3)(leftWash * redCyan * 0.42));
    color.rgb = lerp(color.rgb, cyanGhost, (float3)(cyanWash * redCyan * 0.30));
    float oldReturn = glitch * (1.0 - smoothstep(0.94, 1.0, reveal));
    oldReturn *= 0.18 + 0.52 * (1.0 - abs(localReveal - 0.5) * 2.0);
    color.rgb = lerp(color.rgb, oldClip.rgb, (float3)(oldReturn * ghostAmount));
    float lines = sin((uv.y + f * 0.017) * 1080.0);
    color.rgb += lines * scanline * glitch;
    float exposurePulse = (hash12(float2(f, 12.4)) - 0.35) * 0.10 * glitch;
    color.rgb += exposurePulse;
    return float4(sat(color.r), sat(color.g), sat(color.b), color.a);
}
