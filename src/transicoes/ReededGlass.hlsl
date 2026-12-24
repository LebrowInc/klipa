// ReededGlass, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float paneWidth = 0.55;
static const float ribs = 20.0;
static const float strength = 1.0;
static const float shine = 0.6;
static const float AA = 0.002;
static const float SHADOW = 0.03;
float2 mirror(float2 v)
{
    return 1.0 - abs(1.0 - gmod(v, (float2)(2.0)));
}
float4 behind(float x, float y, float cut, float soft)
{
    float2 p = mirror(float2(x, y));
    return lerp(getToColor(p), getFromColor(p), (float4)(smoothstep(cut - soft, cut + soft, x)));
}
float4 transition(float2 uv)
{
    float pw = clamp(paneWidth, 0.05, 1.0);
    float t = lerp(progress, progress * progress * (3.0 - 2.0 * progress), 0.6);
    float margin = SHADOW / ratio + 0.005;
    float left = lerp(-pw - margin, 1.0 + margin, t);
    float right = left + pw;
    float cut = left + 0.5 * pw;
    float x = uv.x;
    float rw = pw / max(floor(pw * ribs + 0.5), 1.0);
    float r = (x - left) / rw;
    float u = 2.0 * frac(r) - 1.0;
    float bend = rw * strength * (0.5 * u + 1.6 * u * sqrt(1.0 - 0.6 * u * u));
    float soft = 0.5 * rw;
    float disp = 0.05 * strength;
    float4 g = behind(x - bend, uv.y, cut, soft);
    float4 c_ = float4(behind(x - bend * (1.0 + disp), uv.y, cut, soft).r, g.g, behind(x - bend * (1.0 - disp), uv.y, cut, soft).b, g.a);
    float seam = smoothstep(0.82, 1.0, abs(u));
    float hl = (u + 0.45) / 0.16;
    float rim = 1.0 - smoothstep(0.0, 0.006, min(x - left, right - x) * ratio);
    float3 lit_ = c_.rgb * (1.0 - shine * (0.08 * u + 0.45 * seam + 0.4 * rim));
    lit_ += shine * (0.22 * exp(-hl * hl) + 0.05) * c_.a;
    c_.rgb = lerp(lit_, float3(0.93, 0.96, 0.97) * c_.a, (float3)(0.05 * shine));
    float inside = smoothstep(left - AA, left + AA, x) * (1.0 - smoothstep(right - AA, right + AA, x));
    float4 clear = x < cut ? getToColor(uv) : getFromColor(uv);
    float shadow = 0.2 * shine * smoothstep(right - AA, right + AA, x) * (1.0 - smoothstep(0.0, SHADOW, (x - right) * ratio));
    clear.rgb *= 1.0 - shadow;
    return lerp(clear, c_, (float4)(inside));
}
