// PixelStretch, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(1.0, 0.0);
static const float stretch = 0.45;
static const float chroma = 0.5;
static const float softness = 0.03;
static const float jitter = 0.5;
float hash(float n)
{
    n = frac(n * 0.1031);
    n *= n + 33.33;
    n *= n + n;
    return frac(n);
}
float smax(float x, float y, float k)
{
    float h = max(k - abs(x - y), 0.0) / k;
    return max(x, y) + h * h * k * 0.25;
}
float2 at(float2 uv, float s0, float s, float2 d, float ext)
{
    return clamp(uv + d * (s - s0) * ext, (float2)(0.0), (float2)(1.0));
}
float4 transition(float2 uv)
{
    float2 d = normalize(direction + float2(1e-6, 0.0));
    float ext = abs(d.x) + abs(d.y);
    float s = 0.5 + dot(uv - 0.5, d) / ext;
    float2 n = float2(-d.y, d.x);
    float t = dot((uv - 0.5) * float2(ratio, 1.0), n);
    float row = floor(t * 540.0);
    float clump = floor(t * 60.0);
    float rnd = 0.6 * hash(row + 17.0) + 0.4 * hash(clump + 311.0);
    float p = progress;
    float k = softness + 1e-4;
    float margin = k + 0.002;
    float a = lerp(-margin, 1.0 + margin, lerp(p, p * p * (3.0 - 2.0 * p), 0.5));
    float h = clamp(4.0 * a * (1.0 - a), 0.0, 1.0);
    float len = stretch * h * (1.0 - 0.6 * jitter * rnd);
    float split = 0.02 * chroma * h;
    float4 fr = getFromColor(at(uv, s, smax(s, a + split, k), d, ext));
    float4 fg = getFromColor(at(uv, s, smax(s, a, k), d, ext));
    float4 fb = getFromColor(at(uv, s, smax(s, a - split, k), d, ext));
    float4 streak = float4(fr.r, fg.g, fb.b, fg.a);
    float behind = step(s, a);
    streak.rgb *= 1.0 + 0.06 * jitter * h * (hash(row * 3.0 + 5.0) - 0.5) * behind;
    float w = smoothstep(len - k, len + k, a - s);
    return lerp(streak, getToColor(uv), (float4)(w));
}
