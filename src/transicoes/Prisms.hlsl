// Prisms, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int slats = 8;
static const float stagger = 0.45;
static const float perspective = 1.0;
static const float shading = 0.6;
static const bool horizontal = false;
static const float4 backColor = float4(0.0, 0.0, 0.0, 1.0);
static const float PI = 3.141592653589793;
static const float EDGE = 0.002;
float4 transition(float2 uv)
{
    float n = ((float)(slats));
    float a = horizontal ? uv.y : uv.x;
    float b = horizontal ? uv.x : uv.y;
    float hw = 0.5 / n * (horizontal ? 1.0 : ratio);
    float k = min(perspective * hw, 0.5);
    float bScale = horizontal ? ratio : 1.0;
    float4 near1 = ((float4)(0.0)), near2 = ((float4)(0.0));
    float cover1 = 0.0, cover2 = 0.0;
    float z1 = -2.0, z2 = -2.0;
    for (int d = -1; d <= 1; d++)
    {
        float i = floor(a * n) + ((float)(d));
        if (i < 0.0 || i > n - 1.0)
        {
            continue;
        }
        float order = (horizontal ? n - 1.0 - i : i) / (n - 1.0);
        float t = clamp((progress - stagger * order) / (1.0 - stagger), 0.0, 1.0);
        t = lerp(t, t * t * (3.0 - 2.0 * t), 0.7);
        float c_ = cos(0.5 * PI * t);
        float s = sin(0.5 * PI * t);
        float edge = EDGE * min(1.0, 20.0 * s * c_) + 1e-6;
        float x = 2.0 * (a * n - i) - 1.0;
        for (int f = 0; f < 2; f++)
        {
            float cf = f == 0 ? c_ : s;
            if (cf < 1e-4)
            {
                continue;
            }
            float u = f == 0 ? (x + s) / c_ : (x - c_) / s;
            float z = f == 0 ? u * s + c_ : s - u * c_;
            if (abs(u) > 1.0 || z <= z2)
            {
                continue;
            }
            float scale = 1.0 - k * (z - 1.0);
            float y = (b - 0.5) * scale + 0.5;
            if (y < 0.0 || y > 1.0)
            {
                continue;
            }
            float outer = f == 0 ? 1.0 + u : 1.0 - u;
            float cover = clamp(outer * hw * cf / edge, 0.0, 1.0) * clamp(min(y, 1.0 - y) * bScale / scale / edge, 0.0, 1.0);
            float sa = (i + 0.5 + 0.5 * u) / n;
            float2 p = horizontal ? float2(y, sa) : float2(sa, y);
            float4 img = f == 0 ? getFromColor(p) : getToColor(p);
            float lambert = clamp(f == 0 ? c_ - 0.6 * s : s + 0.6 * c_, 0.0, 1.0);
            float4 color = float4(img.rgb * lerp(1.0 - shading, 1.0, lambert), img.a);
            if (z > z1)
            {
                near2 = near1;
                cover2 = cover1;
                z2 = z1;
                near1 = color;
                cover1 = cover;
                z1 = z;
            }
            else
            {
                near2 = color;
                cover2 = cover;
                z2 = z;
            }
        }
    }
    return lerp(lerp(backColor, near2, (float4)(cover2)), near1, (float4)(cover1));
}
