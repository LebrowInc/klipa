// TileBlast, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int rows = 6;
static const float2 center = float2(0.5, 0.5);
static const float spin = 0.6;
static const float shading = 0.6;
static const float EYE = 2.0;
static const float ZEND = 1.6;
static const float DRIFT = 0.3;
static const float WAVE = 0.75;
static const float JITTER = 0.06;
static const float FLIGHT = 0.45;
static const float FINAL = 0.75;
static const float EDGE = 0.0015;
static const float3 L = float3(-0.32, 0.4, 0.86);
static const float3 HV = float3(-0.1659, 0.2073, 0.9641);
float4 hash4(float2 p)
{
    float4 q = frac(((float4)(p.xyxy)) * float4(0.1031, 0.1030, 0.0973, 0.1099));
    q += dot(q, q.wzxy + 33.33);
    return frac((q.xxyz + q.yzzw) * q.zywx);
}
float flight(float far, float jitter, float2 size, float dmax)
{
    float d = clamp((far - 0.7 * size.y) / dmax, 0.0, 1.0);
    float t = (progress - WAVE * d - JITTER * jitter) / FLIGHT;
    t = clamp(max(t, (progress - FINAL) / (1.0 - FINAL)), 0.0, 1.0);
    return t * (0.55 + 0.45 * t);
}
float2 flyDir(float2 g, float2 size, float2 c_)
{
    float2 v = (g + 0.5) * size - c_;
    float l = length(v);
    if (l > 0.02 * size.y)
    {
        return v / l;
    }
    float a = 6.2831853 * hash4(g + 7.0).x;
    return float2(cos(a), sin(a));
}
float3 turn(float3 v, float3 k, float cb, float sb)
{
    return v * cb + cross(k, v) * sb + k * dot(k, v) * (1.0 - cb);
}
float4 transition(float2 uv)
{
    float2 aspect = float2(ratio, 1.0);
    float2 P = uv * aspect;
    float2 c_ = clamp(center, (float2)(0.0), (float2)(1.0)) * aspect;
    float n = clamp(((float)(rows)), 1.0, 12.0);
    float2 grid = float2(max(1.0, floor(ratio * n + 0.5)), n);
    float2 size = aspect / grid;
    float dmax = max(length(max(c_, aspect - c_) - 0.5 * size) - 0.7 * size.y, 1e-3);
    float spinAmt = clamp(spin, 0.0, 1.0);
    float shadeAmt = clamp(shading, 0.0, 1.0);
    float3 eye = float3(c_, EYE);
    float3 ray = float3(P - c_, -EYE);
    float z1 = 1e9, z2 = 1e9;
    float2 g1 = ((float2)(-1e4)), g2 = ((float2)(-1e4));
    float2 q1 = P, q2 = P;
    float m1 = 0.0, m2 = 0.0, s1 = 1.0, s2 = 1.0;
    float lift1 = 0.0, lift2 = 0.0;
    float dw = max(0.4 * size.y / (length(P - c_) * ZEND / EYE + DRIFT), 1.0 / 31.0);
    float reach = 0.5 * length(size) + 0.02;
    float reach2 = reach * reach * dot(ray, ray);
    float2 lastCell = ((float2)(-1e4)), lastSide = ((float2)(0.0));
    for (int k = 0; k < 32; k++)
    {
        float wk = ((float)(k)) * dw;
        if (wk > 1.0 + dw)
        {
            break;
        }
        wk = min(wk, 1.0);
        float2 back = c_ + (P - c_) * (EYE - ZEND * wk) / EYE;
        float2 home = back - DRIFT * wk * flyDir(floor(back / size), size, c_);
        home = back - DRIFT * wk * flyDir(floor(home / size), size, c_);
        float2 f = home / size;
        float2 cell = floor(f);
        float2 side = step((float2)(0.5), frac(f)) * 2.0 - 1.0;
        if (all((cell) == (lastCell)) && all((side) == (lastSide)))
        {
            continue;
        }
        float far = length(home - c_);
        float near = 1.5 * length(size);
        if (wk > flight(far - near, 0.0, size, dmax) + 2.0 * dw || wk < flight(far + near, 1.0, size, dmax) - 2.0 * dw)
        {
            continue;
        }
        float2 pastCell = lastCell, pastSide = lastSide;
        lastCell = cell;
        lastSide = side;
        for (int j = 0; j < 4; j++)
        {
            float2 g = cell + float2(j == 1 || j == 3 ? side.x : 0.0, j >= 2 ? side.y : 0.0);
            if (g.x < 0.0 || g.y < 0.0 || g.x >= grid.x || g.y >= grid.y)
            {
                continue;
            }
            float2 past = g - pastCell;
            if ((past.x == 0.0 || past.x == pastSide.x) && (past.y == 0.0 || past.y == pastSide.y))
            {
                continue;
            }
            if (all((g) == (g1)) || all((g) == (g2)))
            {
                continue;
            }
            float u = flight(length((g + 0.5) * size - c_), hash4(g).x, size, dmax);
            if (u >= 1.0)
            {
                continue;
            }
            float2 dir = flyDir(g, size, c_);
            float2 h0 = (g + 0.5) * size;
            float3 tc = float3(h0 + dir * DRIFT * u, ZEND * u);
            float3 off = cross(tc - eye, ray);
            if (dot(off, off) > reach2)
            {
                continue;
            }
            float4 h = hash4(g + 31.0);
            float a = spinAmt * 2.4 * (h.x - 0.5) * u;
            float b = spinAmt * (0.5 + 0.7 * h.y) * (h.z < 0.5 ? -1.0 : 1.0) * 1.8 * u;
            float3 ax = normalize(float3(-dir.y + 0.4 * (h.w - 0.5), dir.x, 0.0));
            float ca = cos(a), sa = sin(a), cb = cos(b), sb = sin(b);
            float3 a1 = turn(float3(ca, sa, 0.0), ax, cb, sb);
            float3 a2 = turn(float3(-sa, ca, 0.0), ax, cb, sb);
            float3 nrm = turn(float3(0.0, 0.0, 1.0), ax, cb, sb);
            float den = dot(ray, nrm);
            if (abs(den) < 1e-5)
            {
                continue;
            }
            float lam = dot(tc - eye, nrm) / den;
            if (lam <= 0.0 || lam >= z2)
            {
                continue;
            }
            float3 hit = eye + lam * ray - tc;
            float2 l = float2(dot(hit, a1), dot(hit, a2));
            float2 box = 0.5 * size - abs(l);
            float e = min(box.x, box.y) * EYE / (EYE - tc.z) * max(abs(nrm.z), 0.15);
            float m = clamp(e / (2.0 * EDGE) + 0.5 + 0.5 * (1.0 - smoothstep(0.0, 0.06, u)), 0.0, 1.0);
            if (m <= 0.0)
            {
                continue;
            }
            float3 nf = den < 0.0 ? nrm : -nrm;
            float lit_ = 1.0 - 0.6 * shadeAmt * (1.0 - clamp(dot(nf, L) / L.z, 0.0, 1.0));
            float lift = smoothstep(0.0, 0.15, u);
            lit_ += shadeAmt * lift * (0.2 * pow(max(dot(nf, HV), 0.0), 60.0) + 0.3 * (1.0 - smoothstep(0.0, 0.003, e)));
            if (den >= 0.0)
            {
                lit_ *= 0.55;
            }
            if (lam < z1)
            {
                z2 = z1;
                g2 = g1;
                q2 = q1;
                m2 = m1;
                s2 = s1;
                lift2 = lift1;
                z1 = lam;
                g1 = g;
                q1 = h0 + l;
                m1 = m;
                s1 = lit_;
                lift1 = lift;
            }
            else
            {
                z2 = lam;
                g2 = g;
                q2 = h0 + l;
                m2 = m;
                s2 = lit_;
                lift2 = lift;
            }
        }
    }
    float shTo = 0.0, sh1 = 0.0, sh2 = 0.0;
    if (shadeAmt > 0.0)
    {
        float2 base = floor(P / size);
        for (int y = -1; y <= 1; y++)
        {
            for (int x = -1; x <= 1; x++)
            {
                float2 g = base + float2(((float)(x)), ((float)(y)));
                if (g.x < 0.0 || g.y < 0.0 || g.x >= grid.x || g.y >= grid.y)
                {
                    continue;
                }
                float far = length((g + 0.5) * size - c_);
                if (flight(far, 0.0, size, dmax) <= 0.0)
                {
                    continue;
                }
                float u = flight(far, hash4(g).x, size, dmax);
                float z = ZEND * u;
                float w = smoothstep(0.0, 0.03, u) * (1.0 - smoothstep(0.1 * size.y, 0.7 * size.y, z));
                if (w <= 0.0)
                {
                    continue;
                }
                float2 o = P + L.xy / L.z * z - ((g + 0.5) * size + flyDir(g, size, c_) * DRIFT * u);
                float blur = 0.004 + 0.25 * z;
                float2 sb = 0.5 * size - abs(o) + 0.5 * blur;
                float sh = smoothstep(0.0, blur, sb.x) * smoothstep(0.0, blur, sb.y) * w;
                shTo = max(shTo, sh);
                if (any((g) != (g1)))
                {
                    sh1 = max(sh1, sh);
                }
                if (any((g) != (g2)))
                {
                    sh2 = max(sh2, sh);
                }
            }
        }
    }
    float dark = 0.5 * shadeAmt;
    float settle = 1.0 - progress;
    float2 tq = c_ + (P - c_) / (1.0 + 0.06 * settle * settle);
    float4 col = getToColor(tq / aspect);
    col.rgb *= (1.0 - dark * shTo) * (1.0 - 0.25 * shadeAmt * (1.0 - smoothstep(0.2, 0.9, progress)));
    if (m2 > 0.0)
    {
        float4 img = getFromColor(clamp(q2 / aspect, (float2)(0.0), (float2)(1.0)));
        img.rgb *= s2 * lerp(1.0 - dark * sh2, 1.0, lift2);
        col = lerp(col, img, (float4)(m2));
    }
    if (m1 > 0.0)
    {
        float4 img = getFromColor(clamp(q1 / aspect, (float2)(0.0), (float2)(1.0)));
        img.rgb *= s1 * lerp(1.0 - dark * sh1, 1.0, lift1);
        col = lerp(col, img, (float4)(m1));
    }
    return col;
}
