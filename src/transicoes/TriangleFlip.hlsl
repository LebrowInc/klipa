// TriangleFlip, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int rows = 6;
static const float2 center = float2(0.0, 1.0);
static const float stagger = 0.75;
static const float shading = 0.6;
static const float PI = 3.141592653589793;
static const float SQRT3 = 1.7320508075688772;
static const float EDGE = 0.0012;
static const float EYE = 3.0;
static const float LIFT = 0.3;
static const float3 LIGHT = float3(-0.4, 0.45, 0.8);
float easeInOut(float t)
{
    return lerp(t, t * t * (3.0 - 2.0 * t), 0.75);
}
float triDistSqueezed(float2 p, float r, float o, float2 a, float2 b, float k)
{
    float2 n0 = float2(0.0, -o);
    float2 n1 = float2(0.5 * SQRT3, 0.5) * o;
    float2 n2 = float2(-0.5 * SQRT3, 0.5) * o;
    float d0 = (r - dot(p, n0)) * k / length(float2(dot(n0, a) * k, dot(n0, b)));
    float d1 = (r - dot(p, n1)) * k / length(float2(dot(n1, a) * k, dot(n1, b)));
    float d2 = (r - dot(p, n2)) * k / length(float2(dot(n2, a) * k, dot(n2, b)));
    return min(d0, min(d1, d2));
}
float triDist(float2 p, float r, float o)
{
    return triDistSqueezed(p, r, o, float2(1.0, 0.0), float2(0.0, 1.0), 1.0);
}
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float aa(float d, float e)
{
    return clamp(d / max(2.0 * e, 1e-6) + 0.5, 0.0, 1.0);
}
float4 transition(float2 uv)
{
    float2 frame = float2(ratio, 1.0);
    float2 pos = uv * frame;
    float h = 1.0 / max(((float)(rows)), 1.0);
    float side = 2.0 * h / SQRT3;
    float inradius = side / (2.0 * SQRT3);
    float2 e1 = float2(side, 0.0);
    float2 e2 = float2(0.5 * side, h);
    float lv = pos.y / h;
    float2 cell = floor(float2(pos.x / side - 0.5 * lv, lv));
    float eye = EYE * side;
    float2 origin = center * frame;
    float2 farthest = max(origin, frame - origin);
    float reach = max(length(farthest), 1e-4);
    float st = clamp(stagger, 0.0, 0.9);
    float sh = clamp(shading, 0.0, 1.0);
    float3 l = normalize(LIGHT);
    float3 hv = normalize(l + float3(0.0, 0.0, 1.0));
    float2 a0 = float2(0.0, 1.0);
    float2 a1 = float2(0.5 * SQRT3, 0.5);
    float2 a2 = float2(-0.5 * SQRT3, 0.5);
    float wFrom = 0.0;
    float wTo = 0.0;
    float hole = 0.0;
    float shadow = 0.0;
    float4 c1 = ((float4)(0.0));
    float4 c2 = ((float4)(0.0));
    float m1 = 0.0;
    float m2 = 0.0;
    float z1 = -1e9;
    float z2 = -1e9;
    float4 col = (float4)0;
    for (int j = -1; j <= 1; j++)
    {
        for (int i = -1; i <= 1; i++)
        {
            for (int k = 0; k < 2; k++)
            {
                float2 nc = cell + float2(((float)(i)), ((float)(j)));
                float o = k == 0 ? 1.0 : -1.0;
                float2 base = nc.x * e1 + nc.y * e2;
                float2 ctr = base + (k == 0 ? 1.0 : 2.0) * (e1 + e2) / 3.0;
                float2 q = pos - ctr;
                float2 toward = ctr - origin;
                float dist = length(toward);
                float2 dir = dist > 1e-5 ? toward / dist : float2(1.0, 0.0);
                float delay = clamp(dist / reach, 0.0, 1.0);
                float t = clamp((progress - delay * st) / (1.0 - st), 0.0, 1.0);
                if (t <= 0.0 || t >= 1.0)
                {
                    float m = aa(triDist(q, inradius, o), EDGE);
                    if (t <= 0.0)
                    {
                        wFrom += m;
                    }
                    else
                    {
                        wTo += m;
                    }
                    continue;
                }
                float2 a = a0;
                if (abs(dot(a1, dir)) < abs(dot(a, dir)))
                {
                    a = a1;
                }
                if (abs(dot(a2, dir)) < abs(dot(a, dir)))
                {
                    a = a2;
                }
                float2 b = float2(-a.y, a.x);
                if (dot(b, dir) > 0.0)
                {
                    b = -b;
                }
                float ang = PI * easeInOut(t);
                float ca = cos(ang);
                float sa = sin(ang);
                float lift = LIFT * side * sa;
                float mh = aa(triDist(q, inradius, o), EDGE);
                float k2 = smoothstep(0.0, 0.2, t);
                wFrom += mh * (1.0 - k2);
                wTo += mh * k2;
                hole = max(hole, mh * sa);
                float2 sq = q + LIGHT.xy / LIGHT.z * lift;
                float sk = 0.3 + 0.7 * abs(ca);
                float2 sp = dot(sq, a) * a + dot(sq, b) / sk * b;
                float sd = triDistSqueezed(sp, inradius, o, a, b, sk);
                float blur = 0.004 + 0.3 * lift;
                shadow = max(shadow, 0.5 * sa * (1.0 - smoothstep(-blur, blur, -sd)));
                float qb = dot(q, b);
                float den = eye * ca + sa * qb;
                if (abs(den) < 1e-6)
                {
                    continue;
                }
                float s = (eye - lift) * ca / den;
                if (s <= 0.0)
                {
                    continue;
                }
                float hz = eye * (1.0 - s);
                float alpha = s * dot(q, a);
                float beta = s * qb * ca + (hz - lift) * sa;
                float2 lp = alpha * a + beta * b;
                float d = triDistSqueezed(lp, inradius, o, a, b, max(abs(ca), 1e-3)) / s;
                float m = aa(d, EDGE);
                if (m <= 0.0)
                {
                    continue;
                }
                bool front = ca > 0.0;
                if (front)
                {
                    col = getFromColor(mirror((ctr + lp) / frame));
                }
                else
                {
                    col = getToColor(mirror((ctr + alpha * a - beta * b) / frame));
                }
                float3 n = float3(-sa * b, ca) * (front ? 1.0 : -1.0);
                float lit_ = dot(n, l) / l.z;
                col.rgb *= 1.0 - sh * (1.0 - clamp(lit_, 0.0, 1.0)) * 0.65 + sh * 0.15 * max(lit_ - 1.0, 0.0);
                float spec = pow(max(dot(n, hv), 0.0), 60.0);
                col.rgb += sh * sa * (0.45 * spec + 0.15 * (1.0 - smoothstep(0.0, 3.0 * EDGE, d))) * col.a;
                if (hz > z1)
                {
                    c2 = c1;
                    m2 = m1;
                    z2 = z1;
                    c1 = col;
                    m1 = m;
                    z1 = hz;
                }
                else
                {
                    if (hz > z2)
                    {
                        c2 = col;
                        m2 = m;
                        z2 = hz;
                    }
                }
            }
        }
    }
    float4 color = lerp(getFromColor(uv), getToColor(uv), (float4)(wTo / max(wFrom + wTo, 1e-6)));
    color.rgb *= 1.0 - sh * clamp(max(shadow, 0.8 * hole), 0.0, 1.0);
    color = lerp(color, c2, (float4)(m2));
    color = lerp(color, c1, (float4)(m1));
    return color;
}
