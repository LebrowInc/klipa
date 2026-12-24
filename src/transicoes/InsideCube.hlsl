// InsideCube, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(1.0, 0.0);
static const float fov = 90.0;
static const float shading = 0.6;
static const float4 background = float4(0.09, 0.09, 0.1, 1.0);
static const float PI = 3.141592653589793;
static const float EDGE = 0.002;
float4 premultiply(float4 c_)
{
    return float4(c_.rgb * c_.a, c_.a);
}
float cornerShadow(float dist, float size)
{
    float k = 1.0 - smoothstep(0.0, size, dist);
    return k * k;
}
float4 wallColor(float2 l, bool incoming, bool vertical, float s)
{
    float2 h = float2(l.x * s, l.y);
    float2 p = vertical ? h.yx : h;
    float2 st = clamp(p / float2(ratio, 1.0) + 0.5, (float2)(0.0), (float2)(1.0));
    return premultiply(incoming ? getToColor(st) : getFromColor(st));
}
float4 transition(float2 uv)
{
    bool vertical = abs(direction.y) > abs(direction.x);
    float s = (vertical ? direction.y : direction.x) < 0.0 ? -1.0 : 1.0;
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float2 q = vertical ? p.yx : p;
    q.x *= s;
    float A = vertical ? 0.5 : 0.5 * ratio;
    float B = vertical ? 0.5 * ratio : 0.5;
    float F = A / tan(radians(clamp(fov, 55.0, 170.0)) * 0.5);
    float e = smoothstep(0.0, 1.0, progress);
    float th = 0.5 * PI * e;
    float c_ = cos(th);
    float sn = sin(th);
    float amount = max(sin(PI * e), 0.0);
    float aa = EDGE * min(1.0, 40.0 * amount) + 1e-6;
    float shadow = shading * min(1.0, 4.0 * amount);
    float2 cam = (A - F) * e * float2(1.0, -1.0);
    float2 d = float2(q.x * c_ + F * sn, F * c_ - q.x * sn);
    float2 P = float2(A, F) - cam;
    float sc = F * (P.x * c_ - P.y * sn) / max(P.x * sn + P.y * c_, 1e-6);
    float tf = d.y > 1e-6 ? (F - cam.y) / d.y : 1e6;
    float af = cam.x + tf * d.x;
    float2 lf = float2(af, q.y * tf);
    float ti = d.x > 1e-6 ? (A - cam.x) / d.x : 1e6;
    float ai = (F - A) - (cam.y + ti * d.y);
    float2 li = float2(ai, q.y * ti);
    float size = 0.8 * min(A, B);
    float edgeF = cornerShadow(A - af, size) + 0.5 * cornerShadow(B - abs(lf.y), size);
    float edgeI = cornerShadow(ai + A, size) + 0.5 * cornerShadow(B - abs(li.y), size);
    float shadeF = (1.0 - shading * 0.8 * (1.0 - c_)) * (1.0 - 0.7 * shadow * min(edgeF, 1.0));
    float shadeI = (1.0 - shading * 0.8 * (1.0 - sn)) * (1.0 - 0.7 * shadow * min(edgeI, 1.0));
    float wF = clamp(0.5 + (sc - q.x) / aa, 0.0, 1.0);
    float covF = wF * clamp(0.5 + (B / tf - abs(q.y)) / aa, 0.0, 1.0) * clamp(0.5 + (af + A) * d.y / (tf * F * aa), 0.0, 1.0);
    float covI = (1.0 - wF) * clamp(0.5 + (B / ti - abs(q.y)) / aa, 0.0, 1.0) * clamp(0.5 + (A - ai) * d.x / (ti * F * aa), 0.0, 1.0);
    float4 colF = covF > 0.0 ? wallColor(lf, false, vertical, s) : ((float4)(0.0));
    float4 colI = covI > 0.0 ? wallColor(li, true, vertical, s) : ((float4)(0.0));
    colF.rgb *= shadeF;
    colI.rgb *= shadeI;
    float4 bg = premultiply(background);
    float cov = covF + covI;
    if (cov < 1.0)
    {
        float tb = min(B / max(abs(q.y), 1e-6), min(tf, ti));
        float2 fl = cam + tb * d;
        float edgeB = cornerShadow(F - fl.y, size) + cornerShadow(A - fl.x, size);
        bg.rgb *= 1.0 - 0.5 * shadow * min(edgeB, 1.0);
    }
    float4 col = colF * covF + colI * covI + bg * (1.0 - cov);
    return col.a > 0.0 ? float4(col.rgb / col.a, col.a) : ((float4)(0.0));
}
