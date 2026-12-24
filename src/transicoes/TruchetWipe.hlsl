// TruchetWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float cells = 8.0;
static const float outline = 0.6;
static const float spread = 0.75;
static const float AA = 0.0012;
static const float LINE = 0.003;
static const float SHADOW = 0.025;
static const float STROKE = 0.08;
float hash12(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float vnoise(float2 v)
{
    float2 i = floor(v);
    float2 f = frac(v);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash12(i), hash12(i + float2(1.0, 0.0)), f.x), lerp(hash12(i + float2(0.0, 1.0)), hash12(i + float2(1.0, 1.0)), f.x), f.y);
}
float4 transition(float2 uv)
{
    float n = max(floor(cells + 0.5), 1.0);
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float2 g = p * n + 0.5;
    float2 cell = floor(g);
    float2 q = frac(g);
    if (hash12(cell + 17.0) > 0.5)
    {
        q.x = 1.0 - q.x;
    }
    float d = min(abs(length(q) - 0.5), abs(length(q - 1.0) - 0.5));
    float T_ = clamp(length(p) / (0.5 * length(float2(ratio, 1.0))) + 0.4 * (vnoise(p * 3.0 + 4.0) - 0.5), 0.0, 1.0);
    float lag = 0.8 * clamp(spread, 0.0, 1.0);
    float s = clamp((progress - lag * T_) / (0.95 - lag), 0.0, 1.0);
    float aa = AA * n;
    float k = clamp((s - 0.25) / 0.75, 0.0, 1.0);
    float w = STROKE * smoothstep(0.0, 0.3, s) + (0.5 + LINE * n + 3.0 * aa - STROKE) * k * k;
    float e = d - w;
    float band = 1.0 - smoothstep(-2.0 * aa, 0.0, e);
    float gap = max(e + aa, 0.0);
    float fall = 1.0 - smoothstep(0.0, SHADOW * n, gap);
    float edge = max(0.8 * (1.0 - smoothstep(LINE * n, LINE * n + 2.0 * aa, gap)), 0.4 * fall * fall);
    float shade = clamp(outline, 0.0, 1.0) * smoothstep(0.0, STROKE, w) * edge;
    float4 a = getFromColor(uv);
    a.rgb *= 1.0 - shade;
    float4 b = getToColor(uv);
    float4 o = lerp(float4(a.rgb * a.a, a.a), float4(b.rgb * b.a, b.a), (float4)(band));
    return o.a > 0.0 ? float4(o.rgb / o.a, o.a) : ((float4)(0.0));
}
