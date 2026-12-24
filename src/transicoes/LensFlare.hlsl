// LensFlare, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float angle = -12.0;
static const float height = 0.18;
static const float intensity = 1.0;
#define color c[3].rgb
static const int BLOOM_TAPS = 12;
static const int GHOSTS = 6;
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float4 premultiplied(float4 c_)
{
    return float4(c_.rgb * c_.a, c_.a);
}
float4 frame(float2 st, float m)
{
    if (m <= 0.0)
    {
        return premultiplied(getFromColor(st));
    }
    if (m >= 1.0)
    {
        return premultiplied(getToColor(st));
    }
    return lerp(premultiplied(getFromColor(st)), premultiplied(getToColor(st)), (float4)(m));
}
float3 highlight(float4 c_)
{
    float lum = dot(c_.rgb, float3(0.2126, 0.7152, 0.0722));
    return c_.rgb * smoothstep(0.55, 0.95, lum);
}
float4 transition(float2 uv)
{
    float p = progress;
    float env = 4.0 * p * (1.0 - p);
    float peak = pow(env, 24.0);
    float2 aspect = float2(ratio, 1.0);
    float2 q = (uv - 0.5) * aspect;
    float r = radians(angle);
    float2 dir = float2(cos(r), -sin(r));
    float2 normal = float2(-dir.y, dir.x);
    float t = p - 0.5;
    float travel = 0.5 * (abs(dir.x) * ratio + abs(dir.y)) + 0.3;
    float along = travel * (2.0 * t) * (0.55 + 1.8 * t * t);
    float2 src = dir * along + normal * height;
    float2 d = q - src;
    float dist = length(d);
    float k = intensity * env;
    float cut = lerp(0.2, 0.06, clamp(intensity, 0.0, 1.0));
    float s = clamp((p - 0.5 + cut) / (2.0 * cut), 0.0, 1.0);
    float soft = 0.3;
    float reach = 0.5 * length(aspect) + length(src) + soft;
    float front = s * (reach + soft);
    float m = smoothstep(front, front - soft, dist);
    float4 base = frame(uv, m);
    float ax = abs(d.x);
    float ay = abs(d.y);
    float thin = exp(-ay * 140.0) * exp(-ax * 0.7);
    float wide = exp(-ay * 30.0) * exp(-ax * 1.6);
    float3 tint = color;
    float3 streak = (thin * lerp(((float3)(1.0)), tint, (float3)(smoothstep(0.0, 0.3, ax))) + 0.5 * wide * tint) * 3.0;
    float3 core = float3(1.0, 0.97, 0.92) * exp(-dist * dist * 600.0) * 3.0 + lerp(((float3)(1.0)), tint, (float3)(0.5)) * exp(-dist * 7.0) * 0.6;
    float3 ghosts = ((float3)(0.0));
    for (int i = 0; i < GHOSTS; i++)
    {
        float fi = ((float)(i));
        float f = -0.45 + 0.42 * fi + 0.08 * sin(fi * 2.3);
        float2 g = -src * f;
        float size = 0.025 + 0.06 * frac(fi * 0.618 + 0.2);
        float gd = length(q - g) / size;
        float disc = smoothstep(1.0, 0.8, gd) * (0.35 + 0.65 * smoothstep(0.4, 0.95, gd));
        float3 hue = lerp(tint, float3(1.0, 0.65, 0.35), (float3)(frac(fi * 0.53)));
        hue = lerp(hue, float3(0.5, 1.0, 0.6), (float3)(step(4.5, fi) * 0.6));
        ghosts += disc * hue * 0.45;
    }
    float3 bloom = ((float3)(0.0));
    if (peak > 1e-3)
    {
        float radius = 0.06 * env;
        for (int i = 0; i < BLOOM_TAPS; i++)
        {
            float fi = ((float)(i));
            float a = fi * 2.39996;
            float rr = radius * sqrt((fi + 0.5) / ((float)(BLOOM_TAPS)));
            float2 o = float2(cos(a), sin(a)) * rr / aspect;
            bloom += highlight(frame(mirror(uv + o), m));
        }
        bloom /= ((float)(BLOOM_TAPS));
    }
    float3 glare = lerp(((float3)(1.0)), tint, (float3)(0.5)) * peak * (0.45 + 2.2 * exp(-dist * 3.0));
    float3 light = k * (streak + core + ghosts) + intensity * (bloom * 2.5 * peak + glare);
    light = 1.0 - exp(-light);
    float3 c_ = base.rgb + light * base.a - base.rgb * light;
    if (base.a <= 0.0)
    {
        return ((float4)(0.0));
    }
    return float4(clamp(c_ / base.a, (float3)(0.0), (float3)(1.0)), base.a);
}
