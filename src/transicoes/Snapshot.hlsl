// Snapshot, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float tilt = 0.35;
static const float border = 0.04;
static const float flash = 0.85;
static const float shadow = 0.45;
static const float4 borderColor = float4(0.96, 0.94, 0.89, 1.0);
static const float SHRINK = 0.24;
static const float RADIUS = 0.008;
static const float AA = 0.0015;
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
    float p = progress;
    float2 asp = float2(ratio, 1.0);
    float2 q = (uv - 0.5) * asp;
    float2 halfImage = 0.5 * asp;
    float2 halfCard = halfImage + border;
    float k = smoothstep(0.05, 0.4, p);
    float t = clamp((p - 0.3) / 0.7, 0.0, 1.0);
    float fall = t * t;
    float s = 1.0 - SHRINK * k;
    float a = -tilt * (0.12 * k + 0.88 * fall);
    float bound = (abs(sin(tilt)) * halfCard.x + abs(cos(tilt)) * halfCard.y) * (1.0 - SHRINK);
    float lift = 0.035 * k * (1.0 - fall);
    float2 center = float2(0.08 * fall, lift - (0.5 + bound + 0.1) * fall);
    float rad = RADIUS * k;
    float ca = cos(a), sa = sin(a);
    float2x2 unrotate = float2x2(ca, -sa, sa, ca);
    float4 col = getToColor(uv);
    float sh = shadow * k;
    if (sh > 0.0)
    {
        float2 rs = mul((q - center - float2(0.012, -0.022) * k), unrotate) / s;
        float ds = roundedBox(rs, halfCard, rad) * s;
        float blur = 0.035 * s;
        col.rgb *= 1.0 - sh * (1.0 - smoothstep(-blur, blur, ds));
    }
    col = premultiply(col);
    float2 r = mul((q - center), unrotate) / s;
    float dCard = roundedBox(r, halfCard, rad) * s;
    float dImage = roundedBox(r, halfImage, 0.0) * s;
    float cardCover = clamp(1.5 - dCard / AA, 0.0, 1.0);
    float imageCover = clamp(1.5 - dImage / AA, 0.0, 1.0);
    float4 photo = premultiply(getFromColor(clamp(r / asp + 0.5, (float2)(0.0), (float2)(1.0))));
    float4 paper = premultiply(borderColor);
    float4 card = lerp(paper + col * (1.0 - paper.a), photo, (float4)(imageCover));
    col = lerp(col, card, (float4)(cardCover));
    if (col.a <= 0.0)
    {
        return ((float4)(0.0));
    }
    col.rgb /= col.a;
    float f = flash * smoothstep(0.0, 0.05, p) * (1.0 - smoothstep(0.05, 0.3, p));
    col.rgb = 1.0 - (1.0 - col.rgb) * (1.0 - f);
    return col;
}
