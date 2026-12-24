// FilmLeader, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int count = 3;
static const float wear = 0.5;
static const float4 leaderColor = float4(0.8, 0.78, 0.74, 1.0);
static const float4 inkColor = float4(0.07, 0.07, 0.07, 1.0);
static const float PI = 3.141592653589793;
static const float TAU = 6.283185307179586;
static const float AA = 0.0015;
float hash11(float n)
{
    n = frac(n * 0.1031);
    n *= n + 33.33;
    n *= n + n;
    return frac(n);
}
float hash12(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float segment(float2 p, float2 a, float2 b)
{
    float2 pa = p - a;
    float2 ba = b - a;
    return length(pa - ba * clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0));
}
float arc(float2 p, float2 c_, float r, float mid, float halfAngle)
{
    float2 q = p - c_;
    float t = PI * 0.5 - mid;
    q = float2(q.x * cos(t) - q.y * sin(t), q.x * sin(t) + q.y * cos(t));
    q.x = abs(q.x);
    float2 sc = float2(sin(halfAngle), cos(halfAngle));
    return sc.y * q.x > sc.x * q.y ? length(q - sc * r) : abs(length(q) - r);
}
float numeral(float2 p, float n)
{
    float w = 0.14;
    float top = 1.0 - w;
    float bottom = -1.0 + w;
    if (n < 1.5)
    {
        return min(segment(p, float2(0.08, bottom), float2(0.08, top)), segment(p, float2(0.08, top), float2(-0.32, 0.62)));
    }
    if (n < 2.5)
    {
        float d = arc(p, float2(0.0, 0.42), 0.44, 1.05, 1.75);
        d = min(d, segment(p, float2(0.337, 0.137), float2(-0.46, bottom)));
        return min(d, segment(p, float2(-0.46, bottom), float2(0.5, bottom)));
    }
    if (n < 3.5)
    {
        float d = arc(p, float2(0.0, 0.47), 0.40, 0.6, 2.35);
        return min(d, arc(p, float2(0.0, -0.42), 0.46, -0.6, 2.35));
    }
    if (n < 4.5)
    {
        float d = segment(p, float2(0.26, bottom), float2(0.26, top));
        d = min(d, segment(p, float2(0.26, top), float2(-0.52, -0.36)));
        return min(d, segment(p, float2(-0.52, -0.36), float2(0.56, -0.36)));
    }
    float d = segment(p, float2(-0.36, top), float2(0.46, top));
    d = min(d, segment(p, float2(-0.36, top), float2(-0.40, 0.06)));
    return min(d, arc(p, float2(0.0, -0.40), 0.52, -0.09, 2.5));
}
float3 leaderFrame(float2 q, float n, float px)
{
    float tone = gmod(n, 2.0) < 0.5 ? 0.86 : 1.0;
    float3 c_ = leaderColor.rgb * tone;
    float r = length(q);
    float aa = AA * px;
    float ink = 1.0 - smoothstep(0.003 - aa, 0.003 + aa, abs(r - 0.31));
    ink = max(ink, 1.0 - smoothstep(0.0045 - aa, 0.0045 + aa, abs(r - 0.37)));
    ink = max(ink, 1.0 - smoothstep(0.0015 - aa, 0.0015 + aa, min(abs(q.x), abs(q.y))));
    float d = numeral(q / 0.21, n) * 0.21 - 0.031;
    float num = 1.0 - smoothstep(-aa, aa, d);
    float disc = 1.0 - smoothstep(0.31 - 0.003 - aa, 0.31 - 0.003, r);
    ink = max(ink * (1.0 - disc), num);
    c_ *= 1.0 + 0.06 * disc;
    return lerp(c_, inkColor.rgb, (float3)(ink * inkColor.a));
}
float4 transition(float2 uv)
{
    float4 from = getFromColor(uv);
    float4 to = getToColor(uv);
    float n = clamp(((float)(count)), 1.0, 5.0);
    float sweeps = n + 1.0;
    float e = progress - 0.35 * sin(TAU * progress) / TAU;
    float t = e * sweeps;
    float k = min(floor(t), sweeps - 1.0);
    float f = t - k;
    float frame = floor(progress * 12.0 * sweeps);
    float weave = wear * 0.0015;
    float2 jitter = float2(hash11(frame * 1.3 + 0.7) - 0.5, hash11(frame * 2.1 + 5.3) - 0.5) * weave;
    float s = min(ratio, 1.0);
    float2 p = float2((uv.x - 0.5) * ratio, uv.y - 0.5);
    float2 q = (p + jitter) / s;
    float px = 1.0 / s;
    float ha = f * TAU;
    float2 dir = float2(sin(ha), cos(ha));
    float along = dot(p, dir);
    float across = dot(p, float2(-dir.y, dir.x));
    float dWedge = f <= 0.5 ? min(p.x, across) : max(p.x, across);
    dWedge += AA * (smoothstep(0.9, 1.0, f) - 1.0 + smoothstep(0.0, 0.1, f));
    float behind = clamp(dWedge / AA + 0.5, 0.0, 1.0);
    float ahead = k;
    float swept = k + 1.0;
    bool aheadLeader = ahead > 0.5;
    bool sweptLeader = swept < sweeps - 0.5;
    float ang = dot(p, p) > 0.0 ? frac(atan2(p.x, p.y) / TAU + 1.0) : 0.0;
    float nearCenter = smoothstep(0.0, 0.05, length(p) / s);
    float3 aheadColor = from.rgb;
    float aheadAlpha = from.a;
    if (behind < 1.0 && aheadLeader)
    {
        aheadColor = leaderFrame(q, n - ahead + 1.0, px) * (1.0 - 0.18 * exp(-(f + 1.0 - ang) * TAU * 2.5) * nearCenter);
        aheadAlpha = leaderColor.a;
    }
    float3 sweptColor = to.rgb;
    float sweptAlpha = to.a;
    if (behind > 0.0 && sweptLeader)
    {
        sweptColor = leaderFrame(q, n - swept + 1.0, px) * (1.0 - 0.18 * exp(-max(f - ang, 0.0) * TAU * 2.5) * nearCenter);
        sweptAlpha = leaderColor.a;
    }
    float3 c_ = lerp(aheadColor, sweptColor, (float3)(behind));
    float a = lerp(aheadAlpha, sweptAlpha, behind);
    float onLeader = lerp(aheadLeader ? 1.0 : 0.0, sweptLeader ? 1.0 : 0.0, behind);
    float env = smoothstep(0.0, 0.1, progress) * (1.0 - smoothstep(0.9, 1.0, progress));
    float amount = wear * lerp(0.35 * env, 1.0, onLeader);
    float2 cell = floor(uv * float2(ratio, 1.0) * 300.0);
    c_ += (hash12(cell + frame * 37.0) - 0.5) * 0.09 * amount;
    for (int i = 0; i < 4; i++)
    {
        float fi = ((float)(i));
        float seg = floor(frame / 3.0);
        float on = step(0.45, hash11(seg * 7.0 + fi * 13.0 + 1.0));
        float x = hash11(fi * 3.7 + 2.0) + 0.04 * (hash11(seg + fi * 5.1) - 0.5);
        float dx = abs(uv.x - x) * ratio;
        float line_ = 1.0 - smoothstep(0.0, 0.0008 + AA * 0.5, dx);
        float fade = 0.6 + 0.4 * sin(uv.y * (5.0 + fi) + fi * 2.0 + seg);
        c_ = lerp(c_, ((float3)(1.0)), (float3)(line_ * on * fade * 0.55 * amount));
    }
    float2 grid = float2(9.0, 6.0);
    float2 dc = floor(uv * grid);
    float h = hash12(dc + frame * 17.0);
    float2 center = (dc + 0.2 + 0.6 * float2(h, hash12(dc.yx + frame * 11.0 + 3.0))) / grid;
    float speck = 1.0 - smoothstep(0.0015, 0.0015 + AA, length((uv - center) * float2(ratio, 1.0)) - 0.002 * h);
    c_ *= 1.0 - speck * step(0.9, h) * 0.85 * amount;
    float lamp = 1.0 - 0.06 * (hash11(frame + 0.5) - 0.5) * wear;
    lamp *= 1.0 - 0.35 * smoothstep(0.35, 0.95, length(q));
    c_ *= lerp(1.0, lamp, onLeader);
    float handOn = smoothstep(0.0, 0.03, progress) * (1.0 - smoothstep(0.97, 1.0, progress));
    float handW = 0.0022 * s;
    float hand = (1.0 - smoothstep(handW - AA, handW + AA, abs(across))) * step(0.0, along);
    float shadow = exp(-max(across, 0.0) / (0.012 * s)) * step(0.0, across) * step(0.0, along) * 0.35;
    c_ *= 1.0 - shadow * handOn;
    c_ = lerp(c_, inkColor.rgb, (float3)(hand * handOn * inkColor.a));
    a = lerp(a, max(a, inkColor.a), hand * handOn);
    return float4(clamp(c_, (float3)(0.0), (float3)(1.0)), a);
}
