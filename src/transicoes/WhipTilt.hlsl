// WhipTilt, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const bool down = false;
static const float blur = 0.5;
static const float chroma = 0.5;
static const float perspective = 0.7;
static const float PI = 3.141592653589793;
static const int SAMPLES = 24;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float2 mirror(float2 v)
{
    float2 m = gmod(v, (float2)(2.0));
    return lerp(m, 2.0 - m, step((float2)(1.0), m));
}
float tilt(float t)
{
    float h = 1.0 - abs(2.0 * t - 1.0);
    float e = 0.5 * h * h * h * h;
    return t < 0.5 ? e : 1.0 - e;
}
float4 transition(float2 uv)
{
    float p = progress;
    float h = 1.0 - abs(2.0 * p - 1.0);
    float shutter = blur * 0.25 * h * h;
    float halfFov = lerp(15.0, 45.0, perspective) * PI / 180.0;
    float dist = 0.5 / tan(halfFov);
    float2 q = (uv - 0.5) * float2(ratio, 1.0);
    if (down)
    {
        q.y = -q.y;
    }
    float jitter = hash(uv * float2(ratio, 1.0) * 731.0);
    float3 color = ((float3)(0.0));
    float3 weight = ((float3)(0.0));
    float alpha = 0.0;
    for (int i = 0; i < SAMPLES; i++)
    {
        float s = (((float)(i)) + jitter) / ((float)(SAMPLES)) - 0.5;
        float t = clamp(p + s * shutter, 0.0, 1.0);
        float a = 2.0 * halfFov * tilt(t);
        float2 r = q * cos(halfFov) / cos(halfFov - a);
        float c0 = cos(a), s0 = sin(a);
        float2 d0 = float2(r.y * c0 + dist * s0, dist * c0 - r.y * s0);
        float b = a - 2.0 * halfFov;
        float c1 = cos(b), s1 = sin(b);
        float2 d1 = float2(r.y * c1 + dist * s1, dist * c1 - r.y * s1);
        bool incoming = d1.y > d0.y;
        float2 d = incoming ? d1 : d0;
        float2 hit = dist / d.y * float2(r.x, d.x);
        if (down)
        {
            hit.y = -hit.y;
        }
        float2 suv = mirror(hit / float2(ratio, 1.0) + 0.5);
        float4 col = incoming ? getToColor(suv) : getFromColor(suv);
        float3 w = max(float3(1.0 - 4.0 * chroma * s, 1.0, 1.0 + 4.0 * chroma * s), (float3)(0.0));
        color += col.rgb * col.a * w;
        weight += col.a * w;
        alpha += col.a;
    }
    return float4(color / max(weight, ((float3)(1e-5))), alpha / ((float)(SAMPLES)));
}
