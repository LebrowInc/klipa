// KineticStripes, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float stripes = 8.0;
static const float angle = 0.65;
static const float twist = 0.6;
static const float PI = 3.14159265359;
float4 transition(float2 uv)
{
    float env = sin(progress * PI);
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float theta = angle + twist * length(p) * progress;
    float2 dir = float2(cos(theta), sin(theta));
    float2 perp = float2(-dir.y, dir.x);
    float across = dot(p, dir);
    float along = dot(p, perp);
    float scaled = across * stripes;
    float bandId = floor(scaled);
    float bandPos = frac(scaled);
    float alt = gmod(bandId, 2.0) * 2.0 - 1.0;
    float aa = 0.015;
    float ripple = 0.04 * sin(along * 5.0 * alt + progress * 6.2831853 * alt) * env;
    float halfWidth = lerp(-0.02, 0.52, progress) + ripple;
    float dist = abs(bandPos - 0.5);
    float mask = smoothstep(halfWidth + aa, halfWidth - aa, dist);
    float2 driftDir = perp * alt * 0.045;
    float2 fromUV = clamp(uv - driftDir * progress, (float2)(0.0), (float2)(1.0));
    float2 toUV = clamp(uv + driftDir * (1.0 - progress), (float2)(0.0), (float2)(1.0));
    float4 fromCol = getFromColor(fromUV);
    float4 toCol = getToColor(toUV);
    float4 result = lerp(fromCol, toCol, (float4)(mask));
    float edge = smoothstep(aa * 2.8, 0.0, abs(dist - halfWidth)) * env;
    result.rgb += ((float3)(0.14)) * edge * result.a;
    return result;
}
