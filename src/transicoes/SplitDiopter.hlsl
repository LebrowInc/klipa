// SplitDiopter, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float blurStrength = 0.026;
static const float seamWidth = 0.06;
static const float angle = 0.12;
static const float PI = 3.14159265359;
float4 bokehFrom(float2 uv, float radius)
{
    float4 acc = getFromColor(uv);
    float2 aspect = float2(1.0 / ratio, 1.0);
    for (int i = 0; i < 8; i++)
    {
        float a = ((float)(i)) * 2.39996323;
        float r = sqrt((((float)(i)) + 1.0) / 8.0) * radius;
        float2 offset = float2(cos(a), sin(a)) * r * aspect;
        acc += getFromColor(clamp(uv + offset, (float2)(0.0), (float2)(1.0)));
    }
    return acc / 9.0;
}
float4 bokehTo(float2 uv, float radius)
{
    float4 acc = getToColor(uv);
    float2 aspect = float2(1.0 / ratio, 1.0);
    for (int i = 0; i < 8; i++)
    {
        float a = ((float)(i)) * 2.39996323;
        float r = sqrt((((float)(i)) + 1.0) / 8.0) * radius;
        float2 offset = float2(cos(a), sin(a)) * r * aspect;
        acc += getToColor(clamp(uv + offset, (float2)(0.0), (float2)(1.0)));
    }
    return acc / 9.0;
}
float4 transition(float2 uv)
{
    float env = sin(progress * PI);
    float2 dir = float2(cos(angle), sin(angle));
    float proj = dot(uv - 0.5, dir) + 0.5;
    float margin = 0.25 + seamWidth;
    float seamPos = lerp(-margin, 1.0 + margin, progress);
    float d = proj - seamPos;
    float sNorm = d / max(seamWidth * 0.75, 0.005);
    float seamBand = exp(-sNorm * sNorm);
    float2 refractShift = dir * (d / max(seamWidth, 0.01)) * seamBand * 0.018 * env;
    float2 refractedUV = clamp(uv + refractShift, (float2)(0.0), (float2)(1.0));
    float fromBlur = blurStrength * smoothstep(0.0, 0.28, progress) * (0.45 + 0.55 * smoothstep(-seamWidth, seamWidth * 2.5, d));
    float toBlur = blurStrength * 0.65 * env * seamBand;
    float4 fromCol = bokehFrom(refractedUV, fromBlur);
    float4 toCol = bokehTo(refractedUV, toBlur);
    float2 chromaOffset = dir * seamBand * 0.005 * env;
    float toR = getToColor(clamp(refractedUV + chromaOffset, (float2)(0.0), (float2)(1.0))).r;
    float toB = getToColor(clamp(refractedUV - chromaOffset, (float2)(0.0), (float2)(1.0))).b;
    toCol.r = lerp(toCol.r, toR, seamBand * 0.55 * env);
    toCol.b = lerp(toCol.b, toB, seamBand * 0.55 * env);
    float sideMix = smoothstep(seamWidth, -seamWidth, d);
    float4 result = lerp(fromCol, toCol, (float4)(sideMix));
    float hNorm = (d - seamWidth * 0.12) / max(seamWidth * 0.28, 0.004);
    float shNorm = (d + seamWidth * 0.18) / max(seamWidth * 0.35, 0.004);
    float glassHighlight = exp(-hNorm * hNorm) * 0.16 * env;
    float glassShadow = exp(-shNorm * shNorm) * 0.10 * env;
    result.rgb = result.rgb * (1.0 - glassShadow) + float3(0.96, 0.98, 1.0) * glassHighlight * result.a;
    return result;
}
