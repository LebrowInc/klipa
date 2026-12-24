// VhsTracking, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int bands = 3;
static const float noise_ = 0.6;
static const float bleed = 0.5;
static const float wobble = 0.5;
static const float LINES = 220.0;
static const float FRAMES = 40.0;
static const float BAND = 0.11;
static const float STRIP = 0.06;
static const int TAPS = 6;
float hash12(float2 v)
{
    float3 v3 = frac(((float3)(v.xyx)) * 0.1031);
    v3 += dot(v3, v3.yzx + 33.33);
    return frac((v3.x + v3.y) * v3.z);
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float4 tape(float2 p, bool fresh)
{
    p = mirror(p);
    float4 c_ = fresh ? getToColor(p) : getFromColor(p);
    return float4(c_.rgb * c_.a, c_.a);
}
float luma(float3 c_)
{
    return dot(c_, float3(0.299, 0.587, 0.114));
}
float bandDensity(float y, float c_, float w, float jitter)
{
    float d = abs(y - c_) / w + 0.35 * jitter;
    return 1.0 - smoothstep(0.0, 1.0, d);
}
float4 transition(float2 uv)
{
    float h = clamp(2.5 * (1.0 - abs(2.0 * progress - 1.0)), 0.0, 1.0);
    float env = h * h * (3.0 - 2.0 * h);
    float f = clamp(1.0 - abs(progress - 0.5) / 0.04, 0.0, 1.0);
    float flash = f * f * (3.0 - 2.0 * f);
    float frame = floor(progress * FRAMES);
    float line_ = floor(uv.y * LINES);
    float jitter = hash12(float2(line_, frame + 7.0)) - 0.5;
    float c0 = lerp(1.0 + 1.2 * BAND, -1.2 * BAND, progress);
    bool fresh = uv.y > c0 + 0.8 * BAND * jitter;
    float dens = bandDensity(uv.y, c0, BAND, jitter);
    float tear = 1.0 - smoothstep(0.0, 1.0, abs(uv.y - c0) / (2.5 * BAND));
    for (int i = 1; i < 4; i++)
    {
        if (i < bands)
        {
            float k = ((float)(i));
            float w = BAND * (0.35 + 0.2 * hash12(float2(k, 3.0)));
            float speed = 1.3 + 0.9 * k;
            float cy = -w + (1.0 + 2.0 * w) * frac(hash12(float2(k, 5.0)) - speed * progress);
            dens = max(dens, 0.6 * bandDensity(uv.y, cy, w, jitter));
            tear = max(tear, 0.5 * (1.0 - smoothstep(0.0, 1.0, abs(uv.y - cy) / (2.5 * w))));
        }
    }
    dens *= env;
    tear *= env;
    float rowTear = hash12(float2(floor(uv.y * LINES * 0.5), frame + 31.0)) - 0.5;
    float dx = wobble * env * (0.006 * sin(uv.y * 7.0 + progress * 23.0) + 0.004 * jitter);
    dx += (0.3 + 0.7 * noise_) * tear * 0.18 * rowTear;
    float strip = env * (1.0 - smoothstep(0.0, STRIP, uv.y));
    dx += strip * (0.03 + 0.06 * (1.0 - uv.y / STRIP)) * (0.6 + 0.8 * hash12(float2(frame, 41.0)));
    float2 q = float2(uv.x + dx, uv.y);
    float4 c_ = tape(q, fresh);
    if (c_.a <= 0.0)
    {
        return ((float4)(0.0));
    }
    float len = bleed * (0.02 + 0.05 * dens) * env;
    float4 avg = c_;
    if (len > 0.0)
    {
        avg = ((float4)(0.0));
        for (int i = 0; i < TAPS; i++)
        {
            float u = (((float)(i)) + 0.5) / ((float)(TAPS));
            avg += tape(q - float2(len * (0.4 + u), 0.0), fresh);
        }
        avg /= ((float)(TAPS));
    }
    float3 chroma = (avg.rgb - luma(avg.rgb)) / max(avg.a, 1e-5);
    float3 rgb = luma(c_.rgb) + chroma * c_.a;
    rgb = lerp(rgb, ((float3)(luma(rgb))), (float3)(0.6 * dens));
    float2 cell = float2(floor(uv.x * LINES * 0.3 * ratio + 40.0 * jitter), line_);
    float n = hash12(cell + frame * float2(37.0, 17.0));
    float amount = clamp(noise_ * max(1.3 * dens, 0.8 * strip) + 0.35 * flash, 0.0, 1.0);
    float snow = amount > 0.0 ? smoothstep(1.0 - amount, 1.0 - 0.6 * amount, n) : 0.0;
    snow *= 0.55 + 0.45 * hash12(cell.yx + frame);
    float g = hash12(float2(floor(uv.x * LINES * ratio), line_) + frame * float2(13.0, 29.0));
    snow = max(snow, amount > 0.0 ? 0.7 * smoothstep(1.0 - 0.4 * amount, 1.0, g) : 0.0);
    float dark = g < 0.1 * amount ? min(10.0 * amount, 1.0) : 0.0;
    float group = floor(uv.y * LINES / 3.0);
    float drop = step(1.0 - 0.15 * flash, hash12(float2(group, floor(uv.x * 6.0 + 5.0 * hash12(float2(group, frame))) + frame * 7.0)));
    rgb *= 1.0 - 0.5 * dark;
    snow *= min(10.0 * amount, 1.0);
    rgb += (clamp(snow + drop + 0.12 * flash, 0.0, 1.0)) * (c_.a - rgb);
    return float4(clamp(rgb / c_.a, (float3)(0.0), (float3)(1.0)), c_.a);
}
