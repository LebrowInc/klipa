// CardSwipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(1.0, 0.25);
static const float rotation = 0.5;
static const float depth = 0.15;
static const float4 backColor = float4(0.06, 0.06, 0.07, 1.0);
static const float RADIUS = 0.045;
static const float AA = 0.002;
float roundedBox(float2 q, float2 b, float r)
{
    float2 d = abs(q) - b + r;
    return length(max(d, (float2)(0.0))) + min(max(d.x, d.y), 0.0) - r;
}
float4 premultiply(float4 c_)
{
    return float4(c_.rgb * c_.a, c_.a);
}
float4 transition(float2 uv)
{
    float dl = length(direction);
    float2 d = dl > 1e-6 ? direction / dl : float2(0.970143, 0.242536);
    float2 q = (uv - 0.5) * float2(ratio, 1.0);
    float2 b = float2(0.5 * ratio, 0.5);
    float p = progress;
    float h = clamp((p - 0.2) / 0.8, 0.0, 1.0);
    float g = h * h * (3.0 - 2.0 * h);
    float k = 1.0 - g;
    float sc = 1.0 - depth * k;
    float rb = RADIUS * min(1.0, 12.0 * k);
    float db = roundedBox(q, b * sc, rb);
    float cb = clamp(0.5 - db / max(AA * min(1.0, 40.0 * k), 1e-6), 0.0, 1.0);
    float4 tc = getToColor(clamp(0.5 + (uv - 0.5) / sc, (float2)(0.0), (float2)(1.0)));
    tc.rgb *= 1.0 - 0.35 * k * k;
    float4 col = lerp(premultiply(backColor), premultiply(tc), (float4)(cb));
    float t = clamp(p / 0.75, 0.0, 1.0);
    float lift = smoothstep(0.0, 0.15, p);
    float u = min(t / 0.7, 1.0);
    float swing = u * u * (3.0 - 2.0 * u);
    float a = (d.x < 0.0 ? 1.3 : -1.3) * rotation * swing;
    float2 pivot = float2(0.0, -1.1);
    float ca = cos(a), sa = sin(a);
    float2 swung = pivot + mul(-pivot, float2x2(ca, sa, -sa, ca));
    float far = 2.0 * length(b) + length(swung) + 0.3;
    float2 shift = d * far * t * t * (0.4 + 0.6 * t);
    float2x2 unrotate = float2x2(ca, -sa, sa, ca);
    float2 r = mul((q - shift - pivot), unrotate) + pivot;
    float rf = RADIUS * lift;
    float sh = 0.6 * lift * (1.0 - t);
    if (sh > 0.0)
    {
        float2 rs = mul((q - (0.03 * d + float2(0.0, -0.03)) * lift - shift - pivot), unrotate) + pivot;
        float ds = roundedBox(rs, b, rf);
        col.rgb *= 1.0 - sh * (1.0 - smoothstep(-0.05, 0.08, ds));
    }
    float df = roundedBox(r, b, rf);
    float cf = clamp(0.5 - df / max(AA * min(1.0, 40.0 * lift), 1e-6), 0.0, 1.0);
    float4 fc = getFromColor(clamp(r / float2(ratio, 1.0) + 0.5, (float2)(0.0), (float2)(1.0)));
    col = lerp(col, premultiply(fc), (float4)(cf));
    return col.a > 0.0 ? float4(col.rgb / col.a, col.a) : ((float4)(0.0));
}
