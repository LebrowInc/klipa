// FilmStrip, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int frames = 2;
static const float shrink = 0.2;
static const float blur = 0.5;
static const float weave = 0.5;
static const float4 filmColor = float4(0.06, 0.05, 0.05, 1.0);
static const float4 holeColor = float4(0.96, 0.93, 0.85, 1.0);
static const float FRAME_LINE = 0.08;
static const float HOLES = 4.0;
static const int SAMPLES = 16;
float dither(float2 cell)
{
    return frac(52.9829189 * frac(dot(cell, float2(0.06711056, 0.00583715))));
}
float4 film(float x, float y, float base, float n, float aa, float holeX, float2 holeSize, float holes)
{
    float pitch = 1.0 + FRAME_LINE;
    float jy = floor(y / pitch);
    float j = base + jy;
    float fy = y - jy * pitch;
    float4 c_ = filmColor;
    if (x >= 0.0 && x <= 1.0 && fy <= 1.0)
    {
        float2 q = float2(x, fy);
        c_ = j < n ? getFromColor(q) : getToColor(q);
    }
    float inside = min(min(x, 1.0 - x) * ratio, min(fy, 1.0 - fy));
    c_ = lerp(filmColor, c_, (float4)(clamp(inside / aa + 0.5, 0.0, 1.0)));
    float hy = gmod(y, pitch / HOLES) - 0.5 * pitch / HOLES;
    float hx = (abs(x - 0.5) - holeX) * ratio;
    float2 dd = abs(float2(hx, hy)) - holeSize + 0.3 * holeSize.x;
    float sd = length(max(dd, (float2)(0.0))) + min(max(dd.x, dd.y), 0.0) - 0.3 * holeSize.x;
    return lerp(c_, holeColor, (float4)(clamp(0.5 - sd / aa, 0.0, 1.0) * holes));
}
float4 transition(float2 uv)
{
    float n = max(((float)(frames)), 1.0);
    float pitch = 1.0 + FRAME_LINE;
    float p = progress;
    float env = smoothstep(0.0, 0.3, p) * (1.0 - smoothstep(0.7, 1.0, p));
    float k = 1.0 - shrink * env;
    float x0 = clamp((p - 0.15) / 0.7, 0.0, 1.0);
    float slip = x0 * x0 * x0 * (x0 * (x0 * 6.0 - 15.0) + 10.0);
    float speed = 30.0 * x0 * x0 * (1.0 - x0) * (1.0 - x0) / 0.7;
    float wob = weave * env;
    float dx = wob * smoothstep(0.0, 0.1, shrink) * (0.006 * sin(p * 47.0) + 0.004 * sin(p * 113.0 + 1.3));
    float dy = wob * 0.012 * sin(p * 71.0 + 0.4) * (1.0 - speed / 2.7);
    float frameSlip = slip * n;
    float base = floor(frameSlip);
    float x = (uv.x - 0.5) / k + 0.5 + dx;
    float y = (uv.y - 0.5) / k + 0.5 + dy + (frameSlip - base) * pitch;
    float aa = 0.002 * min(1.0, 10.0 * env) * min(1.0, 20.0 * shrink) + 1e-4;
    float margin = 0.5 * shrink / max(1.0 - shrink, 0.01);
    float holeX = 0.5 + 0.5 * margin;
    float2 holeSize = float2(0.28 * margin * ratio, 0.11 * pitch / HOLES);
    float holes = smoothstep(0.0, 0.02, margin);
    float len = blur * 0.06 * speed * n;
    float4 color = ((float4)(0.0));
    if (len < 1e-5)
    {
        color = film(x, y, base, n, aa, holeX, holeSize, holes);
    }
    else
    {
        float jitter = dither(floor(uv * float2(ratio, 1.0) * 540.0));
        for (int i = 0; i < SAMPLES; i++)
        {
            float t = (((float)(i)) + jitter) / ((float)(SAMPLES)) - 0.5;
            float4 c_ = film(x, y + t * len, base, n, aa, holeX, holeSize, holes);
            color += float4(c_.rgb * c_.a, c_.a);
        }
        color /= ((float)(SAMPLES));
        color.rgb = color.a > 0.0 ? color.rgb / color.a : ((float3)(0.0));
    }
    color.rgb *= 1.0 - 0.08 * wob * (0.5 + 0.5 * sin(p * 157.0));
    return color;
}
