// Cube, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float persp = 0.7;
static const float unzoom = 0.3;
static const float reflection = 0.4;
static const float floating = 3.0;
static const float shading = 0.5;
static const float PI = 3.141592653589793;
static const float EDGE = 0.002;
float4 hitBox(float3 eye, float3 dir, float w, float c_, float s)
{
    float2 pivot = ((float2)(0.5 * w));
    float2 e = eye.xz - pivot;
    float2 o = float2(e.x * c_ + e.y * s, -e.x * s + e.y * c_) + pivot;
    float2 d = float2(dir.x * c_ + dir.z * s, -dir.x * s + dir.z * c_);
    float2 inv = 1.0 / float2(d.x < 0.0 ? min(d.x, -1e-6) : max(d.x, 1e-6), d.y < 0.0 ? min(d.y, -1e-6) : max(d.y, 1e-6));
    float2 t0_ = (((float2)(0.0)) - o) * inv;
    float2 t1_ = (((float2)(w)) - o) * inv;
    float2 tn = min(t0_, t1_);
    float2 tf = max(t0_, t1_);
    float tin = max(tn.x, tn.y);
    if (tin <= 0.0 || tin > min(tf.x, tf.y))
    {
        return ((float4)(-1.0));
    }
    float2 hit = o + tin * d;
    float y = eye.y + tin * dir.y;
    if (y < 0.0 || y > 1.0)
    {
        return ((float4)(-1.0));
    }
    if (tn.y >= tn.x)
    {
        if (d.y <= 0.0)
        {
            return ((float4)(-1.0));
        }
        return float4(tin, hit.x / w, y, 0.0);
    }
    if (d.x <= 0.0)
    {
        return ((float4)(-1.0));
    }
    return float4(tin, 1.0 - hit.y / w, y, 1.0);
}
float4 transition(float2 uv)
{
    float w = ratio;
    float turn = progress * progress * (3.0 - 2.0 * progress);
    float a = 0.5 * PI * turn;
    float c_ = cos(a), s = sin(a);
    if (progress >= 1.0)
    {
        c_ = 0.0;
        s = 1.0;
    }
    float motion = sin(PI * clamp(progress, 0.0, 1.0));
    float zoom = 1.0 + max(unzoom, 0.0) * motion;
    float dist = 0.8 * max(w, 1.0) / clamp(persp, 0.01, 1.0);
    float3 eye = float3(0.5 * w, 0.5, -dist);
    float2 sp = (uv - 0.5) * zoom + 0.5;
    float3 dir = float3(sp.x * w, sp.y, 0.0) - eye;
    float px = EDGE * zoom * min(10.0 * motion, 1.0);
    float shade0 = 1.0 - shading * (1.0 - c_);
    float shade1 = 1.0 - shading * (1.0 - s);
    float4 front = ((float4)(0.0));
    float4 b = hitBox(eye, dir, w, c_, s);
    if (b.x > 0.0)
    {
        float4 img = b.w < 0.5 ? getFromColor(float2(b.y, b.z)) : getToColor(float2(b.y, b.z));
        float m = 1.0;
        if (px > 0.0)
        {
            float e = px * b.x;
            float3 n = b.w < 0.5 ? float3(s, 0.0, -c_) : float3(-c_, 0.0, -s);
            float fore = max(abs(dot(n, normalize(dir))), 0.05);
            float edge = b.w < 0.5 ? 1.0 - b.y : b.y;
            m = clamp(min(b.z, 1.0 - b.z) / e, 0.0, 1.0) * clamp(edge * w * fore / e, 0.0, 1.0);
        }
        if (m >= 1.0 && img.a >= 1.0)
        {
            return float4(img.rgb * (b.w < 0.5 ? shade0 : shade1), img.a);
        }
        front = float4(img.rgb * (b.w < 0.5 ? shade0 : shade1) * img.a, img.a) * m;
    }
    float4 ground = ((float4)(0.0));
    float h = 0.005 * max(floating, 0.0);
    if (dir.y < 0.0 && motion > 0.0)
    {
        float tf = -(eye.y + h) / dir.y;
        float3 f = eye + tf * dir;
        float3 meye = float3(eye.x, -2.0 * h - eye.y, eye.z);
        float3 mdir = float3(dir.x, -dir.y, dir.z);
        float4 r = hitBox(meye, mdir, w, c_, s);
        if (r.x > 0.0)
        {
            float4 img = r.w < 0.5 ? getFromColor(float2(r.y, r.z)) : getToColor(float2(r.y, r.z));
            float k = clamp(reflection, 0.0, 1.0) * (1.0 - r.z) * (1.0 - r.z);
            ground = float4(img.rgb * (r.w < 0.5 ? shade0 : shade1) * img.a, img.a) * k;
        }
        float2 q = f.xz - ((float2)(0.5 * w));
        float2 l = float2(q.x * c_ + q.y * s, -q.x * s + q.y * c_);
        float soft = 0.03 + 1.5 * h;
        float sh = shading * 0.7 * exp(-length(max(abs(l) - ((float2)(0.5 * w)), (float2)(0.0))) / soft);
        float2 bl = l + ((float2)(0.5 * w));
        sh *= l.y < l.x ? getFromColor(float2(clamp(bl.x / w, 0.0, 1.0), 0.0)).a : getToColor(float2(clamp(1.0 - bl.y / w, 0.0, 1.0), 0.0)).a;
        ground = ground * (1.0 - sh) + float4(0.0, 0.0, 0.0, sh);
        ground *= min(6.0 * motion, 1.0);
    }
    float4 color = front + ground * (1.0 - front.a);
    return color.a > 0.0 ? float4(color.rgb / color.a, color.a) : ((float4)(0.0));
}
