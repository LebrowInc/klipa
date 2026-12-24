// ApertureWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int blades = 6;
static const float rotation = 60.0;
static const float shadow = 0.5;
static const float AA = 0.006;
float4 transition(float2 uv)
{
    float2 q = (uv - 0.5) * float2(ratio, 1.0) / (0.5 * length(float2(ratio, 1.0)));
    float n = clamp(((float)(blades)), 3.0, 12.0);
    float sector = 2.0 * 3.141592653589793 / n;
    float turn = radians(rotation) * progress;
    float r = lerp(-AA, 1.0 + AA, progress);
    float dist = -1e3;
    float seam = 0.0;
    for (int i = 0; i < 12; i++)
    {
        if (((float)(i)) < n)
        {
            float angle = turn + ((float)(i)) * sector;
            float d = dot(q, float2(cos(angle), sin(angle))) - r;
            float next = dot(q, float2(cos(angle + sector), sin(angle + sector))) - r;
            dist = max(dist, d);
            float s = 1.0 - smoothstep(0.0, 0.12, -d);
            seam = max(seam, (1.0 - smoothstep(0.0, AA, d)) * s * s * smoothstep(0.0, AA, next));
        }
    }
    float rim = 1.0 - smoothstep(0.0, 0.08, dist);
    float shade = shadow * max(rim * rim, seam) * smoothstep(0.0, 0.1, progress);
    float4 from = getFromColor(uv);
    from.rgb *= 1.0 - shade;
    return lerp(from, getToColor(uv), (float4)(1.0 - smoothstep(0.0, AA, dist)));
}
