// Crumple, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int creases = 16;
static const float size = 0.2;
static const float2 direction = float2(1.0, 0.4);
static const float4 paper = float4(0.96, 0.95, 0.91, 1.0);
static const float4 shadow = float4(0.0, 0.0, 0.0, 0.45);
static const float PI = 3.14159265;
float2 hash2(float2 p)
{
    p = float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)));
    return frac(sin(p) * 43758.5453);
}
float2x2 rot(float a)
{
    float s = sin(a);
    float c_ = cos(a);
    return float2x2(c_, -s, s, c_);
}
float frame(float2 a)
{
    return min(0.5 * ratio / max(abs(a.x), 1e-4), 0.5 / max(abs(a.y), 1e-4));
}
float outline(float2 a, float c_, float k, float radius)
{
    float rect = frame(a);
    float th = atan2(a.y, a.x);
    float buckle = 0.03 + 0.05 * abs(sin(4.0 * th + 0.7)) + 0.03 * abs(sin(9.0 * th + 2.0)) + 0.015 * abs(sin(23.0 * th + 1.3));
    float i = floor((th / (2.0 * PI) + 0.5) * 9.0);
    float a0 = i * 2.0 * PI / 9.0 - PI;
    float a1 = a0 + 2.0 * PI / 9.0;
    float2 v0 = float2(cos(a0), sin(a0)) * (0.78 + 0.27 * hash2(float2(gmod(i, 9.0), 3.0)).x);
    float2 v1 = float2(cos(a1), sin(a1)) * (0.78 + 0.27 * hash2(float2(gmod(i + 1.0, 9.0), 3.0)).x);
    float2 e = v1 - v0;
    float ball = radius * (v0.x * e.y - v0.y * e.x) / (a.x * e.y - a.y * e.x);
    return lerp(rect * lerp(1.0, 0.75, c_) * (1.0 - c_ * buckle), ball, k);
}
void fold(float2 x, float seed, int n, float2 span, float len, float c_, float px, float weight, inout float2 grad, inout float2 shift, inout float valley, inout float ridge)
{
    float tilt = 2.0 / sqrt(((float)(n)));
    for (int i = 0; i < 32; i++)
    {
        if (i >= n)
        {
            break;
        }
        float fi = ((float)(i));
        float2 h = hash2(float2(fi, seed));
        float2 g = hash2(float2(fi, seed + 11.8));
        float2 o = (h - 0.5) * 2.0 * span;
        float2 nrm = float2(cos(2.0 * PI * g.x), sin(2.0 * PI * g.x));
        float d = dot(x - o, nrm);
        float along = dot(x - o, float2(-nrm.y, nrm.x));
        float l = len * (0.5 + g.y);
        float start = 0.4 * fi / ((float)(n));
        float act = weight * smoothstep(start, start + 0.3, c_) * (1.0 - smoothstep(0.5 * l, l, abs(along)));
        float amp = (h.x > 0.5 ? 1.0 : -1.0) * (0.5 + 0.5 * h.y);
        float side = d / (abs(d) + px);
        grad += act * amp * side * nrm * tilt;
        shift += act * 0.03 * side * nrm;
        float line_ = 1.0 - smoothstep(0.0, 2.0 * px, abs(d));
        if (amp < 0.0)
        {
            valley += act * line_;
        }
        else
        {
            ridge += act * line_ * amp;
        }
    }
}
float4 transition(float2 uv)
{
    float4 b = getToColor(uv);
    float c_ = smoothstep(0.0, 0.6, progress);
    float k = smoothstep(0.1, 0.62, progress);
    float t = smoothstep(0.58, 1.0, progress);
    t *= t;
    float2 dir = length(direction) > 0.0 ? normalize(direction) : float2(1.0, 0.0);
    float radius = max(size, 0.01) * lerp(1.0, 0.6, t);
    float reach = 0.5 * (abs(dir.x) * ratio + abs(dir.y)) + 1.2 * radius + 0.3;
    float bend = dir.x < 0.0 ? -1.0 : 1.0;
    float2 center = dir * reach * t + float2(-dir.y, dir.x) * 0.15 * bend * sin(PI * t);
    float angle = 0.6 * c_ - 5.0 * bend * t;
    float lift = 0.012 * c_ + 0.06 * t;
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float2 sp = mul((p - center - float2(0.6, -1.0) * lift), rot(angle));
    float sl = length(sp);
    float sd = sl - outline(sl > 1e-5 ? sp / sl : float2(1.0, 0.0), c_, k, radius);
    float blur = 0.005 + 1.2 * lift;
    float4 col = float4(lerp(b.rgb, shadow.rgb, (float3)(shadow.a * c_ * (1.0 - smoothstep(-blur, blur, sd)))), b.a);
    float2 q = mul((p - center), rot(angle));
    float l = length(q);
    float2 dq = l > 1e-5 ? q / l : float2(1.0, 0.0);
    float edge = outline(dq, c_, k, radius);
    float aa = 0.003 * smoothstep(0.0, 0.1, progress) + 1e-5;
    float inside = 1.0 - smoothstep(-aa, aa, l - edge);
    if (inside <= 0.0)
    {
        return col;
    }
    float r = l / edge;
    float rect = frame(dq);
    float2 s = dq * rect * lerp(r, r * (0.6 + 0.4 * r), k);
    int count = creases < 1 ? 1 : creases;
    float2 grad = ((float2)(0.0));
    float2 shift = ((float2)(0.0));
    float valley = 0.0;
    float ridge = 0.0;
    fold(s, 7.3, count, 0.45 * float2(ratio, 1.0), 0.6, c_, 0.003 * rect / edge, 1.0 - 0.8 * k, grad, shift, valley, ridge);
    float2 g2 = ((float2)(0.0));
    float2 s2 = ((float2)(0.0));
    float v2 = 0.0;
    float r2 = 0.0;
    fold(q / radius, 2.9, count, ((float2)(0.7)), 8.0, k, 0.003 / radius, k, g2, s2, v2, r2);
    grad += g2 * 0.8;
    float2 piece = s + shift + s2 * 3.0;
    float rr = clamp(l / (radius * 1.1), 0.0, 1.0);
    float3 sphere = float3(q / (radius * 1.1) * k * 0.8, sqrt(1.0 - 0.64 * rr * rr * k));
    float3 n = normalize(sphere + float3(grad, 0.0));
    n.xy = mul(n.xy, rot(-angle));
    float3 light = normalize(float3(-0.5, 0.6, 0.8));
    float diffuse = max(dot(n, light), 0.0);
    float3 hv = normalize(light + float3(0.0, 0.0, 1.0));
    float spec = max(pow(max(dot(n, hv), 0.0), 20.0) - pow(hv.z, 20.0), 0.0);
    float level = light.z;
    float relief = min(2.0 * c_, 1.0);
    float shade = 1.0 + relief * ((0.12 + diffuse) / (0.12 + level) - 1.0) + 0.7 * spec * relief;
    shade -= 0.2 * relief * min(valley, 1.0);
    shade *= 1.0 - 0.3 * k * smoothstep(0.6, 1.0, r);
    float2 f = piece / float2(ratio, 1.0) + 0.5;
    float4 img = getFromColor(1.0 - abs(1.0 - gmod(f, (float2)(2.0))));
    img.rgb = lerp(img.rgb, paper.rgb, (float3)(0.6 * min(ridge, 1.0) * paper.a * c_));
    float4 ball = float4(img.rgb * shade, img.a);
    float m = inside * ball.a;
    float4 o = float4(lerp(col.rgb * col.a, ball.rgb, (float3)(m)), lerp(col.a, 1.0, m));
    return o.a > 0.0 ? float4(o.rgb / o.a, o.a) : ((float4)(0.0));
}
