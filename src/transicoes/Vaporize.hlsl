// Vaporize, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(0.0, 1.0);
static const float rise = 0.4;
static const float swirl = 0.6;
static const float4 color = float4(0.92, 0.92, 0.94, 1.0);
static const float RAGGED = 0.09;
static const float BAND = 0.12;
static const float LIFE = 0.16;
static const int TAPS = 6;
float hash12(float2 p)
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
    return lerp(lerp(hash12(i), hash12(i + float2(1.0, 0.0)), f.x), lerp(hash12(i + float2(0.0, 1.0)), hash12(i + float2(1.0, 1.0)), f.x), f.y);
}
float fbm(float2 p)
{
    return 0.55 * vnoise(p) + 0.3 * vnoise(p * 2.03 + 5.1) + 0.15 * vnoise(p * 4.1 + 9.7);
}
float2 curl(float2 p)
{
    float e = 0.1;
    float n = vnoise(p);
    float nx = vnoise(p + float2(e, 0.0));
    float ny = vnoise(p + float2(0.0, e));
    return float2(ny - n, n - nx) / e;
}
float sweep(float t)
{
    return t + 0.6 * t * (1.0 - t) * (1.0 - 2.0 * t);
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float4 transition(float2 uv)
{
    float2 dir = length(direction) > 0.0 ? normalize(direction) : float2(0.0, 1.0);
    float2 side = float2(-dir.y, dir.x);
    float2 q = (uv - 0.5) * float2(ratio, 1.0);
    float along = dot(q, dir);
    float across = dot(q, side);
    float ext = 0.5 * (abs(dir.x) * ratio + abs(dir.y));
    float ragged = RAGGED * (2.0 * fbm(q * 2.5 + 1.3) - 1.0);
    float start = -ext - RAGGED;
    float travel = 2.0 * ext + 2.0 * RAGGED + BAND;
    float front = start + travel * sweep(progress) + ragged;
    float gone = smoothstep(0.0, BAND, front - along);
    float4 base = lerp(getFromColor(uv), getToColor(uv), (float4)(gone));
    float height = max(rise, 0.05) * (0.7 + 0.6 * vnoise(float2(across * 3.0 + 2.7, 0.5)));
    float age = (along - front) / height;
    float released = progress - age * LIFE;
    if (age <= 0.0 || age >= 1.0 || released <= 0.0)
    {
        return base;
    }
    float origin = start + travel * sweep(released) + ragged;
    float2 org = q - dir * (along - origin);
    float2 sw = curl(org * 3.0 + dir * progress * 1.5) * (swirl * 0.08 * sqrt(age));
    float2 src = org - sw;
    float2 spreadOut = (side * 0.07 + dir * 0.02) * sqrt(age);
    float4 c_ = ((float4)(0.0));
    for (int i = 0; i < TAPS; i++)
    {
        float t = ((float)(i)) / ((float)(TAPS - 1)) - 0.5;
        float4 img = getFromColor(mirror((src + spreadOut * t) / float2(ratio, 1.0) + 0.5));
        c_ += float4(img.rgb * img.a, img.a);
    }
    c_ = c_.a > 0.0 ? float4(c_.rgb / c_.a, c_.a / ((float)(TAPS))) : ((float4)(0.0));
    float2 wq = (q - 0.6 * sw - dir * (progress * 2.5)) * 4.0;
    float w = fbm(float2(dot(wq, side), dot(wq, dir) * 0.6) + 2.0);
    float density = smoothstep(1.2 * age - 0.2, 1.2 * age + 0.1, w);
    density *= 1.0 - smoothstep(0.3, 1.0, age);
    density *= smoothstep(-ext, -ext + 0.05, origin);
    float pale = smoothstep(0.0, 0.5, age);
    float l = dot(c_.rgb, float3(0.299, 0.587, 0.114));
    c_ = lerp(c_, float4(lerp(((float3)(l)), color.rgb, (float3)(0.7)), c_.a * color.a), (float4)(pale * 0.85));
    c_.rgb = min(c_.rgb + 0.12 * pale * density * (1.0 - density), ((float3)(1.0)));
    float a = density * c_.a;
    float outA = a + base.a * (1.0 - a);
    if (outA <= 0.0)
    {
        return ((float4)(0.0));
    }
    return float4((c_.rgb * a + base.rgb * base.a * (1.0 - a)) / outA, outA);
}
