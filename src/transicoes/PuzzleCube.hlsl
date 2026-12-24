// PuzzleCube, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int size = 3;
static const float gap = 0.012;
static const float shading = 0.6;
static const float4 background = float4(0.04, 0.04, 0.05, 1.0);
static const float PI = 3.141592653589793;
static const float STAGGER = 0.45;
static const float EDGE = 0.0012;
float gridSize()
{
    return ((float)(size < 2 ? 2 : (size > 8 ? 8 : size)));
}
float groupLength(float m)
{
    return m > 0.0 ? 1.0 + (m - 1.0) * STAGGER : 0.0;
}
float3 timeline(float n)
{
    float lenEven = groupLength(floor((n + 1.0) * 0.5));
    float lenOdd = groupLength(floor(n * 0.5));
    float u = clamp((progress - 0.05) / 0.85, 0.0, 1.0) * (2.0 * lenEven + lenOdd);
    return float3(u, lenEven, lenOdd);
}
float turnTime(float3 tl, bool isCol, float idx, float n)
{
    float k = isCol ? idx : n - 1.0 - idx;
    bool odd = gmod(k, 2.0) > 0.5;
    if (odd && !isCol)
    {
        return 0.0;
    }
    float start = (odd ? 2.0 * tl.y : (isCol ? 0.0 : tl.y)) + floor(k * 0.5) * STAGGER;
    return clamp(tl.x - start, 0.0, 1.0);
}
float turnDir(bool isCol, float idx)
{
    return gmod(idx + (isCol ? 0.0 : 1.0), 2.0) < 0.5 ? 1.0 : -1.0;
}
float turnAngle(float t)
{
    return 0.5 * PI * lerp(t, t * t * (3.0 - 2.0 * t), 0.8);
}
float faceMask(float2 fp, float n, float g)
{
    if (g <= 0.0)
    {
        return 1.0;
    }
    float2 cell = float2(ratio, 1.0) / n;
    float2 c_ = fp / cell;
    float2 r = floor(c_ + 0.5);
    float2 d = abs(c_ - r) * cell;
    d.x = (r.x < 0.5 || r.x > n - 0.5) ? 1.0 : d.x;
    d.y = (r.y < 0.5 || r.y > n - 0.5) ? 1.0 : d.y;
    float e = min(EDGE, 0.5 * g);
    return smoothstep(0.5 * g - e, 0.5 * g + e, min(d.x, d.y));
}
bool isDone(float3 tl, float2 fp, float n)
{
    float2 cell = clamp(floor(fp / (float2(ratio, 1.0) / n)), (float2)(0.0), (float2)(n - 1.0));
    return turnTime(tl, true, cell.x, n) >= 1.0 || turnTime(tl, false, cell.y, n) >= 1.0;
}
float4 sticker(float2 fp, bool incoming, float light, float n, float g)
{
    float2 uv = clamp(fp / float2(ratio, 1.0), (float2)(0.0), (float2)(1.0));
    float4 img = incoming ? getToColor(uv) : getFromColor(uv);
    float4 body = float4(background.rgb * light, background.a);
    return lerp(body, float4(img.rgb * light, img.a), (float4)(faceMask(fp, n, g)));
}
float lighting(float3 nrm, bool isCol)
{
    float3 l = normalize(float3(-0.35, 0.55, 1.0));
    if (isCol)
    {
        l = l.yxz;
    }
    return 1.0 - shading * (1.0 - clamp(dot(nrm, l) / l.z, 0.0, 1.0));
}
float2 rot(float2 v, float a)
{
    float c_ = cos(a), s = sin(a);
    return float2(c_ * v.x - s * v.y, s * v.x + c_ * v.y);
}
float4 sliceHit(float3 o, float3 d, float a0, float w, float S, float a)
{
    float2 lo = rot(o.yz - float2(0.5 * S, -0.5 * S), -a);
    float2 ld = rot(d.yz, -a);
    ld = float2(abs(ld.x) < 1e-6 ? 1e-6 : ld.x, abs(ld.y) < 1e-6 ? 1e-6 : ld.y);
    float dx = abs(d.x) < 1e-6 ? 1e-6 : d.x;
    float3 t1_ = float3((a0 - o.x) / dx, (-0.5 * S - lo) / ld);
    float3 t2_ = float3((a0 + w - o.x) / dx, (0.5 * S - lo) / ld);
    float3 tn = min(t1_, t2_);
    float3 tf = max(t1_, t2_);
    float tNear = max(tn.x, max(tn.y, tn.z));
    float tFar = min(tf.x, min(tf.y, tf.z));
    if (tNear > tFar || tNear <= 0.0)
    {
        return ((float4)(-1.0));
    }
    float2 q = (lo + tNear * ld) / (0.5 * S);
    float across = o.x + tNear * d.x;
    if (tn.x >= tn.y && tn.x >= tn.z)
    {
        return float4(tNear, 4.0, across, ((float)sign(-dx)));
    }
    if (tn.y > tn.z)
    {
        return float4(tNear, ld.x < 0.0 ? 2.0 : 3.0, across, q.y);
    }
    return float4(tNear, ld.y < 0.0 ? 0.0 : 1.0, across, q.x);
}
float4 sliceColor(float4 hit, float3 tl, bool isCol, float a, float dir, float S, float n, float g)
{
    float f = hit.y;
    if (f > 3.5)
    {
        return float4(background.rgb * lighting(float3(hit.w, 0.0, 0.0), isCol), background.a);
    }
    float2 nl = f < 0.5 ? float2(0.0, 1.0) : f < 1.5 ? float2(0.0, -1.0) : f < 2.5 ? float2(1.0, 0.0) : float2(-1.0, 0.0);
    float light = lighting(float3(0.0, rot(nl, a)), isCol);
    bool front = f < 0.5;
    bool coming = nl.x * dir > 0.5;
    if (!front && !coming)
    {
        return float4(background.rgb * light, background.a);
    }
    float r = 0.5 * S * (1.0 + (front ? hit.w : -dir * hit.w));
    float2 fp = isCol ? float2(hit.z, r) : float2(r, hit.z);
    return sticker(fp, coming || isDone(tl, fp, n), light, n, g);
}
float4 transition(float2 uv)
{
    float n = gridSize();
    float3 tl = timeline(n);
    float g = gap * smoothstep(0.0, 0.1, progress) * (1.0 - smoothstep(0.9, 1.0, progress));
    float2 P = float2(uv.x * ratio, uv.y);
    bool isCol = tl.x < tl.y || tl.x >= 2.0 * tl.y;
    float w = (isCol ? ratio : 1.0) / n;
    float S = isCol ? 1.0 : ratio;
    float2 pp = isCol ? P : P.yx;
    float3 o = float3(isCol ? float2(0.5 * ratio, 0.5) : float2(0.5, 0.5 * ratio), 1.2 + 0.6 * max(ratio, 1.0));
    float3 d = float3(pp, 0.0) - o;
    float k0 = clamp(floor(pp.x / w), 0.0, n - 1.0);
    float t0_ = turnTime(tl, isCol, k0, n);
    float nearest = 1.0;
    float4 color = (float4)0;
    if (t0_ <= 0.0 || t0_ >= 1.0)
    {
        color = isDone(tl, P, n) ? getToColor(uv) : getFromColor(uv);
        color = lerp(background, color, (float4)(faceMask(P, n, g)));
        for (int j = -1; j <= 1; j += 2)
        {
            float k = k0 + ((float)(j));
            if (k < 0.0 || k > n - 1.0)
            {
                continue;
            }
            float tk = turnTime(tl, isCol, k, n);
            if (tk <= 0.0 || tk >= 1.0)
            {
                continue;
            }
            float dist = abs(pp.x - (k + 0.5) * w) - 0.5 * w;
            color.rgb *= 1.0 - 0.5 * shading * sin(2.0 * turnAngle(tk)) * exp(-dist / (0.2 * w));
        }
    }
    else
    {
        float tw = abs(d.x) < 1e-6 ? 1e6 : (d.x < 0.0 ? k0 * w - o.x : (k0 + 1.0) * w - o.x) / d.x;
        float tb = (o.z + S) / -d.z;
        nearest = min(tw, tb);
        float along = o.y + nearest * d.y;
        float depth = (o.z + nearest * d.z) / -S;
        float light = tw < tb ? lighting(float3(-((float)sign(d.x)), 0.0, 0.0), isCol) : 1.0;
        light *= 1.0 - shading * (0.5 + 0.4 * clamp(depth, 0.0, 1.0));
        color = along < 0.0 || along > S ? background : float4(background.rgb * light, background.a);
    }
    for (int j = -1; j <= 1; j++)
    {
        float k = k0 + ((float)(j));
        if (k < 0.0 || k > n - 1.0)
        {
            continue;
        }
        float tk = turnTime(tl, isCol, k, n);
        if (tk <= 0.0 || tk >= 1.0)
        {
            continue;
        }
        float dir = turnDir(isCol, k);
        float a = dir * turnAngle(tk);
        float4 hit = sliceHit(o, d, k * w, w, S, a);
        if (hit.x > 0.0 && hit.x < nearest)
        {
            nearest = hit.x;
            color = sliceColor(hit, tl, isCol, a, dir, S, n, g);
        }
    }
    return color;
}
