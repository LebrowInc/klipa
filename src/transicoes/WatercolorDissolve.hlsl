// WatercolorDissolve, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float edges = 0.6;
static const float blooms = 0.5;
static const float granulation = 0.5;
static const float4 paper = float4(0.98, 0.96, 0.92, 1.0);
float wcHash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 = frac(p3 + dot(p3, p3.yzx + 33.33));
    return frac((p3.x + p3.y) * p3.z * 37.0);
}
float wcNoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(wcHash(i), wcHash(i + float2(1.0, 0.0)), f.x), lerp(wcHash(i + float2(0.0, 1.0)), wcHash(i + float2(1.0, 1.0)), f.x), f.y);
}
float wcFbm(float2 p)
{
    float v = 0.0;
    float a = 0.5;
    for (int i = 0; i < 4; i++)
    {
        v += a * wcNoise(p);
        p = mul(p, float2x2(1.6, 1.2, -1.2, 1.6)) + 5.7;
        a *= 0.5;
    }
    float z = (v / 0.9375 - 0.5) / 0.11;
    return 0.5 + 0.5 * z / sqrt(1.0 + z * z);
}
float2 wcFold(float2 p)
{
    return 1.0 - abs(1.0 - gmod(p, (float2)(2.0)));
}
float wcFront(float start, float dur, float margin)
{
    float s = clamp((progress - start) / dur, 0.0, 1.0);
    s = lerp(s, s * s * (3.0 - 2.0 * s), 0.5);
    return s * (1.0 + 2.0 * margin) - margin;
}
float wcRim(float d, float w)
{
    float r = 1.0 - smoothstep(0.0, w, d);
    return smoothstep(-0.006, 0.004, d) * r * r;
}
float wcLuma(float3 c_)
{
    return dot(c_, float3(0.299, 0.587, 0.114));
}
float4 transition(float2 uv)
{
    if (progress >= 0.98)
    {
        return getToColor(uv);
    }
    float2 q = float2(uv.x * ratio, uv.y);
    float2 px = float2(1.0 / ratio, 1.0);
    float4 from = getFromColor(uv);
    float2 gq = mul(q, float2x2(0.8, 0.6, -0.6, 0.8));
    float grain = 0.55 * wcNoise(gq * 120.0) + 0.45 * wcNoise(gq * 50.0 + 3.1);
    float tooth = 0.03 * (grain - 0.5);
    float2 w = float2(wcNoise(q * 2.5 + 1.3), wcNoise(q * 2.5 + 8.1)) - 0.5;
    float4 run = float4(from.rgb * from.a, from.a);
    for (int i = 0; i < 4; i++)
    {
        float a = ((float)(i)) * 1.570796 + 0.8;
        float4 f = getFromColor(wcFold(uv + 0.007 * float2(cos(a), sin(a)) * px));
        run += float4(f.rgb * f.a, f.a);
    }
    float3 fromRun = run.a > 0.0 ? run.rgb / run.a : from.rgb;
    float d0 = wcFront(0.0, 0.4, 0.1) - wcFbm(q * 2.8 + 0.9 * w + 11.0);
    float lift = smoothstep(-0.03, 0.06, d0);
    float3 stain = lerp(paper.rgb, paper.rgb * fromRun, (float3)(0.12));
    float3 c_ = lerp(from.rgb, lerp(fromRun, stain, (float3)(smoothstep(0.0, 0.1, d0))), (float3)(lift));
    c_ *= 1.0 - 0.18 * wcRim(d0, 0.05) * (1.0 - wcLuma(fromRun)) * lift;
    c_ *= (1.0 - 0.06 * lift * (1.0 - smoothstep(0.05, 0.4, d0)) * (1.0 - smoothstep(0.35, 0.6, progress))) * (1.0 - 0.05 * (grain - 0.5) * lift);
    float alpha = lerp(from.a, paper.a, lift);
    if (progress <= 0.07)
    {
        return float4(c_, alpha);
    }
    float2 hand = uv + 0.012 * w * px;
    float4 broad = ((float4)(0.0));
    float4 fine = ((float4)(0.0));
    for (int i = 0; i < 8; i++)
    {
        float a = ((float)(i)) * 0.785398 + 0.3;
        float4 b = getToColor(wcFold(hand + 0.035 * float2(cos(a), sin(a)) * px));
        float4 f = getToColor(wcFold(hand + 0.012 * float2(-sin(a), cos(a)) * px));
        broad += float4(b.rgb * b.a, b.a);
        fine += float4(f.rgb * f.a, f.a);
    }
    float3 broadC = broad.rgb / max(broad.a, 1e-3);
    float3 fineC = fine.rgb / max(fine.a, 1e-3);
    broad.a /= 8.0;
    fine.a /= 8.0;
    float pool = wcNoise(q * 4.0 + w * 2.0 + 31.0);
    float d1 = wcFront(0.07, 0.43, 0.12) - wcFbm(q * 3.0 + 1.2 * w + 2.0);
    float cov1 = smoothstep(-0.05, 0.03, d1) * lift;
    float k1 = 0.55 * broad.a;
    float3 g1 = lerp(((float3)(1.0)), broadC, (float3)((0.4 + 0.3 * pool) * broad.a));
    float2 bq = q / 0.3;
    float2 bc = floor(bq);
    float frill = 0.5 * wcNoise(q * 14.0) + 0.3 * wcNoise(q * 33.0 + 4.0) + 0.2 * wcNoise(q * 80.0 + 9.0);
    float inBloom = 0.0;
    float bloomRim = 0.0;
    for (int j = -1; j <= 1; j++)
    {
        for (int i = -1; i <= 1; i++)
        {
            float2 cell = bc + float2(((float)(i)), ((float)(j)));
            if (wcHash(cell + float2(17.0, 53.0)) < blooms)
            {
                float2 ctr = cell + 0.3 + 0.4 * float2(wcHash(cell + float2(3.0, 71.0)), wcHash(cell + float2(89.0, 9.0)));
                float g = clamp((d1 - 0.08 - 0.2 * wcHash(cell + float2(5.0, 37.0))) / 0.3, 0.0, 1.0);
                g = 1.0 - (1.0 - g) * (1.0 - g) * (1.0 - g);
                float r = g * (0.18 + 0.14 * wcHash(cell + float2(61.0, 7.0))) * (0.45 + 1.1 * frill);
                float d = r - length(bq - ctr);
                float inside = smoothstep(-0.015, 0.015, d);
                inBloom = max(inBloom, inside * smoothstep(0.0, 0.25, r));
                bloomRim = max(bloomRim, inside * (1.0 - smoothstep(0.0, 0.05, d)) * smoothstep(0.0, 0.1, r));
            }
        }
    }
    g1 = lerp(g1, lerp(((float3)(1.0)), g1, (float3)(0.55)), (float3)(inBloom));
    g1 *= lerp(((float3)(1.0)), g1 * g1 * 0.9, (float3)(bloomRim));
    g1 *= lerp(((float3)(1.0)), g1, (float3)(edges * 0.8 * wcRim(d1, 0.06)));
    float t2_ = clamp(lerp(wcFbm(q * 3.2 - 1.0 * w + 7.0), lerp(1.0, wcLuma(fineC), fine.a), 0.55) + tooth, 0.0, 1.0);
    float d2 = wcFront(0.25, 0.42, 0.1) - t2_;
    float cov2 = smoothstep(-0.006, 0.004, d2) * cov1;
    float3 g2 = clamp(lerp(((float3)(1.0)), fineC, (float3)((0.75 + 0.2 * (1.0 - pool)) * fine.a)) / lerp(((float3)(1.0)), broadC, (float3)(0.55 * broad.a)), (float3)(0.0), (float3)(1.0));
    g2 *= lerp(((float3)(1.0)), g2 * g2 * 0.92, (float3)(edges * wcRim(d2, 0.07)));
    float3 wash = lerp(((float3)(1.0)), g1, (float3)(cov1)) * lerp(((float3)(1.0)), g2, (float3)(cov2));
    float settle = clamp((grain - 0.5) * 2.0 + 0.5 * (wcNoise(q * 18.0 + 9.0) - 0.5), -0.4, 1.0);
    wash = min(wash * (1.0 - granulation * 0.45 * settle * (1.0 - wcLuma(wash))), (float3)(1.0));
    float a1 = alpha + (1.0 - alpha) * clamp(cov1 * k1 + cov2 * 0.35 * fine.a, 0.0, 1.0);
    c_ = lerp(c_ * wash, wash, (float3)((a1 - alpha) / max(a1, 1e-3)));
    alpha = a1;
    float4 to = getToColor(uv);
    float t3 = clamp(lerp(wcFbm(q * 3.6 + 0.8 * w + 19.0), lerp(1.0, wcLuma(fineC), fine.a), 0.45) + tooth, 0.0, 1.0);
    float d3 = wcFront(0.45, 0.53, 0.1) - t3;
    float cov3 = smoothstep(-0.006, 0.004, d3);
    float3 last = to.rgb * lerp(((float3)(1.0)), to.rgb * 0.9, (float3)(edges * 0.7 * wcRim(d3, 0.05)));
    return float4(lerp(c_, last, (float3)(cov3)), lerp(alpha, to.a, cov3));
}
