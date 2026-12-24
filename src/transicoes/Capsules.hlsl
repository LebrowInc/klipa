// Capsules, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float lanes = 7.0;
static const float angle = 32.0;
#define firstColor float4(c[3].rgb, 1)
#define secondColor float4(c[3].rgb * 0.3, 1)
static const float EDGE = 0.0015;
float hash(float n)
{
    float3 q = frac(((float3)(n + 3.7)) * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.x + q.y) * q.z);
}
float eased(float t)
{
    t = clamp(t, 0.0, 1.0);
    return t * t * (3.0 - 2.0 * t);
}
float pill(float2 p, float reach, float w, float t)
{
    float head = eased(t * 1.15) * reach;
    float tail = eased(t * 1.15 - 0.15) * reach;
    float r = lerp(-2.0 * EDGE, 0.37 * w, smoothstep(0.0, 0.16, t)) + 0.25 * w * smoothstep(0.5, 0.85, t);
    p.x -= clamp(p.x, -tail, head);
    return smoothstep(-EDGE, EDGE, r - length(p));
}
float4 transition(float2 uv)
{
    float a = radians(angle);
    float2 axis = float2(cos(a), sin(a));
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float2 q = float2(dot(p, axis), dot(p, float2(-axis.y, axis.x)));
    float2 extent = 0.5 * float2(ratio * axis.x + abs(axis.y), ratio * abs(axis.y) + axis.x);
    float w = 2.0 * extent.y / lanes;
    float id = floor(q.y / w + 0.5);
    float dir = gmod(id, 2.0) < 0.5 ? 1.0 : -1.0;
    q.y -= id * w;
    q.x = q.x * dir + extent.x * (0.15 + 0.6 * hash(id + 20.0));
    float reach = extent.x * 1.8 + w;
    float t = (progress - 0.25 * hash(id + 51.0)) / 0.78;
    bool swap = gmod(floor(id * 0.5), 2.0) < 0.5;
    float4 col = getFromColor(uv);
    col = lerp(col, swap ? firstColor : secondColor, (float4)(pill(q, reach, w, t * 1.3)));
    col = lerp(col, swap ? secondColor : firstColor, (float4)(pill(q, reach, w, t * 1.3 - 0.13)));
    float2 slide = axis * dir * (1.0 - eased(t * 1.15)) * 0.3 / float2(ratio, 1.0);
    float2 s = 1.0 - abs(gmod(uv - slide, (float2)(2.0)) - 1.0);
    return lerp(col, getToColor(s), (float4)(pill(q, reach, w, t * 1.75 - 0.55)));
}
