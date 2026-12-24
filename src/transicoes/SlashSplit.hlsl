// SlashSplit, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float angle = 25.0;
static const float separation = 0.06;
static const float4 flash = float4(1.0, 0.96, 0.88, 1.0);
static const float4 shadow = float4(0.0, 0.0, 0.0, 0.45);
static const float CUT = 0.18;
static const float EDGE = 0.0015;
static const float2 SHADOW_OFFSET = float2(0.015, -0.022);
static const float SHADOW_BLUR = 0.035;
float boxDistance(float2 q)
{
    float2 d = abs(q) - 0.5 * float2(ratio, 1.0);
    return length(max(d, (float2)(0.0))) + min(max(d.x, d.y), 0.0);
}
float3 piece(float2 q, float2 v, float2 n, float s)
{
    float2 y = q - v;
    return float3(y, max(boxDistance(y), -s * dot(y, n)) - 0.5 * EDGE);
}
float4 transition(float2 uv)
{
    float p = progress;
    float a = radians(angle);
    float2 T_ = float2(cos(a), sin(a));
    float2 N = float2(-T_.y, T_.x);
    float2 q = (uv - 0.5) * float2(ratio, 1.0);
    float d = dot(q, N);
    float along = dot(q, T_);
    float t = clamp((p - 0.8 * CUT) / (1.0 - 0.8 * CUT), 0.0, 1.0);
    float open = separation * (1.0 - pow(1.0 - t, 3.0));
    float margin = length(SHADOW_OFFSET) + SHADOW_BLUR + 2.0 * EDGE;
    float exitX = (ratio + separation + margin) / max(abs(T_.x), 1e-3);
    float exitY = (1.0 + separation + margin) / max(abs(T_.y), 1e-3);
    float slide = min(exitX, exitY) * t * t * (1.5 - 0.5 * t);
    float2 vUp = T_ * slide + N * open;
    float4 to = getToColor(uv);
    float2 sq = q - SHADOW_OFFSET;
    float sdUp = piece(sq, vUp, N, 1.0).z;
    float sdDown = piece(sq, -vUp, N, -1.0).z;
    float sh = shadow.a * smoothstep(0.0, 0.1, t) * (1.0 - smoothstep(-0.5 * SHADOW_BLUR, SHADOW_BLUR, min(sdUp, sdDown)));
    float4 c_ = float4(lerp(to.rgb, shadow.rgb, (float3)(sh)), to.a);
    float reach = 0.5 * length(float2(ratio, 1.0)) + 0.1;
    float k = clamp(p / CUT, 0.0, 1.0);
    float head = lerp(-reach, reach, 1.0 - (1.0 - k) * (1.0 - k));
    float behind = head - along;
    float drawn = clamp(0.5 + behind / EDGE, 0.0, 1.0);
    float rim = flash.a * smoothstep(0.0, CUT, p) * (1.0 - 0.6 * t) * drawn;
    for (int i = 0; i < 2; i++)
    {
        float s = i == 0 ? 1.0 : -1.0;
        float3 h = piece(q, s * vUp, N, s);
        float cover = clamp(0.5 - h.z / EDGE, 0.0, 1.0);
        float4 col = getFromColor(clamp(h.xy / float2(ratio, 1.0) + 0.5, (float2)(0.0), (float2)(1.0)));
        float e = max(s * dot(h.xy, N), 0.0);
        col.rgb = lerp(col.rgb, flash.rgb, (float3)(rim * exp(-e / 0.004) * col.a));
        c_ = lerp(c_, col, (float4)(cover));
    }
    float tail = drawn * (0.35 + 0.65 * exp(-max(behind, 0.0) * 4.0));
    float env = smoothstep(0.0, 0.03, p) * (1.0 - smoothstep(CUT, CUT + 0.12, p));
    float core = exp(-abs(d) / 0.0025) + 0.35 * exp(-abs(d) / 0.02);
    float spark = exp(-length(float2(behind, d)) / 0.03) * (1.0 - k);
    float glow = flash.a * env * (core * tail + spark);
    float burst = flash.a * 0.25 * smoothstep(0.6 * CUT, CUT, p) * (1.0 - smoothstep(CUT, CUT + 0.15, p));
    c_.rgb = lerp(c_.rgb, flash.rgb, (float3)(burst * c_.a));
    c_.rgb += flash.rgb * glow * c_.a;
    return c_;
}
