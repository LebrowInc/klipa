// LedWall, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float cells = 24.0;
static const float glow = 0.6;
static const float flash = 0.7;
static const float zoom = 0.15;
static const bool triads = false;
static const float2 direction = float2(1.0, 0.0);
static const float4 panel = float4(0.02, 0.02, 0.025, 1.0);
static const float RADIUS = 0.36;
static const float EDGE = 0.05;
float hash12(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float2 mirrored(float2 v)
{
    float2 m = gmod(v, (float2)(2.0));
    return lerp(m, 2.0 - m, step((float2)(1.0), m));
}
float disc(float d, float r)
{
    return 1.0 - smoothstep(r - EDGE, r + EDGE, d);
}
float4 transition(float2 uv)
{
    float led = smoothstep(0.0, 0.3, progress) * (1.0 - smoothstep(0.7, 1.0, progress));
    float z = 1.0 + max(zoom, 0.0) * smoothstep(0.0, 0.45, progress) * (1.0 - smoothstep(0.55, 1.0, progress));
    float2 p = 0.5 + (uv - 0.5) / z;
    float2 aspect = float2(ratio, 1.0);
    float2 toCells = aspect * max(cells, 1.0) / min(ratio, 1.0);
    float2 q = (p - 0.5) * toCells;
    float2 id = floor(q + 0.5);
    float2 local = q - id;
    float2 side = float2(local.x < 0.0 ? -1.0 : 1.0, local.y < 0.0 ? -1.0 : 1.0);
    float2 dir = length(direction) > 1e-4 ? normalize(direction) : float2(1.0, 0.0);
    float extent = abs(dir.x) * ratio + abs(dir.y);
    float4 own = ((float4)(0.0));
    float ownSwitch = 0.0;
    float4 halo = ((float4)(0.0));
    float haloWeight = 0.0;
    for (int i = 0; i < 4; i++)
    {
        if (i > 0 && glow * led <= 0.0)
        {
            break;
        }
        float2 o = float2(gmod(((float)(i)), 2.0), floor(((float)(i)) / 2.0)) * side;
        float2 c_ = id + o;
        float2 cuv = c_ / toCells + 0.5;
        float s = clamp(dot((cuv - 0.5) * z * aspect, dir) / extent + 0.5, 0.0, 1.0);
        float when = 0.2 + 0.52 * s + 0.05 * (hash12(c_ + 71.0) - 0.5);
        float sw = smoothstep(when - 0.012, when + 0.012, progress);
        float x = (progress - when) / 0.018;
        float pop = exp(-x * x) - 0.5 * exp(-(x + 1.6) * (x + 1.6));
        float2 suv = mirrored(cuv);
        float4 col = lerp(getFromColor(suv), getToColor(suv), (float4)(sw));
        col.rgb = col.rgb * (1.0 + 1.4 * flash * pop) + 0.2 * flash * max(pop, 0.0);
        if (i == 0)
        {
            own = col;
            ownSwitch = sw;
        }
        float d = length(local - o);
        float w = 0.9 * glow * exp(-6.0 * max(d - RADIUS, 0.0)) * (1.0 + 0.8 * flash * max(pop, 0.0));
        if (o.x != 0.0)
        {
            w *= smoothstep(0.0, 0.2, abs(local.x));
        }
        if (o.y != 0.0)
        {
            w *= smoothstep(0.0, 0.2, abs(local.y));
        }
        halo += w * col;
        haloWeight += w;
    }
    float4 plain = lerp(getFromColor(p), getToColor(p), (float4)(ownSwitch));
    float d = length(local);
    float r = lerp(0.8, RADIUS, smoothstep(0.0, 0.6, led));
    float4 gap = float4(panel.rgb, panel.a * own.a);
    if (haloWeight > 0.0)
    {
        gap = lerp(gap, halo / haloWeight, (float4)(clamp(haloWeight * led, 0.0, 1.0)));
    }
    float4 body = own;
    if (triads)
    {
        float3 sub = float3(disc(length(local - float2(0.0, 0.15)), 0.2), disc(length(local - float2(-0.13, -0.075)), 0.2), disc(length(local - float2(0.13, -0.075)), 0.2));
        float m = max(sub.r, max(sub.g, sub.b));
        body = float4(gap.rgb * (1.0 - m) + own.rgb * 1.5 * sub, lerp(gap.a, own.a, m));
        r = max(r, 0.45);
    }
    else
    {
        float k = clamp(d / RADIUS, 0.0, 1.0);
        body.rgb *= 0.8 + 0.45 * (1.0 - k * k);
    }
    float lit_ = smoothstep(0.0, 0.8, led);
    body = lerp(plain, body, (float4)(lit_ * lerp(1.0, lit_, smoothstep(0.0, 0.7, d))));
    float4 color = lerp(gap, body, (float4)(disc(d, r)));
    return clamp(color, (float4)(0.0), (float4)(1.0));
}
