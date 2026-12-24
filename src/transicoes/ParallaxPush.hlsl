// ParallaxPush, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(-1.0, 0.0);
static const float parallax = 0.1;
static const float width = 0.45;
static const float blur = 0.5;
static const float4 pillar = float4(0.2, 0.17, 0.15, 1.0);
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float4 transition(float2 uv)
{
    float2 d = abs(direction.x) >= abs(direction.y) ? float2(direction.x > 0.0 ? 1.0 : -1.0, 0.0) : float2(0.0, direction.y > 0.0 ? 1.0 : -1.0);
    float len = d.x != 0.0 ? ratio : 1.0;
    float u = (dot(uv - 0.5, d) + 0.5) * len;
    float v = d.x != 0.0 ? uv.y : uv.x;
    float p = progress;
    float e = 0.7 * p * p * (3.0 - 2.0 * p) + 0.3 * p;
    float speed = 0.7 * 6.0 * p * (1.0 - p) + 0.3;
    float drift = clamp(parallax, 0.0, 0.25);
    float da = drift * e;
    float db = drift * (1.0 - e);
    float4 a = getFromColor(mirror(0.5 + (uv - 0.5) * (1.0 - 2.0 * da) - d * da));
    float4 b = getToColor(mirror(0.5 + (uv - 0.5) * (1.0 - 2.0 * db) + d * db));
    float w = clamp(width, 0.1, 1.0) * min(ratio, 1.0);
    float bl = clamp(blur, 0.0, 1.0);
    float defocus = w * (0.02 + 0.08 * bl);
    float smear = 0.035 * bl * (len + w);
    float soft = min(defocus + smear * speed, 0.8 * w);
    float reach = 0.5 * w + 0.5 * min(defocus + smear * 0.3, 0.8 * w) + 0.001;
    float c_ = -reach + (len + 2.0 * reach) * e;
    float x = (c_ - u) / (0.5 * w);
    float edge = soft / w;
    float cover = 1.0 - smoothstep(1.0 - edge, 1.0 + edge, abs(x));
    if (cover <= 0.0)
    {
        return u < c_ ? b : a;
    }
    float4 bg = lerp(a, b, (float4)(smoothstep(-0.8, 0.8, x)));
    float xs = clamp(x, -1.0, 1.0);
    float n = sqrt(max(1.0 - xs * xs, 0.0));
    float lambert = max(0.5 * n - 0.85 * xs, 0.0);
    float spec = pow(max(0.6 * n - 0.8 * xs, 0.0), 12.0);
    float rim = smoothstep(0.6, 1.0, abs(xs)) * (1.0 - cover);
    float4 side = xs < 0.0 ? a : b;
    float3 lit_ = pillar.rgb * (0.35 + 1.1 * lambert) * (0.6 + 0.5 * v) + 0.12 * spec;
    lit_ += 0.25 * rim * side.rgb * side.a;
    float pa = pillar.a * cover;
    float4 col = float4(lit_ * pa + bg.rgb * bg.a * (1.0 - pa), pa + bg.a * (1.0 - pa));
    return col.a > 0.0 ? float4(col.rgb / col.a, col.a) : ((float4)(0.0));
}
