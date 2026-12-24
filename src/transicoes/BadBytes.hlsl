// BadBytes, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float rows = 30.0;
static const float tint = 0.55;
static const int EVENTS = 9;
float hash(float n)
{
    float q = frac(n * 0.1031 + 0.37);
    q *= q + 33.33;
    return frac(q * (q + q));
}
float luma(float3 c_)
{
    return dot(c_, float3(0.299, 0.587, 0.114));
}
float4 transition(float2 uv)
{
    float p = progress;
    float2 n = floor(float2(rows * ratio, rows));
    float2 b = min(floor(uv * n), n - 1.0);
    float d = (n.y - 1.0 - b.y) * n.x + b.x;
    float shift = 0.0, chroma = 0.0, seg = 0.0;
    float3 dc = ((float3)(0.0));
    for (int i = 0; i < EVENTS; i++)
    {
        float f = ((float)(i)), h = hash(f + 3.0);
        if (d < floor(n.x * n.y * (f + 0.8 * h) / ((float)(EVENTS))))
        {
            break;
        }
        float on = 0.03 + 0.4 * hash(f + 41.0), off = 0.6 + 0.36 * hash(f + 19.0);
        seg = f + 1.0;
        if (p < on || p > off)
        {
            continue;
        }
        float restart = 1.0 + floor(3.0 * (p - on) / (off - on));
        shift += floor((h - 0.5) * 0.5 * n.x) * (0.5 + 0.5 * restart);
        chroma += floor((hash(f + 77.0) - 0.5) * 8.0);
        dc += (float3(hash(f + 5.0 + restart), hash(f + 25.0), hash(f + 61.0)) - 0.5) * 1.6 * (gmod(f, 2.0) * 2.0 - 1.0);
    }
    dc /= 1.0 + 0.9 * length(dc);
    float2 q = float2(frac(uv.x + floor(shift) / n.x), uv.y);
    float2 r = float2(frac(uv.x + (floor(shift) + chroma) / n.x), uv.y);
    bool incoming = p > 0.3 + 0.4 * hash(seg + 11.0);
    float4 c_ = incoming ? getToColor(q) : getFromColor(q);
    float3 hue = incoming ? getToColor(r).rgb : getFromColor(r).rgb;
    float3 col = luma(c_.rgb) + (hue - luma(hue)) * (1.0 + 0.8 * min(length(dc), 1.0));
    col += tint * (dc - 0.6 * luma(dc));
    return float4(clamp(col, (float3)(0.0), (float3)(1.0)), c_.a);
}
