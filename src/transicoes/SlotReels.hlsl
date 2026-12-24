// SlotReels, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int reels = 5;
static const float blur = 0.6;
static const float stagger = 0.45;
static const float bounce = 0.5;
static const float4 separator = float4(0.04, 0.04, 0.05, 1.0);
static const float PI = 3.141592653589793;
static const float ARC = 1.15;
static const float SETTLE = 0.1;
static const float LINE = 0.006;
static const float EDGE = 0.0015;
float stopTime(float i, float n)
{
    float order = n > 1.0 ? i / (n - 1.0) : 1.0;
    return (1.0 - SETTLE) * (1.0 - clamp(stagger, 0.0, 0.9) * (1.0 - order));
}
float reelOffset(float t, float stopT, float turns)
{
    float amp = 0.07 * bounce;
    float v1 = amp * PI * stopT / (turns * SETTLE);
    float u = clamp(t / stopT, 0.0, 1.0);
    float g = u * u * (3.0 - 2.0 * u) + v1 * (u * u * u - u * u);
    float b = clamp((t - stopT) / SETTLE, 0.0, 1.0);
    return turns * g + amp * sin(PI * b) * (1.0 - b) * (1.0 - b);
}
float reelSpeed(float t, float stopT, float turns)
{
    float amp = 0.07 * bounce;
    float v1 = amp * PI * stopT / (turns * SETTLE);
    if (t < stopT)
    {
        float u = max(t / stopT, 0.0);
        return turns * (6.0 * u * (1.0 - u) + v1 * u * (3.0 * u - 2.0)) / stopT;
    }
    float b = min((t - stopT) / SETTLE, 1.0);
    return amp * (1.0 - b) * (PI * cos(PI * b) * (1.0 - b) - 2.0 * sin(PI * b)) / SETTLE;
}
float4 transition(float2 uv)
{
    float n = max(((float)(reels)), 1.0);
    float i = min(floor(uv.x * n), n - 1.0);
    float lx = uv.x * n - i;
    float stopT = stopTime(i, n);
    float turns = 2.0 * floor(stopT * 4.0) + 1.0;
    float drum = smoothstep(0.0, 0.12, progress) * (1.0 - smoothstep(stopT, stopT + SETTLE, progress));
    float y = 2.0 * uv.y - 1.0;
    float theta = asin(clamp(y * sin(ARC), -1.0, 1.0));
    float v = lerp(uv.y, 0.5 + theta / (2.0 * ARC), drum);
    float depth = (1.0 - cos(theta)) * drum;
    float px = 0.5 + (lx - 0.5) * (1.0 + 0.2 * depth);
    float off = reelOffset(progress, stopT, turns) - turns;
    float speed = abs(reelSpeed(progress, stopT, turns));
    float spread = blur * min(speed * 0.02, 0.22) * drum;
    float4 c_ = ((float4)(0.0));
    float wsum = 0.0;
    for (int k = 0; k < 8; k++)
    {
        float f = ((float)(k)) / 7.0 - 0.5;
        float w = 1.0 - abs(f);
        float vv = v + off + spread * f;
        float seg = floor(vv);
        float2 q = float2((i + clamp(px, 0.0, 1.0)) / n, vv - seg);
        float4 s = gmod(seg, 2.0) < 0.5 ? getToColor(q) : getFromColor(q);
        s.rgb *= 1.0 - 0.6 * drum * (1.0 - y * y) * (1.0 - smoothstep(0.0, 0.02, min(q.y, 1.0 - q.y)));
        c_ += w * s;
        wsum += w;
        if (spread < 1e-4)
        {
            break;
        }
    }
    c_ /= wsum;
    float facing = cos(theta);
    c_.rgb *= lerp(1.0, 0.25 + 0.75 * facing * facing, drum);
    c_.rgb += drum * 0.07 * c_.a * exp(-12.0 * (y - 0.3) * (y - 0.3));
    float env = smoothstep(0.0, 0.1, progress) * (1.0 - smoothstep(0.9, 1.0, progress));
    float reelW = ratio / n;
    float persp = reelW / (1.0 + 0.2 * depth);
    float dSide = min(px, 1.0 - px) * persp;
    float dInner = min(i > 0.5 ? px : 2.0, i < n - 1.5 ? 1.0 - px : 2.0) * persp;
    float line_ = 1.0 - smoothstep(0.5 * LINE - EDGE, 0.5 * LINE + EDGE, dInner);
    float outside = 1.0 - smoothstep(-EDGE, 0.0, dSide);
    c_.rgb *= 1.0 - 0.35 * env * (1.0 - smoothstep(0.0, 0.03 * reelW + LINE, dInner));
    return lerp(c_, separator, (float4)(max(line_ * env, outside)));
}
