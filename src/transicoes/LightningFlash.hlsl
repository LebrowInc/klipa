// LightningFlash, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int bolts = 2;
static const float strike = 0.55;
static const float seed = 0.0;
static const float3 color = float3(0.75, 0.85, 1.0);
static const float glow = 0.5;
static const int flashes = 3;
static const float LEADER = 0.3;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float jag(float s, float k)
{
    float i = floor(s);
    return lerp(hash(float2(i, k)), hash(float2(i + 1.0, k)), frac(s)) - 0.5;
}
float zigzag(float y, float k)
{
    return min(ratio, 1.0) * (0.15 * jag(y * 5.0, k) + 0.06 * jag(y * 13.0, k + 1.0) + 0.03 * jag(y * 31.0, k + 2.0) + 0.012 * jag(y * 67.0, k + 3.0));
}
float boltX(float y, float x0, float x1, float y1, float z0, float z1, float k)
{
    float t = (1.0 - y) / (1.0 - y1);
    return lerp(x0 - z0, x1 - z1, t) + zigzag(y, k);
}
float branchX(float y, float xb, float yb, float zb, float dir, float k)
{
    return xb + dir * (yb - y) + 0.6 * (zigzag(y, k) - zb);
}
float curveDist(float2 q, float x, float slope, float outside)
{
    float dx = abs(q.x - x);
    float d = dx * lerp(rsqrt(1.0 + slope * slope), 1.0, smoothstep(0.0, 0.08, dx));
    return length(float2(d, max(outside, 0.0)));
}
float pulse(float p, float t0_, float hold, float decay)
{
    float x = p - t0_;
    if (x < 0.0)
    {
        return smoothstep(-0.012, 0.0, x);
    }
    return exp(-max(x - hold, 0.0) / decay);
}
float4 transition(float2 uv)
{
    float p = progress;
    float2 q = float2(uv.x * ratio, uv.y);
    float k0 = floor(seed) * 61.0;
    int nb = bolts < 1 ? 1 : (bolts > 3 ? 3 : bolts);
    int nf = flashes < 1 ? 1 : (flashes > 4 ? 4 : flashes);
    int cut = nf > 1 ? 1 : 0;
    float flash = 0.0;
    float lit_ = 0.0;
    float tCut = LEADER;
    float tLast = LEADER;
    float t = LEADER;
    for (int i = 0; i < 4; i++)
    {
        if (i < nf)
        {
            bool isCut = i == cut;
            float amp = isCut ? 1.0 : (i < cut ? 0.55 : 0.7 * pow(0.75, ((float)(i - cut - 1))));
            float s = amp * pulse(p, t, isCut ? 0.025 : 0.004, isCut ? 0.03 : 0.022);
            flash = max(flash, s);
            lit_ = max(lit_, pulse(p, t, 0.01, 0.045));
            if (isCut)
            {
                tCut = t;
            }
            tLast = t;
            t += (isCut ? 0.12 : 0.08) + 0.04 * hash(float2(((float)(i)), k0 + 5.0));
        }
    }
    float stutter = lerp(0.7, 1.0, hash(float2(floor(p * 70.0), k0 + 9.0)));
    flash *= stutter;
    float whiteout = pulse(p, tCut, 0.025, 0.02);
    float tail = p > tLast ? exp(-(p - tLast) / 0.1) * smoothstep(0.03, 0.06, p - tLast) : 0.0;
    flash = max(flash, 0.35 * tail * step(0.45, hash(float2(floor(p * 40.0), k0 + 13.0))));
    float grow = clamp(p / LEADER, 0.0, 1.0);
    grow = (floor(grow * 7.0) + smoothstep(0.0, 1.0, frac(grow * 7.0))) / 7.0;
    float faint = 0.5 * lerp(0.6, 1.0, hash(float2(floor(p * 50.0), k0 + 11.0)));
    float boltLight = p < LEADER ? faint * smoothstep(0.0, 0.06, p) : max(lit_ * stutter, faint * exp(-(p - LEADER) / 0.12));
    boltLight = max(boltLight, 0.6 * flash * tail);
    boltLight *= 1.0 - smoothstep(tLast + 0.1, tLast + 0.3, p);
    float core = 0.0;
    float halo = 0.0;
    float near = 10.0;
    bool lightsOn = boltLight > 0.0 || flash > 0.0;
    for (int b = 0; b < 3; b++)
    {
        if (b < nb && lightsOn)
        {
            float fb = ((float)(b));
            float kb = k0 + fb * 17.0;
            float x1 = strike * ratio;
            float y1 = -0.05;
            float bright = 1.0;
            if (b > 0)
            {
                float roomy = strike < 0.5 ? 1.0 : -1.0;
                bool cramped = min(strike, 1.0 - strike) < 0.25;
                float side = b == 1 || cramped ? roomy : -roomy;
                float dist = b == 2 && cramped ? 0.5 : 0.22;
                x1 = clamp(x1 + side * ratio * (dist + 0.12 * hash(float2(fb, kb))), 0.08 * ratio, 0.92 * ratio);
                y1 = 0.25 + 0.25 * hash(float2(fb, kb + 1.0));
                bright = 0.7;
            }
            float x0 = clamp(x1 + (hash(float2(fb, kb + 2.0)) - 0.5) * 0.5 * min(ratio, 1.0), 0.1 * ratio, 0.9 * ratio);
            float tip = lerp(1.02, y1, grow);
            float e = 0.01;
            float z0 = zigzag(1.0, kb);
            float z1 = zigzag(y1, kb);
            float x = boltX(q.y, x0, x1, y1, z0, z1, kb);
            float slope = (boltX(q.y + e, x0, x1, y1, z0, z1, kb) - boltX(q.y - e, x0, x1, y1, z0, z1, kb)) / (2.0 * e);
            float d = curveDist(q, x, slope, max(max(y1, tip) - q.y, q.y - 1.05));
            near = min(near, d);
            float w = 0.003 * lerp(1.0, 0.7, fb / 2.0);
            core += bright * exp(-d * d / (w * w));
            halo += bright * (0.7 * exp(-d * 24.0) + 0.25 * exp(-d * 6.0));
            for (int j = 0; j < 3; j++)
            {
                float fj = ((float)(j));
                float kj = kb + 3.0 + fj * 5.0;
                float tb = 0.12 + 0.2 * fj + 0.15 * hash(float2(fj, kj));
                float yb = lerp(1.0, y1, tb);
                float len = (0.3 + 0.25 * hash(float2(fj, kj + 1.0))) * (1.0 - tb) * (1.0 - y1);
                float dir = (j == 1 ? -1.0 : 1.0) * (0.2 + 0.45 * hash(float2(fj, kj + 2.0))) * min(ratio, 1.0);
                float xb = boltX(yb, x0, x1, y1, z0, z1, kb);
                float zb = zigzag(yb, kj);
                float bx = branchX(q.y, xb, yb, zb, dir, kj);
                float bs = (branchX(q.y + e, xb, yb, zb, dir, kj) - branchX(q.y - e, xb, yb, zb, dir, kj)) / (2.0 * e);
                float bd = curveDist(q, bx, bs, max(max(yb - len, tip) - q.y, q.y - yb));
                near = min(near, bd);
                float along = clamp((yb - q.y) / len, 0.0, 1.0);
                float fade = bright * (1.0 - 0.8 * along);
                float bw = w * lerp(0.8, 0.4, along);
                core += fade * exp(-bd * bd / (bw * bw));
                halo += fade * 0.6 * (0.7 * exp(-bd * 24.0) + 0.25 * exp(-bd * 6.0));
            }
        }
    }
    float m = smoothstep(tCut, tCut + 0.025, p);
    float4 c_ = ((float4)(0.0));
    if (m < 1.0)
    {
        float4 a = getFromColor(uv);
        c_ += (1.0 - m) * float4(a.rgb * a.a, a.a);
    }
    if (m > 0.0)
    {
        float4 a = getToColor(uv);
        c_ += m * float4(a.rgb * a.a, a.a);
    }
    if (c_.a <= 0.0)
    {
        return ((float4)(0.0));
    }
    float3 col = c_.rgb / c_.a;
    float live = smoothstep(0.0, 0.03, p) * (1.0 - smoothstep(0.85, 1.0, p));
    float dim = 0.4 * smoothstep(0.0, LEADER, p) * (1.0 - smoothstep(tCut, tLast + 0.15, p));
    float f = flash * lerp(0.6 + 0.4 * exp(-near * 4.0), 1.0, smoothstep(0.6, 1.0, flash));
    col *= 1.0 - dim * live;
    col = col * (1.0 + 2.5 * f * live) + color * (1.1 * f * live);
    float g = 0.4 + 1.2 * glow;
    float3 light = lerp(color, ((float3)(1.0)), (float3)(0.75)) * min(core, 1.5) * 1.6 + color * g * halo;
    col += light * boltLight * live;
    col = lerp(col, ((float3)(1.0)), (float3)(0.92 * whiteout * live));
    return float4(clamp(col, (float3)(0.0), (float3)(1.0)), c_.a);
}
