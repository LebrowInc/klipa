// Quicksilver, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float chrome = 0.85;
static const float beadSize = 1.0;
static const float shadow = 0.5;
static const int BEADS = 15;
static const float K = 22.0;
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float2 hash(float i)
{
    float3 q = frac(((float3)(i + 3.7)) * float3(0.1031, 0.1030, 0.0973));
    q += dot(q, q.yzx + 33.33);
    return frac((q.xx + q.yz) * q.zy);
}
float4 pm(float4 c_)
{
    return float4(c_.rgb * c_.a, c_.a);
}
float4 mercury(float2 q, float2 asp)
{
    float p = progress;
    float sum = 1e-9;
    float3 acc = ((float3)(0.0));
    for (int i = 0; i < BEADS; i++)
    {
        float fi = ((float)(i));
        float2 h = hash(fi);
        float a = 2.39996 * fi + 0.8;
        float2 home = 0.53 * asp * sqrt((fi + 0.4) / ((float)(BEADS))) * float2(cos(a), sin(a));
        float at = 0.2 + 0.3 * length(home) + 0.12 * h.y;
        float g = clamp((p - at) / 0.42, 0.0, 1.0);
        g *= g * (1.5 - 0.5 * g);
        float twist = 0.9 * g * (1.0 - g);
        float2 c_ = home * (1.0 - g) + twist * float2(-home.y, home.x);
        c_ += 0.012 * float2(sin(p * 21.0 + 6.28 * h.x), cos(p * 17.0 + 6.28 * h.y));
        float born = clamp((p - 0.12 * h.x) / 0.2, 0.0, 1.0);
        born *= 2.0 - born;
        float r = lerp(-0.06, (0.065 + 0.06 * h.y) * beadSize, born);
        if (i == 0)
        {
            c_ *= 1.0 - smoothstep(0.1, 0.4, p);
            float s = clamp((p - 0.2) / 0.72, 0.0, 1.0);
            r += (0.5 * length(asp) + 0.5) * s * s * (0.45 + 0.55 * s);
        }
        float2 d = q - c_;
        float l = sqrt(dot(d, d) + 0.0004);
        r += 0.004 * sin(3.0 * p * 14.0 + 5.0 * d.x / l + fi) * born * (1.0 - p);
        float w = exp(clamp(K * (r - l), -60.0, 60.0));
        sum += w;
        acc += w * float3(d / l, max(r, 0.0));
    }
    return float4(acc.xy / sum, -log(sum) / K, acc.z / sum);
}
float4 transition(float2 uv)
{
    float p = progress;
    float2 asp = float2(ratio, 1.0) / sqrt(ratio / 1.6);
    float2 q = (uv - 0.5) * asp;
    float4 f = mercury(q, asp);
    float d = f.z;
    float m = 1.0 - smoothstep(-0.0015, 0.0015, d);
    float calm = 1.0 - smoothstep(0.6, 1.0, p);
    float dome = clamp(f.w, 0.03, 0.2);
    float s = clamp(1.0 + d / dome, 0.0, 1.0);
    float2 slope = f.xy * s * s * (0.6 + 0.4 * s) * 0.97;
    float lr = length(q);
    float2 ring = q / max(lr, 1e-3);
    slope += calm * smoothstep(0.1, 0.4, f.w) * (1.0 - s) * 0.13 * (ring * sin(lr * 34.0 - p * 60.0) * smoothstep(0.0, 0.3, lr) + 0.5 * float2(sin(q.y * 13.0 + p * 25.0), sin(q.x * 11.0 - p * 22.0)));
    slope *= smoothstep(0.0, 0.15, 1.0 - p);
    float sl = dot(slope, slope);
    slope *= min(1.0, 0.97 / sqrt(max(sl, 1e-6)));
    float3 n = float3(slope, sqrt(max(1.0 - dot(slope, slope), 0.0)));
    float2 base = lerp(((float2)(0.5)), uv, (float2)(smoothstep(0.1, 0.3, f.w)));
    float2 at = base + n.xy * (0.4 + 0.16 * n.z);
    float px = 0.02 * length(n.xy);
    float4 b = 0.2 * (pm(getToColor(mirror(at))) + pm(getToColor(mirror(at + px))) + pm(getToColor(mirror(at - px))) + pm(getToColor(mirror(at + float2(px, -px)))) + pm(getToColor(mirror(at + float2(-px, px)))));
    float bent = smoothstep(0.1, 0.75, length(n.xy));
    float lum = dot(b.rgb, float3(0.3, 0.59, 0.11));
    float sky = 2.0 * n.y * n.z;
    float3 metal = lerp(float3(0.1, 0.12, 0.16), float3(0.96, 0.98, 1.0), (float3)(smoothstep(-0.1, 1.0, lum + 0.35 * sky))) * b.a;
    b.rgb = lerp(b.rgb, metal * 0.8 + b.rgb * 0.3, (float3)(chrome * bent));
    b.rgb *= 1.0 - 0.6 * smoothstep(0.85, 0.97, length(n.xy));
    float spec = pow(max(dot(n, normalize(float3(-0.4, 0.5, 0.75))), 0.0), 70.0);
    b.rgb += spec * 0.9 * smoothstep(0.05, 0.3, length(n.xy)) * b.a;
    float4 a = pm(getFromColor(uv));
    float sd = mercury(q + float2(-0.01, 0.018), asp).z;
    a.rgb *= 1.0 - shadow * smoothstep(0.03, 0.07, f.w) * (1.0 - smoothstep(-0.02, 0.07, sd));
    float4 c_ = lerp(a, b, (float4)(m));
    return c_.a > 0.0 ? float4(min(c_.rgb / c_.a, (float3)(1.0)), c_.a) : ((float4)(0.0));
}
