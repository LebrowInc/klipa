// FilmBurn, de Anastasia Dunbar. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float Seed = 2.31;
float sigmoid(float x, float a)
{
    float b = pow(x * 2.0, a) / 2.0;
    if (x > 0.5)
    {
        b = 1.0 - pow(2.0 - (x * 2.0), a) / 2.0;
    }
    return b;
}
float rand(float co)
{
    return frac(sin((co * 24.9898) + Seed) * 43758.5453);
}
float rand(float2 co)
{
    return frac(sin(dot(co.xy, float2(12.9898, 78.233))) * 43758.5453);
}
float apow(float a, float b)
{
    return pow(abs(a), b) * ((float)sign(b));
}
float3 pow3(float3 a, float3 b)
{
    return float3(apow(a.r, b.r), apow(a.g, b.g), apow(a.b, b.b));
}
float ease(float x)
{
    return x > 0.5 ? 1.0 - 2.0 * (1.0 - x) * (1.0 - x) : 2.0 * x * x;
}
float random(float2 co, float k)
{
    return frac(sin(dot(co + 10.0, float2(12.9898 + (k * 0.5), 78.233 + Seed))) * 43758.5453);
}
float4 corners(float2 co, float k)
{
    float2 c_ = floor(co);
    return float4(random(c_, k), random(c_ + float2(1.0, 0.0), k), random(c_ + float2(0.0, 1.0), k), random(c_ + float2(1.0, 1.0), k));
}
float bilinear(float4 v, float2 co)
{
    float x = ease(frac(co.x));
    return lerp(lerp(v.x, v.y, x), lerp(v.z, v.w, x), ease(frac(co.y)));
}
float smooth_random(float2 co, float shft)
{
    return bilinear(lerp(corners(co, floor(shft)), corners(co, floor(shft + 1.0)), (float4)(ease(frac(shft)))), co);
}
float4 transition(float2 p)
{
    float3 f = ((float3)(0.0));
    for (float i = 0.0; i < 13.0; i++)
    {
        f += sin(((p.x * rand(i) * 6.0) + (progress * 8.0)) + rand(i + 1.43)) * sin(((p.y * rand(i + 4.4) * 6.0) + (progress * 6.0)) + rand(i + 2.4));
        float x = p.x - bilinear(corners(((float2)(progress * 1.3)), i + 1.0), ((float2)(progress * 1.3)));
        float sharp = lerp(20.0, 70.0, rand(i));
        if (abs(x) * sharp < 1.0)
        {
            f += 1.0 - clamp(length(float2(x, p.y - smooth_random(((float2)(progress * 0.5)), i + 6.25))) * sharp, 0.0, 1.0);
        }
    }
    f += 4.0;
    f /= 11.0;
    f = pow3(f * float3(1.0, 0.7, 0.6), float3(1.0, 2.0 - sin(progress * 3.14159265358979323), 1.3));
    f *= sin(progress * 3.14159265358979323);
    p -= 0.5;
    p *= 1.0 + (smooth_random(((float2)(progress * 5.0)), 6.3) * sin(progress * 3.14159265358979323) * 0.05);
    p += 0.5;
    float bluramount = sin(progress * 3.14159265358979323) * 0.03;
    float turned = sigmoid(progress, 10.0);
    float4 blurred_image = ((float4)(0.0));
    float2 dir = float2(1.0, 0.0);
    float2 turn = float2(cos(412.5296125), sin(412.5296125));
    for (float i = 0.0; i < 50.0; i++)
    {
        float2 q = dir * (rand(float2(i, p.x + p.y)) + bluramount);
        float2 uv2 = p + (q * bluramount);
        blurred_image += lerp(getFromColor(uv2), getToColor(uv2), (float4)(turned));
        dir = float2(dir.x * turn.x - dir.y * turn.y, dir.x * turn.y + dir.y * turn.x);
    }
    blurred_image /= 50.0;
    return blurred_image + float4(f, 0.0);
}
