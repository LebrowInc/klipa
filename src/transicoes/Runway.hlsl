// Runway, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float lift = 0.7;
static const float reflection = 0.35;
static const float F = 1.5;
static const float PI = 3.14159265;
float4 haze(float3 d, float w)
{
    float4 ca = ((float4)(0.0));
    float4 cb = ((float4)(0.0));
    for (int i = 0; i < 4; i++)
    {
        float k = ((float)(i));
        float2 q = 0.5 + (0.15 + 0.07 * k) * float2(cos(k * 2.4), sin(k * 2.4));
        float4 fa = getFromColor(q);
        float4 fb = getToColor(q);
        ca += float4(fa.rgb * fa.a, fa.a);
        cb += float4(fb.rgb * fb.a, fb.a);
    }
    float4 c_ = lerp(ca, cb, (float4)(w));
    float e = d.y / length(d);
    return float4(c_.rgb / max(c_.a, 1e-4) * (0.36 + 0.42 * exp(-8.0 * e * e)), c_.a / 4.0);
}
float3 hitTo(float3 o, float3 d)
{
    float t = (1.0 - o.z) / d.z;
    float3 h = o + d * t;
    return float3(h.x / ratio + 0.5, h.y, d.z > 0.0 ? t : -1.0);
}
float cover(float2 q, float t, float aa)
{
    float2 e = min(q, 1.0 - q) * float2(ratio, 1.0);
    return t > 0.0 ? clamp(0.5 + min(e.x, e.y) * F / (t * aa), 0.0, 1.0) : 0.0;
}
float3 mirrored(float3 o, float3 r)
{
    float3 h = hitTo(o, r);
    if (h.z <= 0.0 || h.x < 0.0 || h.x > 1.0 || h.y < 0.0 || h.y > 1.0)
    {
        return ((float3)(0.0));
    }
    float4 c_ = getToColor(h.xy);
    return c_.rgb * c_.a * (1.0 - h.y);
}
float4 transition(float2 uv)
{
    float p = progress;
    float s = clamp(p / 0.4, 0.0, 1.0);
    float b = clamp((p - 0.4) / 0.14, 0.0, 1.0);
    float a = 0.5 * PI * s * s - 0.24 * b * (1.0 - b);
    float x = 1.0 - (1.0 - p) * sqrt(1.0 - p);
    float env = sin(PI * x);
    env *= env;
    float m = smoothstep(0.05, 1.0, p);
    float pitch = 0.75 * lift * env;
    float3 o = float3(0.0, 0.5 + 1.1 * lift * env, -F + m);
    float3 fw = float3(0.0, -sin(pitch), cos(pitch));
    float3 up = float3(0.0, cos(pitch), sin(pitch));
    float3 d = float3((uv.x - 0.5) * ratio, 0.0, 0.0) + up * (uv.y - 0.5) + fw * F;
    float aa = max(0.0025 * min(1.0, 120.0 * p * (1.0 - p)), 1e-4);
    float w = smoothstep(0.2, 0.8, p);
    float4 c_ = haze(d, w);
    if (d.y < 0.0)
    {
        float3 hg = o - d * (o.y / d.y);
        c_.rgb = c_.rgb * 0.55 + 0.5 * reflection * sin(a) * mirrored(hg, float3(d.x, -d.y, d.z));
    }
    float3 ht = hitTo(o, d);
    c_ = lerp(c_, getToColor(ht.xy), (float4)(cover(ht.xy, ht.z, aa)));
    float3 along = float3(0.0, cos(a), sin(a));
    float3 n = float3(0.0, -sin(a), cos(a));
    float dn = dot(d, n);
    float tf = -dot(o, n) / (abs(dn) < 1e-4 ? (dn < 0.0 ? -1e-4 : 1e-4) : dn);
    float3 hf = o + d * tf;
    float2 qf = float2(hf.x / ratio + 0.5, dot(hf, along));
    float4 f = getFromColor(qf);
    float lie = sin(a);
    f.rgb *= (1.0 - 0.2 * lie) * (1.0 - 0.5 * lie * exp(-10.0 * abs(1.0 - qf.y)));
    f.rgb += reflection * lie * 0.6 * mirrored(hf, reflect(d, n));
    return lerp(c_, f, (float4)(cover(qf, tf, aa)));
}
