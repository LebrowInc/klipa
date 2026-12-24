// BrushWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float strokes = 4.0;
static const float angle = -7.0;
static const float roughness = 0.6;
static const float waviness = 0.5;
static const float PI = 3.141592653589793;
float hash(float2 p)
{
    float3 p3 = frac(((float3)(p.xyx)) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}
float vnoise(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    return lerp(lerp(hash(i), hash(i + float2(1.0, 0.0)), f.x), lerp(hash(i + float2(0.0, 1.0)), hash(i + float2(1.0, 1.0)), f.x), f.y);
}
float bristles(float t, float u, float seed)
{
    return 0.6 * vnoise(float2(t * 26.0 + seed, u * 1.3 + seed)) + 0.4 * vnoise(float2(t * 8.0 - seed, u * 0.7));
}
float2 stroke(float k, float t, float u, float U, float n, float h)
{
    float dir = gmod(k, 2.0) < 0.5 ? 1.0 : -1.0;
    float x = u * dir;
    float dur = min(1.0, 1.8 / (n + 0.8));
    float start = n > 1.0 ? k * (1.0 - dur) / (n - 1.0) : 0.0;
    float s = clamp((progress - start) / dur, 0.0, 1.0);
    s = lerp(s, s * s * (3.0 - 2.0 * s), 0.7);
    float r = roughness;
    float lag = (0.15 + 0.6 * r) * h;
    float dry = (0.1 + 0.9 * r) * h;
    float head = lerp(-U, U + lag + 0.3 * h + 1.15 * dry + 0.01, s);
    float b = bristles(t, k * 3.7, k * 17.0);
    float front = head - lag * (1.0 - b) - 0.3 * h * t * t;
    float streak = bristles(t * 1.7, x * 2.0 / h, k * 5.0 + 9.0);
    float along = clamp(((front - x) / (dry + 0.001) - 0.1 - 0.8 * streak) * 6.0, 0.0, 1.0);
    float fringe = 0.1 + 0.7 * r;
    float e = (abs(t) - 1.0) / fringe;
    float reach = 0.5 + 0.5 * vnoise(float2(x * 2.5 / h, k * 7.0 + (t > 0.0 ? 3.0 : 0.0)));
    float hair = clamp(bristles(t * 1.4, x * 3.0 / h, k * 11.0 + 3.0) * 2.0 - 0.5, 0.0, 1.0);
    float side = clamp((reach * hair - e) * 12.0 + 1.0, 0.0, 1.0);
    float cover = along * side;
    float wet = (1.0 - clamp((progress - start - dur) / 0.25, 0.0, 1.0)) * min(1.0, (1.0 - progress) * 6.0);
    return float2(cover, cover * wet * (bristles(t * 2.0, x * 2.0 / h, k) - 0.5));
}
float4 transition(float2 uv)
{
    float a = angle * PI / 180.0;
    float c_ = cos(a);
    float sn = sin(a);
    float2 q = (uv - 0.5) * float2(ratio, 1.0);
    float u = c_ * q.x + sn * q.y;
    float v = -sn * q.x + c_ * q.y;
    float U = 0.5 * (abs(c_) * ratio + abs(sn));
    float V_ = 0.5 * (abs(sn) * ratio + abs(c_));
    float n = max(1.0, floor(strokes + 0.5));
    float h = 2.0 * V_ / n;
    float A = 0.12 * waviness * h;
    float w = v + A * sin(u * 5.0 / U + v * 2.0 / h + 1.3) + 0.5 * A * sin(u * 11.0 / U - v * 3.0 / h);
    float y = (V_ + 1.5 * A - w) / (2.0 * V_ + 3.0 * A) * n;
    float hh = (2.0 * V_ + 3.0 * A) / n;
    float k = clamp(floor(y), 0.0, n - 1.0);
    float cover = 0.0;
    float shade = 0.0;
    for (int i = -1; i <= 1; i++)
    {
        float j = k + ((float)(i));
        if (j >= 0.0 && j <= n - 1.0)
        {
            float2 s = stroke(j, (y - j - 0.5) * 2.0, u, U, n, hh);
            cover = max(cover, s.x);
            shade = lerp(shade, s.y, s.x);
        }
    }
    float4 from = getFromColor(uv);
    float4 to = getToColor(uv);
    to.rgb = min(to.rgb * (1.0 + 0.2 * shade), (float3)(1.0));
    return lerp(from, to, (float4)(cover));
}
