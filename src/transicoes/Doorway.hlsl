// Doorway, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float reflection = 0.4;
static const float perspective = 0.4;
static const float depth = 3.0;
static const float PI = 3.141592653589793;
float2 leafHit(float x, float w, float eye, float a)
{
    float c_ = cos(a), s = sin(a);
    float t = (eye * c_ - 0.5 * w * s) / (s * (x - 0.5 * w) + eye * c_);
    float2 hit = float2(0.5 * w + t * (x - 0.5 * w), eye * (t - 1.0));
    return float2(t, hit.x * c_ - hit.y * s);
}
float project(float2 p, float w, float eye)
{
    return 0.5 * w + (p.x - 0.5 * w) * eye / (eye + p.y);
}
float easeInOut(float t)
{
    return t < 0.5 ? 4.0 * t * t * t : 1.0 - 4.0 * (1.0 - t) * (1.0 - t) * (1.0 - t);
}
float4 room(float2 uv, float x, float edgeL, float edgeR, float close, float dolly)
{
    float size = lerp(max(depth, 1.0), 1.0, dolly);
    float2 p = (uv - 0.5) * size + 0.5;
    float soft = 0.004 * (size - 1.0) + 1e-6;
    float2 m = smoothstep((float2)(-soft), (float2)(soft), p) * smoothstep((float2)(-soft), (float2)(soft), 1.0 - p);
    float4 c_ = getToColor(clamp(p, (float2)(0.0), (float2)(1.0))) * (m.x * m.y);
    if (p.y < 0.0)
    {
        float2 r = float2(p.x, -1.2 * p.y - 0.02);
        float f = reflection * (1.0 - r.y) * m.x * smoothstep(0.0, 0.01, r.y);
        c_ += getToColor(clamp(r, (float2)(0.0), (float2)(1.0))) * f * (1.0 - m.y);
    }
    float wl = 0.03 + 0.12 * close;
    float shadow = (1.0 - smoothstep(0.0, wl, x - edgeL)) + (1.0 - smoothstep(0.0, wl, edgeR - x));
    float light = (1.0 + 0.6 * close * close) * (1.0 - 0.7 * close * min(shadow, 1.0));
    return float4(min(c_.rgb * light, ((float3)(c_.a))), c_.a);
}
float4 transition(float2 uv)
{
    float w = ratio;
    float x = uv.x * w;
    float eye = max(w, 1.0) * (0.5 + 0.2 / max(perspective, 0.01));
    float swing = progress * progress * (3.0 - 2.0 * progress);
    float a = min(atan(2.0 * eye / w) + 0.1, 0.5 * PI) * swing;
    float dolly = lerp(easeInOut(progress), progress, 0.3);
    float hw = 0.5 * w;
    float2 front = hw * float2(cos(a), -sin(a));
    float thick = 0.02 * w * (1.0 - smoothstep(0.8, 1.0, swing));
    float edgeL = project(front, w, eye);
    float backL = project(front + thick * float2(sin(a), cos(a)), w, eye);
    float close = 1.0 - swing;
    float4 back = room(uv, x, backL, w - backL, close, dolly);
    bool left = x < hw;
    float lx = left ? x : w - x;
    float2 hit = leafHit(lx, w, eye, a);
    float s = clamp(hit.y, 0.0, hw);
    float v = 0.5 + (uv.y - 0.5) * hit.x;
    float4 leaf = getFromColor(clamp(float2(left ? s / w : 1.0 - s / w, v), (float2)(0.0), (float2)(1.0)));
    leaf.rgb *= 1.0 - 0.5 * (1.0 - cos(a)) - 0.25 * sin(a) * (s / hw);
    float4 side = getFromColor(clamp(float2(left ? 0.499 : 0.501, v), (float2)(0.0), (float2)(1.0)));
    side.rgb = min(side.rgb * 1.5, ((float3)(side.a)));
    float aa = 0.003 * min(1.0, 20.0 * min(a, close)) + 1e-6;
    float4 c_ = lerp(back, side, (float4)(smoothstep(-aa, aa, backL - lx)));
    return lerp(c_, leaf, (float4)(smoothstep(-aa, aa, edgeL - lx)));
}
