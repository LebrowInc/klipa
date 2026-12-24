// DominoFall, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int count = 12;
static const bool reverse = false;
static const float knock = 0.2;
static const float lean = 0.8;
static const float perspective = 0.8;
static const float shading = 0.6;
static const float PI = 3.141592653589793;
static const float EDGE = 0.0015;
float knockPart()
{
    return clamp(knock, 0.05, 1.0);
}
float fallTime(float j, float n)
{
    float k = knockPart();
    float d = 1.0 / (1.0 + (n - 1.0) * k);
    return clamp((progress - j * k * d) / d, 0.0, 1.0);
}
float fallAngle(float t)
{
    return 0.5 * PI * t * (0.2 + 0.8 * t);
}
float4 slatPoint(float j, float n, float w, float xc, float y)
{
    float4 none = float4(0.0, 0.0, -1.0, 0.0);
    if (j < 0.0 || j > n - 1.0)
    {
        return none;
    }
    float t = fallTime(j, n);
    if (t >= 1.0)
    {
        return none;
    }
    float a = fallAngle(t);
    float c_ = cos(a), s = sin(a);
    float3 eye = float3((j + 0.5) * w, 0.5 * c_, -1.0 / max(perspective, 0.01));
    float3 dir = float3(xc, y, 0.0) - eye;
    float den = dir.z * c_ - dir.y * s;
    if (den <= 0.0)
    {
        return none;
    }
    float r = (eye.y * s - eye.z * c_) / den;
    float3 hit = eye + r * dir;
    float h = hit.y * c_ + hit.z * s;
    if (r <= 0.0 || h < 0.0)
    {
        return none;
    }
    float side = clamp(lean, 0.0, 1.0) * w * min(t / knockPart(), 1.0) * h;
    return float4(hit.x - side - j * w, h, t, a);
}
float4 drawSlat(float4 color, float j, float4 pt, float4 front, float w)
{
    float t = pt.z;
    if (t < 0.0)
    {
        return color;
    }
    float s = sin(pt.w);
    float d = min(pt.x, w - pt.x);
    float m = 0;
    if (t <= 0.0)
    {
        m = d >= 0.0 && pt.y <= 1.0 ? 1.0 : 0.0;
    }
    else
    {
        float e = EDGE * min(10.0 * t, 1.0) * (1.0 + max(perspective, 0.0) * pt.y * s);
        m = clamp(d / e + 0.5, 0.0, 1.0) * clamp((1.0 - pt.y) * max(cos(pt.w), 0.05) / e + 0.5, 0.0, 1.0);
    }
    if (m <= 0.0)
    {
        return color;
    }
    float sx = (j * w + clamp(pt.x, 0.0, w)) / ratio;
    float4 img = getFromColor(float2(reverse ? 1.0 - sx : sx, min(pt.y, 1.0)));
    float shade = 1.0 - shading * s * (0.4 + 0.6 * pt.y);
    if (front.z >= 0.0 && front.z < t && front.x < 0.0)
    {
        float reach = clamp(1.0 - (front.y - 1.0) / 0.05, 0.0, 1.0);
        shade *= 1.0 - 0.6 * shading * exp(front.x / (0.15 * w)) * reach * min((t - front.z) / knockPart(), 1.0);
    }
    img.rgb *= shade;
    return lerp(color, img, (float4)(m));
}
float4 transition(float2 uv)
{
    float n = ((float)(count < 1 ? 1 : count));
    float w = ratio / n;
    float xc = (reverse ? 1.0 - uv.x : uv.x) * ratio;
    float col = clamp(floor(xc / w), 0.0, n - 1.0);
    float4 color = getToColor(uv);
    float t0_ = fallTime(col, n);
    color.rgb *= 1.0 - 2.4 * shading * t0_ * (1.0 - t0_) * exp(-40.0 * uv.y);
    float4 cur = slatPoint(col, n, w, xc, uv.y);
    color = drawSlat(color, col - 1.0, slatPoint(col - 1.0, n, w, xc, uv.y), cur, w);
    color = drawSlat(color, col, cur, slatPoint(col + 1.0, n, w, xc, uv.y), w);
    return color;
}
