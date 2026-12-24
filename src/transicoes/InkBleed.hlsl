// InkBleed, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float drops = 4.0;
static const float tendrils = 0.7;
static const float rim = 0.5;
static const float seed = 3.0;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float vnoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash(i), hash(i + float2(1.0, 0.0)), f.x), lerp(hash(i + float2(0.0, 1.0)), hash(i + float2(1.0, 1.0)), f.x), f.y);
}
float fbm(float2 p)
{
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 4; i++)
    {
        v += a * vnoise(p);
        p = mul(p, float2x2(1.6, 1.2, -1.2, 1.6)) + 7.3;
        a *= 0.5;
    }
    return v / 0.9375;
}
float2 fold(float2 p)
{
    return 1.0 - abs(1.0 - gmod(p, (float2)(2.0)));
}
float4 transition(float2 uv)
{
    float p = progress;
    float2 q = float2(uv.x * ratio, uv.y);
    float2 o = float2(seed * 3.1, seed * 1.7);
    float2 sq = q * 2.2 + o;
    float2 w1 = float2(fbm(sq + float2(0.0, 0.6 * p)), fbm(sq + float2(5.2, 1.3) - float2(0.5 * p, 0.0)));
    float2 w2 = float2(fbm(sq + 3.0 * w1 + float2(1.7, 9.2)), fbm(sq + 3.0 * w1 + float2(8.3, 2.8)));
    float swirl = fbm(sq * 0.8 + 2.5 * w2) - 0.5;
    float2 flow = w2 - 0.5;
    float amp = 0.05 + 0.35 * tendrils;
    float n = clamp(floor(drops + 0.5), 1.0, 8.0);
    float rimW = 0.1;
    float feather = 0.05;
    float margin = 1.2 * amp + rimW + 0.08;
    float f = -1e3;
    float fs = -1e3;
    for (int i = 0; i < 8; i++)
    {
        float fi = ((float)(i));
        if (fi < n)
        {
            float2 hs = float2(fi * 7.13 + seed, fi * 3.71 - seed);
            float2 c_ = float2(lerp(0.15, 0.85, hash(hs)) * ratio, lerp(0.15, 0.85, hash(hs + 19.7)));
            float start = 0.2 * fi / n;
            float s = clamp((p - start) / (1.0 - start), 0.0, 1.0);
            float2 m = max(c_, float2(ratio, 1.0) - c_);
            float far = length(m) + margin;
            float s3 = s * s * s;
            float r = (far + 0.02) * s * (0.35 + 0.65 * s3 * s3) - 0.02;
            float reach = amp * min(1.0, max(r, 0.0) * 5.0);
            float g = r - length(q - c_ + 1.3 * reach * flow) + reach * 0.9 * swirl;
            f = max(f, g);
            fs = max(fs, g - 0.15 * (1.0 - min(1.0, s * 12.0)));
        }
    }
    float aa = 0.003;
    float inside = smoothstep(-aa, aa, f);
    float wisp = 1.0 - smoothstep(0.0, 0.08, abs(fbm(sq * 2.0 + 5.0 * w2) - 0.5));
    float soft = smoothstep(-feather, 0.0, fs) * (0.35 + 0.4 * wisp);
    float haze = 0.35 * wisp * (1.0 - smoothstep(0.0, 0.1, -fs));
    float cover = max(inside, max(soft, haze));
    float edge = 1.0 - smoothstep(0.0, rimW, f);
    float4 to = getToColor(fold(uv - 0.015 * edge * flow / float2(ratio, 1.0)));
    to.rgb = lerp(to.rgb, to.rgb * to.rgb * 0.7, (float3)(rim * edge));
    return lerp(getFromColor(uv), to, (float4)(cover));
}
