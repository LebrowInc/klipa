// PhotoDevelop, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float4 card = float4(0.93, 0.91, 0.85, 1.0);
static const float wash = 0.35;
static const float tint = 0.8;
float3 saturation(float3 c_, float s)
{
    float lum = dot(c_, float3(0.2126, 0.7152, 0.0722));
    return lerp(((float3)(lum)), c_, (float3)(s));
}
float4 transition(float2 uv)
{
    float4 a = getFromColor(uv);
    float4 b = getToColor(uv);
    float p = progress;
    float split = lerp(0.1, 0.7, clamp(wash, 0.0, 1.0));
    float cardAlpha = card.a * lerp(a.a, b.a, smoothstep(0.6 * split, split + 0.1, p));
    float3 cardColor = card.rgb * cardAlpha;
    float w = smoothstep(0.0, split, p);
    float fromLum = dot(a.rgb, float3(0.2126, 0.7152, 0.0722));
    float wl = clamp(w * (1.0 + 0.5 * fromLum), 0.0, 1.0);
    float3 washed = lerp(a.rgb, lerp(((float3)(fromLum)), a.rgb, (float3)(0.4)), (float3)(w)) * a.a;
    float3 outgoing = lerp(washed, cardColor, (float3)(wl));
    float outAlpha = lerp(a.a, cardAlpha, wl);
    float x = clamp((p - split) / max(1.0 - split, 1e-3), 0.0, 1.0);
    float d = 1.0 - pow(1.0 - x, 1.5);
    float lum = dot(b.rgb, float3(0.2126, 0.7152, 0.0722));
    float dev = clamp((d - 0.45 * lum) / 0.55, 0.0, 1.0);
    dev = dev * dev * (3.0 - 2.0 * dev);
    float early = 1.0 - smoothstep(0.2, 0.95, d);
    float3 tinted = saturation(b.rgb, smoothstep(0.3, 1.0, d));
    tinted = lerp(((float3)(0.6)), tinted, (float3)(lerp(0.55, 1.0, d)));
    float3 tone = lerp(float3(-0.2, 0.06, 0.1), float3(0.12, -0.1, 0.06), (float3)(smoothstep(0.15, 0.6, lum)));
    tinted += tone * tint * early;
    float3 incoming = lerp(cardColor, clamp(tinted, (float3)(0.0), (float3)(1.0)) * b.a, (float3)(dev));
    float inAlpha = lerp(cardAlpha, b.a, dev);
    float3 color = p < split ? outgoing : incoming;
    float alpha = p < split ? outAlpha : inAlpha;
    if (alpha <= 0.0)
    {
        return ((float4)(0.0));
    }
    return float4(clamp(color / alpha, (float3)(0.0), (float3)(1.0)), alpha);
}
