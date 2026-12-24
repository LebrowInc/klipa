// WarpSpeed, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 center = float2(0.5, 0.5);
static const float streaks = 160.0;
static const float4 streakColor = float4(0.78, 0.88, 1.0, 1.0);
static const float strength = 0.6;
static const float flash = 0.5;
static const float PI = 3.141592653589793;
static const int TAPS = 12;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float stars(float a, float r, float n, float layer, float travel, float speed, float reach)
{
    float cell = floor(a * n);
    float h1 = hash(float2(cell, layer));
    float h2 = hash(float2(cell, layer + 17.0));
    float h3 = hash(float2(cell, layer + 31.0));
    float life = frac(h1 + travel * (0.6 + 0.8 * h2));
    float head = reach * (0.05 + 1.05 * pow(life, 1.4));
    float tail = head * (1.0 - min(0.9, speed * (0.15 + 0.5 * h3)));
    float along = clamp((r - tail) / max(head - tail, 1e-4), 0.0, 1.0);
    float inside = step(tail, r) * (1.0 - smoothstep(head - 0.006, head, r));
    float profile = inside * along * along;
    float f = frac(a * n);
    float cellWidth = 2.0 * PI * r / n;
    float offset = 0.3 + 0.4 * h3;
    float across = (f - offset) * cellWidth;
    float width = min(0.0014 + 0.002 * r / reach, 0.15 * cellWidth);
    float x = across * across / (width * width);
    float line_ = (exp(-x) + 0.25 * exp(-x / 9.0)) * smoothstep(0.0, 0.2, min(f, 1.0 - f));
    float fade = smoothstep(0.0, 0.2, life) * (1.0 - smoothstep(0.9, 1.0, life));
    return profile * line_ * fade * (0.4 + 0.6 * h2) * step(0.25, hash(float2(cell, layer + 43.0)));
}
float4 smear(float2 uv, float k, float b, float jitter, bool incoming)
{
    if (b <= 0.0 && k >= 1.0)
    {
        float4 c_ = incoming ? getToColor(uv) : getFromColor(uv);
        return float4(c_.rgb * c_.a, c_.a);
    }
    float4 sum = ((float4)(0.0));
    for (int i = 0; i < TAPS; i++)
    {
        float s = k * (1.0 - b * (((float)(i)) + jitter) / ((float)(TAPS)));
        float2 q = center + (uv - center) * s;
        float4 c_ = incoming ? getToColor(q) : getFromColor(q);
        sum += float4(c_.rgb * c_.a, c_.a);
    }
    return sum / ((float)(TAPS));
}
float4 transition(float2 uv)
{
    float p = progress;
    float2 aspect = float2(ratio, 1.0);
    float2 d = (uv - center) * aspect;
    float r = length(d);
    float a = atan2(d.y, d.x + 1e-6) / (2.0 * PI) + 0.5;
    float2 far = max(center, 1.0 - center) * aspect;
    float reach = length(far);
    float speed = sin(PI * p);
    speed *= speed;
    float travel = 3.0 * (p - sin(2.0 * PI * p) / (2.0 * PI));
    float jitter = hash(floor(uv * aspect * 997.0));
    float goOut = smoothstep(0.0, 0.55, p);
    float goIn = 1.0 - smoothstep(0.45, 1.0, p);
    float soft = 0.35 * reach;
    float edge = lerp(-soft, reach + soft, smoothstep(0.42, 0.78, p));
    float m = 1.0 - smoothstep(edge - soft, edge, r);
    float4 before = ((float4)(0.0));
    float4 after = ((float4)(0.0));
    if (m < 1.0)
    {
        before = smear(uv, 1.0 - 0.3 * strength * goOut * goOut, 0.6 * strength * goOut, jitter, false);
    }
    if (m > 0.0)
    {
        after = smear(uv, 1.0 - 0.3 * strength * goIn * goIn, 0.6 * strength * goIn, jitter, true);
    }
    float4 c_ = lerp(before, after, (float4)(m));
    float dark = p < 0.5 ? speed : speed * speed * speed;
    c_.rgb *= 1.0 - 0.65 * (0.5 + 0.5 * strength) * dark;
    float n = max(floor(streaks), 1.0);
    float len = speed * (0.5 + 1.5 * strength);
    float s = stars(a, r, n, 1.0, travel, len, reach);
    s += stars(frac(a + 0.37), r, max(floor(n * 0.71), 1.0), 2.0, travel * 1.3, len, reach);
    float core = r / (0.35 * reach);
    float peak = (p - 0.5) * 9.0;
    float glow = flash * exp(-peak * peak) * speed * (0.35 + 0.9 * exp(-core * core));
    float3 light = streakColor.rgb * streakColor.a * (2.2 * s * speed + glow);
    return c_.a > 0.0 ? float4(clamp(c_.rgb / c_.a + light, (float3)(0.0), (float3)(1.0)), c_.a) : ((float4)(0.0));
}
