// Halftone, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float dots = 28.0;
static const float angle = 45.0;
static const float4 paper = float4(1.0, 1.0, 1.0, 1.0);
float dotRadius(float4 c_)
{
    float shade = 1.0 - dot(c_.rgb, float3(0.299, 0.587, 0.114));
    return lerp(0.1, 0.74, sqrt(clamp(shade, 0.0, 1.0))) * c_.a;
}
float4 transition(float2 uv)
{
    float h = smoothstep(0.0, 0.3, progress) * (1.0 - smoothstep(0.7, 1.0, progress));
    float t = (progress - 0.3) / 0.4;
    float a = radians(angle);
    float2x2 rot = float2x2(cos(a), sin(a), -sin(a), cos(a));
    float2 scale = float2(ratio, 1.0) * dots / min(ratio, 1.0);
    float2 g = mul(((uv - 0.5) * scale), rot);
    float2 base = floor(g - 0.5) + 0.5;
    float4 pixel = progress < 0.5 ? getFromColor(uv) : getToColor(uv);
    float best = 1e3;
    float4 ink = pixel;
    for (int i = 0; i < 4; i++)
    {
        float2 center = base + float2(gmod(((float)(i)), 2.0), floor(((float)(i)) / 2.0));
        float2 cuv = (mul(rot, center)) / scale + 0.5;
        float4 cf = getFromColor(cuv);
        float4 ct = getToColor(cuv);
        float m = smoothstep(0.0, 1.0, clamp(2.5 * t - 1.5 * cuv.x, 0.0, 1.0));
        float r = lerp(0.78, lerp(dotRadius(cf), dotRadius(ct), m), h);
        float sd = length(g - center) - r;
        if (sd < best)
        {
            best = sd;
            ink = lerp(pixel, lerp(cf, ct, (float4)(m)), (float4)(h));
        }
    }
    return lerp(paper, ink, (float4)(1.0 - smoothstep(-0.06, 0.06, best)));
}
