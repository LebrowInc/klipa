// Tunnel, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float speed = 6.0;
static const float twist = 0.5;
float2 rotate(float2 v, float a)
{
    float c_ = cos(a);
    float s = sin(a);
    return float2(c_ * v.x - s * v.y, s * v.x + c_ * v.y);
}
float4 transition(float2 uv)
{
    float2 aspect = float2(ratio, 1.0);
    float2 c_ = (uv - 0.5) * aspect;
    float r = length(c_);
    float R = length(0.5 * aspect);
    float far = 1.0 + speed;
    float e = lerp(progress, progress * progress * (3.0 - 2.0 * progress), 0.7);
    float d = pow(far, 1.0 - e);
    float t = far - d;
    float k = r * d < R ? d / far : R / (R + t * r);
    float a = twist * min(t * r / R, t / d);
    float4 walls = getFromColor(0.5 + rotate(c_ * k, a) / aspect);
    walls.rgb *= 0.4 + 0.6 * sqrt(k);
    float open = smoothstep(0.0, 0.6, progress);
    float2 q = 0.5 + (uv - 0.5) * d / max(open, 1e-4);
    float2 inside = step((float2)(0.0), q) * step(q, ((float2)(1.0)));
    return lerp(walls, getToColor(q), (float4)(inside.x * inside.y * step(r * d, R)));
}
