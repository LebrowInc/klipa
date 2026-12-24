// LiquidFill, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(0.0, 1.0);
static const float amplitude = 0.06;
static const float waves = 1.5;
static const float4 highlight = float4(1.0, 1.0, 1.0, 0.8);
static const float refraction = 0.03;
static const float bubbles = 0.5;
static const float PI = 3.141592653589793;
static const float AA = 0.0015;
static const float LINE = 0.006;
static const float CELL = 0.08;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float surface(float x, float t)
{
    float k = PI * max(waves, 0.01);
    return 0.6 * sin(k * x + 0.5 * PI) * cos(2.0 * PI * 1.3 * t) + 0.4 * sin(1.7 * k * x - 9.0 * t + 1.3);
}
float4 transition(float2 uv)
{
    float4 a = getFromColor(uv);
    float2 dir = length(direction) > 0.0 ? normalize(direction) : float2(0.0, 1.0);
    float2 across = float2(-dir.y, dir.x);
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float e = 0.5 * (abs(dir.x) * ratio + abs(dir.y));
    float w = 0.5 * (abs(dir.y) * ratio + abs(dir.x));
    float d = dot(p, dir);
    float x = dot(p, across);
    float t = progress;
    float stir = sin(PI * t);
    float amp = max(amplitude, 0.0) * (0.35 + 0.65 * stir);
    float margin = max(amplitude, 0.0) + 2.0 * LINE + AA;
    float mean = lerp(-e - margin, e + margin, lerp(t, t * t * (3.0 - 2.0 * t), 0.5));
    float level = mean + amp * surface(x / w, t);
    float depth = level - d;
    float m = smoothstep(-AA, AA, depth);
    float bend = refraction * stir * exp(-max(depth, 0.0) / 0.06);
    float2 offset = bend * (dir * sin(18.0 * x - 7.0 * t) + across * cos(13.0 * x + 5.0 * t));
    float4 b = getToColor(clamp(uv + offset / float2(ratio, 1.0), (float2)(0.0), (float2)(1.0)));
    float glow = 0.0;
    float rise = mean + 0.5 * t;
    float2 bq = float2(x, d - rise) / CELL;
    float2 cell = floor(bq);
    float hs = hash(cell + 7.1);
    float r = (0.12 + 0.18 * hash(cell + 3.7)) * stir;
    float px = AA / CELL;
    if (hs < bubbles * 0.6 && r > px)
    {
        float2 c_ = cell + 0.5 + (0.42 - r - px) * (float2(hash(cell + 1.3), hash(cell + 9.4)) * 2.0 - 1.0);
        c_.x += 0.08 * sin(6.0 * t + 6.28 * hs);
        float dist = length(bq - c_);
        float rim = smoothstep(0.7 * r - px, 0.7 * r + px, dist) * (1.0 - smoothstep(r - px, r + px, dist));
        float glint = 1.0 - smoothstep(0.25 * r - px, 0.25 * r + px, length(bq - c_ - 0.45 * r * float2(-0.7, 0.7)));
        glow = max(rim * 0.6, glint) * smoothstep(0.0, 0.05, depth) * stir;
    }
    float line_ = 1.0 - smoothstep(LINE - AA, LINE + AA, abs(depth - LINE));
    line_ += 0.35 * stir * exp(-max(depth, 0.0) / 0.03) * m;
    float light = highlight.a * clamp(max(line_, glow), 0.0, 1.0) * (0.4 + 0.6 * stir);
    b.rgb = lerp(b.rgb, highlight.rgb, (float3)(light));
    float4 c_ = lerp(float4(a.rgb * a.a, a.a), float4(b.rgb * b.a, b.a), (float4)(m));
    return c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a) : ((float4)(0.0));
}
