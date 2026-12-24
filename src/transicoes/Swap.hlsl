// Swap, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float reflection = 0.4;
static const float perspective = 0.2;
static const float depth = 3.0;
static const float4 black = ((float4)(0.0));
static const float2 boundMin = float2(0.0, 0.0);
static const float2 boundMax = float2(1.0, 1.0);
bool inBounds(float2 p)
{
    return all(((boundMin) < (p))) && all(((p) < (boundMax)));
}
float2 project(float2 p)
{
    return p * float2(1.0, -1.2) + float2(0.0, -0.02);
}
float4 bgColor(float2 p, float2 pfr, float2 pto)
{
    float4 c_ = black;
    pfr = project(pfr);
    if (inBounds(pfr))
    {
        c_ += lerp(black, getFromColor(pfr), (float4)(reflection * lerp(1.0, 0.0, pfr.y)));
    }
    pto = project(pto);
    if (inBounds(pto))
    {
        c_ += lerp(black, getToColor(pto), (float4)(reflection * lerp(1.0, 0.0, pto.y)));
    }
    return c_;
}
float4 transition(float2 p)
{
    float2 pfr = (float2)0, pto = ((float2)(-1.0));
    float size = lerp(1.0, depth, progress);
    float persp = perspective * progress;
    pfr = (p + float2(-0.0, -0.5)) * float2(size / (1.0 - perspective * progress), size / (1.0 - size * persp * p.x)) + float2(0.0, 0.5);
    size = lerp(1.0, depth, 1.0 - progress);
    persp = perspective * (1.0 - progress);
    pto = (p + float2(-1.0, -0.5)) * float2(size / (1.0 - perspective * (1.0 - progress)), size / (1.0 - size * persp * (0.5 - p.x))) + float2(1.0, 0.5);
    if (progress < 0.5)
    {
        if (inBounds(pfr))
        {
            return getFromColor(pfr);
        }
        if (inBounds(pto))
        {
            return getToColor(pto);
        }
    }
    if (inBounds(pto))
    {
        return getToColor(pto);
    }
    if (inBounds(pfr))
    {
        return getFromColor(pfr);
    }
    return bgColor(p, pfr, pto);
}
