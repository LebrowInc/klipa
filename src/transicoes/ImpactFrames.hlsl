// ImpactFrames, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float4 ink = float4(0.04, 0.03, 0.07, 1.0);
static const float4 paper = float4(0.98, 0.97, 0.94, 1.0);
#define accent float4(c[3].rgb, 1)
static const float threshold = 0.5;
static const float scratches = 1.0;
static const float zoom = 0.28;
static const float TAU = 6.2831853;
static const int TAPS = 12;
float hash(float n)
{
    n = frac(n * 0.1031);
    n *= n + 33.33;
    n *= n + n;
    return frac(n);
}
float lum(float3 c_)
{
    return dot(c_, float3(0.299, 0.587, 0.114));
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float strand(float a, float n, float seed)
{
    float x = frac(a) * n;
    float i = floor(x);
    float lo = hash(gmod(i, n) + seed);
    float hi = hash(gmod(i + 1.0, n) + seed);
    return lerp(lo, hi, smoothstep(0.3, 0.7, x - i));
}
float fine(float r, float n)
{
    return smoothstep(0.004, 0.016, TAU * r / n);
}
float jag(float a, float r)
{
    float spike = strand(a, 23.0, 23.0);
    return 0.75 + 0.6 * spike * spike + lerp(0.15, 0.35 * strand(a, 53.0, 5.0), fine(r, 53.0)) + lerp(0.12, 0.3 * strand(a, 190.0, 11.0), fine(r, 190.0));
}
float star(float r, float R, float j, float slope)
{
    float d = (R * j - r) / sqrt(1.0 + R * R * slope * slope);
    return smoothstep(-0.0015, 0.0015, d) * smoothstep(0.0, 0.004, R);
}
float localLum(float2 q, float2 k, bool incoming)
{
    float2 s = ((float2)(0.0));
    for (int i = 0; i < TAPS; i++)
    {
        float t = 2.39996 * ((float)(i));
        float2 o = 0.16 * sqrt((((float)(i)) + 0.5) / ((float)(TAPS))) * float2(cos(t), sin(t));
        float2 st = mirror((q + o) / k + 0.5);
        float4 c_ = incoming ? getToColor(st) : getFromColor(st);
        s += float2(lum(c_.rgb), 1.0) * c_.a;
    }
    return s.x / max(s.y, 1e-4);
}
float4 drawing(float4 c_, float around, float rough, float4 dark, float4 light)
{
    float t = lerp(threshold, around, 0.35);
    float x = smoothstep(t - 0.02, t + 0.02, lum(c_.rgb) + 0.8 * rough);
    return float4(lerp(lerp(c_.rgb, dark.rgb, (float3)(dark.a)), lerp(c_.rgb, light.rgb, (float3)(light.a)), (float3)(x)), c_.a);
}
float scratch(float a, float r)
{
    float seed = 257.0 * floor(progress * 12.0 + 0.5);
    float ray = 0.45 * strand(a, 240.0, seed) + 0.35 * strand(a, 97.0, seed + 7.0) + 0.2 * strand(a, 31.0, seed + 3.0);
    return scratches * (ray - 0.5) * smoothstep(0.1, 0.7, r);
}
float4 transition(float2 uv)
{
    float2 k = float2(ratio, 1.0);
    float2 p = (uv - 0.5) * k;
    float R = 0.5 * length(k);
    float r = length(p);
    float a = atan2(p.y, p.x + 1e-6) / TAU;
    float reach = 1.5 * R;
    float j = jag(a, r);
    float da = 0.0006 / (r + 0.01);
    float slope = (jag(a + da, r) - j) / (TAU * 0.0006);
    float inked = 1.0 - star(r, reach * (1.0 - smoothstep(0.0, 0.28, progress)), j, slope);
    float swap = star(r, reach * smoothstep(0.41, 0.6, progress), j, slope);
    float color = star(r, reach * smoothstep(0.62, 0.95, progress), j, slope);
    float rough = (inked > 0.0 && swap < 1.0) || (swap > 0.0 && color < 1.0) ? scratch(a, r / R) : 0.0;
    float4 A = ((float4)(0.0));
    float4 B = ((float4)(0.0));
    if (swap < 1.0)
    {
        float2 q = p * (1.0 - zoom * smoothstep(0.0, 0.5, progress));
        A = getFromColor(mirror(q / k + 0.5));
        if (inked > 0.0)
        {
            A = lerp(A, drawing(A, localLum(q, k, false), rough, ink, paper), (float4)(inked));
        }
    }
    if (swap > 0.0)
    {
        float2 q = p * (1.0 - zoom * (1.0 - smoothstep(0.4, 1.0, progress)));
        B = getToColor(mirror(q / k + 0.5));
        if (color < 1.0)
        {
            B = lerp(drawing(B, localLum(q, k, true), rough, accent, paper), B, (float4)(color));
        }
    }
    float4 col = lerp(float4(A.rgb * A.a, A.a), float4(B.rgb * B.a, B.a), (float4)(swap));
    return col.a > 0.0 ? float4(col.rgb / col.a, col.a) : ((float4)(0.0));
}
