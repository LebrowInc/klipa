// WallFlyby, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float tilt = 22.0;
static const float pullBack = 2.3;
static const float gutter = 0.05;
static const float4 wallColor = float4(0.93, 0.92, 0.89, 1.0);
static const float PI = 3.141592653589793;
static const float EDGE = 0.0021;
static const float TEXEL = 1.0 / 640.0;
static const int TAPS = 8;
float eased(float t)
{
    return t * t * t * (t * (6.0 * t - 15.0) + 10.0);
}
float3 cardAt(float2 w, float col, float2 cell, float travel)
{
    float way = gmod(col, 2.0) < 0.5 ? 1.0 : -1.0;
    w.y += way * cell.y * 2.0 * travel;
    float row = floor(w.y / cell.y + 0.5);
    return float3(w - float2(col, row) * cell, gmod(col + row, 2.0));
}
float3 outline(float2 q, float r)
{
    float2 d = abs(q) - 0.5 * float2(ratio, 1.0) + r;
    float2 m = max(d, (float2)(0.0));
    float l = length(m);
    float2 n = l > 0.0 ? m / l : (d.x > d.y ? float2(1.0, 0.0) : float2(0.0, 1.0));
    return float3(l + min(max(d.x, d.y), 0.0) - r, n * float2(q.x < 0.0 ? -1.0 : 1.0, q.y < 0.0 ? -1.0 : 1.0));
}
float4 transition(float2 uv)
{
    float lift = sin(PI * progress);
    lift *= lift;
    float travel = eased(progress);
    float a = radians(tilt) * lift;
    float2x2 turn = float2x2(cos(a), sin(a), -sin(a), cos(a));
    float2 size = float2(ratio, 1.0);
    float2 lean = lift * float2(0.16, 0.42);
    lean /= max(1.0, dot(abs(mul(turn, lean)), 0.5 * size) / 0.6);
    float2 p = mul(((uv - 0.5) * size), turn);
    float depth = 1.0 / (1.0 - dot(lean, p));
    float zoom = depth * (1.0 + (pullBack - 1.0) * lift);
    float2x2 stretch = mul(turn, zoom * (float2x2(1.0, 0, 0, 1.0) + depth * float2x2(p * lean.x, p * lean.y)));
    float2 cell = size + gutter;
    float2 w = p * zoom + float2(2.0, 1.0) * cell * travel;
    float3 card = cardAt(w, floor(w.x / cell.x + 0.5), cell, travel);
    float r = 0.07 * smoothstep(0.0, 0.3, lift);
    float3 o = outline(card.xy, r);
    float px = EDGE * length(mul(stretch, o.yz));
    float mask = 1.0 - smoothstep(-px, px, o.x - 2.0 * px * (1.0 - smoothstep(0.0, 0.05, lift)));
    float2 lit_ = w + float2(-0.015, 0.03);
    float left = floor(lit_.x / cell.x);
    float gap = min(outline(cardAt(lit_, left, cell, travel).xy, r).x, outline(cardAt(lit_, left + 1.0, cell, travel).xy, r).x);
    float3 wall = wallColor.rgb * (1.0 - 0.35 * exp(-40.0 * max(gap + 0.02, 0.0)));
    float2x2 spread = TEXEL * (stretch - float2x2(1.0, 0, 0, 1.0));
    float4 sum = ((float4)(0.0));
    for (int i = 0; i < TAPS; i++)
    {
        float k = (((float)(i)) + 0.5) / ((float)(TAPS));
        float2 tap = float2(k, frac(((float)(i)) * 0.375 + 0.0625)) - 0.5;
        float2 at = clamp((card.xy + mul(tap, spread)) / size + 0.5, (float2)(0.0), (float2)(1.0));
        float4 c_ = card.z < 0.5 ? getFromColor(at) : getToColor(at);
        sum += float4(c_.rgb * c_.a, c_.a);
    }
    sum = lerp(float4(wall * wallColor.a, wallColor.a), sum / ((float)(TAPS)), (float4)(mask));
    return float4(sum.rgb / max(sum.a, 1e-5), sum.a);
}
