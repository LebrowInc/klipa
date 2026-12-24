// BookFlip, de hong. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float perspective = 0.5;
static const float shading = 0.6;
static const float curl = 0.5;
static const float PI = 3.141592653589793;
static const float EDGE = 0.0015;
static const float CURL_PART = 0.45;
static const float2 LIGHT = float2(-0.447214, 0.894427);
float cross2(float2 a, float2 b)
{
    return a.x * b.y - a.y * b.x;
}
float pageAngle()
{
    float p = clamp(progress, 0.0, 1.0);
    return PI * p * (0.35 + p * (1.95 - 1.3 * p));
}
float3 hitPage(float2 eye, float2 dir, float a, float k, float straight, float2 c_, float w)
{
    float3 best = float3(-1.0, 0.0, 0.0);
    float2 d = float2(cos(a), sin(a));
    float den = cross2(d, dir);
    if (abs(den) > 1e-7)
    {
        float u = cross2(eye, dir) / den;
        float t = cross2(eye, d) / den;
        if (t > 0.0 && u >= 0.0 && u <= straight)
        {
            best = float3(t, u, a);
        }
    }
    if (k != 0.0)
    {
        float r = 1.0 / k;
        float2 oc = eye - c_;
        float qa = dot(dir, dir);
        float qb = dot(oc, dir);
        float disc = qb * qb - qa * (dot(oc, oc) - r * r);
        if (disc >= 0.0)
        {
            float sq = sqrt(disc);
            for (int i = 0; i < 2; i++)
            {
                float t = (-qb + (i == 0 ? -sq : sq)) / qa;
                if (t > 0.0 && (best.x < 0.0 || t < best.x))
                {
                    float2 v = (oc + t * dir) * k;
                    float db = atan2(v.x, -v.y) - a;
                    db -= 2.0 * PI * floor((db + PI) / (2.0 * PI));
                    float s = db / k;
                    if (s >= 0.0 && s <= w - straight)
                    {
                        best = float3(t, straight + s, a + db);
                    }
                }
            }
        }
    }
    return best;
}
float2 curlPoint(float2 c_, float k, float b)
{
    return c_ + float2(sin(b), -cos(b)) / k;
}
float4 transition(float2 uv)
{
    float a = pageAngle();
    float lift = sin(a);
    float w = 0.5 * ratio;
    float x = uv.x * ratio - w;
    float dist = w * (1.0 + 1.5 / max(perspective, 0.01));
    float2 eye = float2(0.0, dist);
    float2 dir = float2(x, -dist);
    float2 d = float2(cos(a), sin(a));
    float k = -clamp(curl, 0.0, 1.0) * lift / (CURL_PART * w);
    if (abs(k) * CURL_PART * w <= 1e-4)
    {
        k = 0.0;
    }
    float straight = k != 0.0 ? (1.0 - CURL_PART) * w : w;
    float2 c_ = straight * d + float2(-d.y, d.x) / (k != 0.0 ? k : 1.0);
    float2 bend = straight * d;
    float2 middle = k != 0.0 ? curlPoint(c_, k, a + 0.5 * k * (w - straight)) : bend;
    float2 edge = k != 0.0 ? curlPoint(c_, k, a + k * (w - straight)) : bend;
    float aa = EDGE * min(20.0 * lift, 1.0);
    float4 img = ((float4)(0.0));
    float m = 0.0;
    float3 hit = hitPage(eye, dir, a, k, straight, c_, w);
    if (hit.x > 0.0)
    {
        float t = hit.x;
        float u = hit.y;
        float b = hit.z;
        float2 pt = eye + t * dir;
        float y = clamp(0.5 + (uv.y - 0.5) * t, 0.0, 1.0);
        float edgeX = edge.x * dist / max(dist - edge.y, 1e-4);
        m = aa > 0.0 && u > (k != 0.0 ? straight : 0.5 * w) ? clamp(abs(x - edgeX) / aa, 0.0, 1.0) : 1.0;
        float2 normal = float2(-sin(b), cos(b));
        bool front = dot(normal, eye - pt) > 0.0;
        img = front ? getFromColor(float2(clamp(w + u, w, ratio) / ratio, y)) : getToColor(float2(clamp(w - u, 0.0, w) / ratio, y));
        float diffuse = max(dot(front ? normal : -normal, LIGHT), 0.0) / LIGHT.y;
        float shade = lerp(1.0, 0.25 + 0.75 * diffuse, shading);
        shade *= 1.0 - 0.35 * shading * lift * exp(-u / (0.04 * w));
        img.rgb *= shade;
        if (m >= 1.0)
        {
            return img;
        }
    }
    float4 color = x < 0.0 ? getFromColor(uv) : getToColor(uv);
    float2 toEdge = edge - float2(x, 0.0);
    float cosEdge = toEdge.x / max(length(toEdge), 1e-6);
    float blocked = 0.5 * abs((x < 0.0 ? 1.0 : -1.0) - cosEdge);
    float shadow = blocked * blocked * (3.0 - 2.0 * blocked);
    float slope = -LIGHT.x / LIGHT.y;
    float3 reach = float3(bend.x, middle.x, edge.x) + slope * float3(bend.y, middle.y, edge.y);
    float lo = min(0.0, min(reach.x, min(reach.y, reach.z)));
    float hi = max(0.0, max(reach.x, max(reach.y, reach.z)));
    float soft = max(0.25 * edge.y, 1e-5);
    shadow = max(0.5 * shadow, 0.85 * clamp(min(x - lo, hi - x) / soft + 0.5, 0.0, 1.0) * min(4.0 * lift, 1.0));
    color.rgb *= 1.0 - shading * shadow;
    return lerp(color, img, (float4)(m));
}
