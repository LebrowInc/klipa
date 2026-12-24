// RingSpin, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int rings = 6;
static const bool square = false;
static const int turns = 1;
static const float stagger = 0.5;
static const float blur = 0.6;
static const float settle = 0.5;
static const float2 center = float2(0.5, 0.5);
static const float PI = 3.141592653589793;
static const float SETTLE = 0.2;
static const float GAP = 0.0035;
static const float RIM = 0.012;
static const float EDGE = 0.0015;
float2 mirrorUV(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float2 rotate(float2 v, float a)
{
    float c_ = cos(a), s = sin(a);
    return float2(c_ * v.x + s * v.y, c_ * v.y - s * v.x);
}
float ringDelay(float n)
{
    float m = max(n - 1.0, 1.0);
    return min(clamp(stagger, 0.0, 0.8) / m, 0.7 / (1.0 + 0.7 * m));
}
float ringTime(float i, float n)
{
    float d = ringDelay(n);
    return progress >= 1.0 ? 1.0 : clamp((progress - d * i) / (1.0 - d * (n - 1.0)), 0.0, 1.0);
}
float activity(float i, float n)
{
    float t = ringTime(i, n);
    return smoothstep(0.0, 0.08, t) * (1.0 - smoothstep(0.88, 1.0, t));
}
float spin(float t, float total)
{
    float amp = 0.1 * settle * ((float)sign(total));
    float stopT = 1.0 - SETTLE;
    float v1 = amp * PI * stopT / (total * SETTLE);
    float u = clamp(t / stopT, 0.0, 1.0);
    float b = clamp((t - stopT) / SETTLE, 0.0, 1.0);
    return total * (u * u * (3.0 - 2.0 * u) + v1 * (u * u * u - u * u)) + amp * sin(PI * b) * (1.0 - b) * (1.0 - b);
}
float4 transition(float2 uv)
{
    float2 aspect = float2(ratio, 1.0);
    float2 c_ = (uv - center) * aspect;
    float r = square ? max(abs(c_.x), abs(c_.y)) : length(c_);
    float n = clamp(((float)(rings)), 1.0, 12.0);
    float2 far = max(center, 1.0 - center) * aspect;
    float w = (square ? max(far.x, far.y) : length(far)) / n;
    float f = r / w;
    float i = min(floor(f), n - 1.0);
    float t = ringTime(i, n);
    float4 col = (float4)0;
    if (t <= 0.0)
    {
        col = getFromColor(uv);
    }
    else
    {
        if (t >= 1.0)
        {
            col = getToColor(uv);
        }
        else
        {
            float total = 2.0 * PI * max(((float)(turns)), 1.0) * (gmod(i, 2.0) < 0.5 ? 1.0 : -1.0);
            float a = spin(t, total);
            float u = min(t / (1.0 - SETTLE), 1.0);
            float omega = abs(total) * 6.0 * u * (1.0 - u) / ((1.0 - SETTLE) * (1.0 - ringDelay(n) * (n - 1.0)));
            float span = blur * min(omega * 0.015, 0.1 / max(r, 0.01));
            float m = smoothstep(0.3, 0.5, t);
            col = ((float4)(0.0));
            float ws = 0.0;
            for (int k = 0; k < 8; k++)
            {
                float x = ((float)(k)) / 7.0 - 0.5;
                float2 q = mirrorUV(rotate(c_, a + span * x) / aspect + center);
                float4 s = lerp(getFromColor(q), getToColor(q), (float4)(m));
                col += (1.0 - abs(x)) * s;
                ws += 1.0 - abs(x);
            }
            col /= ws;
        }
    }
    float bj = clamp(floor(f + 0.5), 1.0, max(n - 1.0, 1.0));
    float act = n > 1.5 ? max(activity(bj - 1.0, n), activity(bj, n)) : 0.0;
    float d = (f - bj) * w;
    float2 nr = square ? (abs(c_.x) > abs(c_.y) ? float2(((float)sign(c_.x)), 0.0) : float2(0.0, ((float)sign(c_.y)))) : c_ / max(r, 1e-4);
    float light = -((float)sign(d)) * dot(nr, float2(-0.6, 0.8)) * (1.0 - smoothstep(GAP, GAP + RIM, abs(d))) * act;
    col.rgb = light > 0.0 ? lerp(col.rgb, ((float3)(col.a)), (float3)(0.35 * light)) : col.rgb * (1.0 + 0.45 * light);
    col.rgb *= 1.0 - 0.85 * act * (1.0 - smoothstep(GAP - EDGE, GAP + EDGE, abs(d)));
    return col;
}
