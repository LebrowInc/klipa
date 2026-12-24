// CurvedWipe, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float2 direction = float2(0.0, 1.0);
static const float curvature = 0.6;
static const float smoothness = 0.02;
static const float4 shadow = float4(0.0, 0.0, 0.0, 0.4);
static const float PI = 3.141592653589793;
float ease(float t)
{
    return 0.5 * (t + t * t * (3.0 - 2.0 * t));
}
float4 transition(float2 uv)
{
    float2 dir = length(direction) > 0.0 ? normalize(direction) : float2(0.0, 1.0);
    float2 p = (uv - 0.5) * float2(ratio, 1.0);
    float e = 0.5 * (abs(dir.x) * ratio + abs(dir.y));
    float w = 0.5 * (abs(dir.y) * ratio + abs(dir.x));
    float2 across = float2(-dir.y, dir.x);
    float d = dot(p, dir);
    float x = clamp(dot(p, across) / w, -1.0, 1.0);
    float s = max(smoothness, 0.001);
    float k = clamp(curvature, 0.0, 1.0) * min(1.0, w / e) * (1.0 - x * x);
    float t = progress + k * progress * (1.0 - progress);
    float travel = 2.0 * (e + s);
    float edge = -e - s + travel * ease(t);
    float side = -e - s + travel * ease(progress);
    float m = 1.0 - smoothstep(-s, s, d - edge);
    float lift = edge - side;
    float spread = 0.012 + 0.25 * lift;
    float4 to = getToColor(uv);
    float2 caster = clamp((p + (edge - d) * dir) / float2(ratio, 1.0) + 0.5, (float2)(0.0), (float2)(1.0));
    float sh = shadow.a * sin(PI * progress) * exp(-max(edge - d, 0.0) / spread) * m * getFromColor(caster).a * to.a;
    to.rgb = lerp(to.rgb, shadow.rgb, (float3)(sh));
    return lerp(getFromColor(uv), to, (float4)(m));
}
