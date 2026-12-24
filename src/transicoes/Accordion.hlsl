// Accordion, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int pleats = 4;
static const float2 direction = float2(-1.0, 0.0);
static const float shading = 0.7;
static const float perspective = 1.5;
static const float4 backColor = float4(0.0, 0.0, 0.0, 1.0);
static const float LIGHT_SIDE = 0.55;
static const float LIGHT_FRONT = 0.835;
static const float EDGE = 0.0015;
float panelLight(float c_, float s, float facing)
{
    float lambert = (c_ * LIGHT_FRONT + facing * s * LIGHT_SIDE) / LIGHT_FRONT;
    return lerp(1.0, clamp(lambert, 0.08, 1.25), shading);
}
float4 pleated(float f, float c_, float len, float b, float bLen, bool incoming, bool flipA, bool vertical)
{
    float m = 2.0 * ((float)(pleats > 1 ? pleats : 1));
    float s = sqrt(max(1.0 - c_ * c_, 0.0));
    float u = f * m;
    float panel = min(floor(u), m - 1.0);
    float fu = u - panel;
    float tri = 1.0 - abs(gmod(u, 2.0) - 1.0);
    float panelLen = len / m;
    float z = panelLen * s * (1.0 - tri);
    float scale = 1.0 / (1.0 + perspective * z);
    float bb = (b - 0.5 * bLen) / scale / bLen + 0.5;
    float edge = EDGE * min(1.0, 20.0 * s * c_) + 1e-6;
    float cover = clamp(min(bb, 1.0 - bb) * bLen * scale / edge, 0.0, 1.0);
    float a = flipA ? 1.0 - f : f;
    float2 st = clamp(vertical ? float2(bb, a) : float2(a, bb), (float2)(0.0), (float2)(1.0));
    float4 img = incoming ? getToColor(st) : getFromColor(st);
    float facing = gmod(panel, 2.0) < 0.5 ? 1.0 : -1.0;
    float toEdge = min(fu, 1.0 - fu) * panelLen * c_;
    float k = 0.5 + 0.5 * clamp(toEdge / EDGE, 0.0, 1.0);
    float light = lerp(panelLight(c_, s, -facing), panelLight(c_, s, facing), k);
    float valley = 1.0 - tri;
    light *= 1.0 - 0.4 * shading * s * valley * valley;
    return lerp(backColor, float4(img.rgb * light, img.a), (float4)(cover));
}
float4 transition(float2 uv)
{
    bool vertical = abs(direction.y) > abs(direction.x);
    bool positive = vertical ? direction.y > 0.0 : direction.x > 0.0;
    float a = vertical ? uv.y : uv.x;
    if (positive)
    {
        a = 1.0 - a;
    }
    float b = vertical ? uv.x : uv.y;
    float len = vertical ? 1.0 : ratio;
    float bLen = vertical ? ratio : 1.0;
    float p = progress;
    float e = p * p * (3.0 - 2.0 * p);
    e = lerp(p, e, 0.8);
    float cFrom = 1.0 - e;
    float cTo = e;
    if (a < cFrom || cTo <= 0.0)
    {
        return pleated(a / cFrom, cFrom, len, b * bLen, bLen, false, positive, vertical);
    }
    return pleated(1.0 - (1.0 - a) / cTo, cTo, len, b * bLen, bLen, true, positive, vertical);
}
