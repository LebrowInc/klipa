// Ascii, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float cellSize = 0.04;
static const bool colored = true;
static const float4 ink = float4(0.3, 1.0, 0.45, 1.0);
static const float4 background = float4(0.0, 0.0, 0.0, 1.0);
static const float ASPECT = 0.6;
static const float STROKE = 0.05;
float hash12(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float segment(float2 q, float2 a, float2 b)
{
    float2 pa = q - a;
    float2 ba = b - a;
    return length(pa - ba * clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0));
}
float glyph(float g, float2 q)
{
    if (g < 0.5)
    {
        return 1.0;
    }
    if (g < 1.5)
    {
        return length(q - float2(0.0, -0.27)) - 0.035;
    }
    if (g < 2.5)
    {
        return min(length(q - float2(0.0, -0.25)), length(q - float2(0.0, 0.1))) - 0.035;
    }
    if (g < 3.5)
    {
        return segment(q, float2(-0.17, 0.0), float2(0.17, 0.0)) - STROKE;
    }
    if (g < 4.5)
    {
        return min(segment(q, float2(-0.18, 0.1), float2(0.18, 0.1)), segment(q, float2(-0.18, -0.1), float2(0.18, -0.1))) - STROKE;
    }
    if (g < 5.5)
    {
        return min(segment(q, float2(-0.19, 0.0), float2(0.19, 0.0)), segment(q, float2(0.0, -0.19), float2(0.0, 0.19))) - STROKE;
    }
    if (g < 6.5)
    {
        float d = segment(q, float2(0.0, -0.2), float2(0.0, 0.2));
        d = min(d, segment(q, float2(-0.18, -0.11), float2(0.18, 0.11)));
        d = min(d, segment(q, float2(-0.18, 0.11), float2(0.18, -0.11)));
        return d - STROKE;
    }
    if (g < 7.5)
    {
        float d = min(segment(q, float2(-0.06, -0.3), float2(-0.1, 0.3)), segment(q, float2(0.12, -0.3), float2(0.08, 0.3)));
        d = min(d, min(segment(q, float2(-0.24, 0.11), float2(0.24, 0.11)), segment(q, float2(-0.24, -0.11), float2(0.24, -0.11))));
        return d - STROKE;
    }
    if (g < 8.5)
    {
        float d = segment(q, float2(-0.2, -0.3), float2(0.2, 0.3));
        d = min(d, abs(length(q - float2(-0.13, 0.19)) - 0.08));
        d = min(d, abs(length(q - float2(0.13, -0.19)) - 0.08));
        return d - STROKE;
    }
    float d = abs(length(q) - 0.25);
    d = min(d, abs(length(q - float2(-0.02, 0.0)) - 0.1));
    d = min(d, segment(q, float2(0.08, 0.1), float2(0.08, -0.12)));
    return d - 0.8 * STROKE;
}
float density(float4 c_)
{
    return floor(pow(clamp(dot(c_.rgb, float3(0.299, 0.587, 0.114)) * c_.a, 0.0, 1.0), 0.75) * 9.99);
}
float4 cellColor(float2 center, float2 dims, bool incoming)
{
    float4 c_ = ((float4)(0.0));
    for (int i = 0; i < 4; i++)
    {
        float2 o = (float2(gmod(((float)(i)), 2.0), floor(((float)(i)) / 2.0)) - 0.5) * 0.5 * dims;
        float2 st = clamp((center + o) / float2(ratio, 1.0) + 0.5, (float2)(0.0), (float2)(1.0));
        c_ += incoming ? getToColor(st) : getFromColor(st);
    }
    return c_ * 0.25;
}
float4 transition(float2 uv)
{
    float p = progress;
    float h = cellSize;
    float2 fp = (uv - 0.5) * float2(ratio, 1.0);
    float2 dims = float2(ASPECT * h, h);
    float2 cell = floor(fp / dims);
    float2 center = (cell + 0.5) * dims;
    float2 q = (fp - center) / h;
    float r = hash12(cell + 100.0);
    float at = 0.4 + 0.2 * r;
    bool incoming = p > at;
    float4 c_ = cellColor(center, dims, incoming);
    float g = density(c_);
    float scramble = 1.0 - smoothstep(0.02, 0.045, abs(p - at));
    if (hash12(cell + floor(p * 40.0) * float2(17.0, 31.0)) < scramble)
    {
        g = 1.0 + floor(9.0 * hash12(cell * 1.7 + floor(p * 40.0) * float2(5.0, 11.0)));
    }
    float cover = 1.0 - smoothstep(-0.02, 0.02, glyph(g, q));
    float3 tint = colored ? lerp(c_.rgb, c_.rgb / max(max(c_.r, max(c_.g, c_.b)), 0.05), (float3)(0.7)) : ink.rgb;
    float alpha = colored ? c_.a : ink.a * c_.a;
    float3 behind = colored ? lerp(background.rgb, c_.rgb, (float3)(0.3)) : background.rgb;
    float4 back = float4(behind, background.a * c_.a);
    float4 text = lerp(back, float4(clamp(tint, (float3)(0.0), (float3)(1.0)), alpha), (float4)(cover));
    float into = 0.05 + 0.22 * hash12(cell + 200.0);
    float outof = 0.95 - 0.22 * hash12(cell + 300.0);
    float show = smoothstep(into, into + 0.08, p) * (1.0 - smoothstep(outof - 0.08, outof, p));
    float4 image = p < 0.5 ? getFromColor(uv) : getToColor(uv);
    return lerp(image, text, (float4)(show));
}
