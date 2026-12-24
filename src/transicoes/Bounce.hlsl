// Bounce, de Adrian Purser. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float4 shadow_colour = float4(0.0, 0.0, 0.0, 0.6);
static const float shadow_height = 0.075;
static const float bounces = 3.0;
static const float PI = 3.14159265358;
float4 transition(float2 uv)
{
    float time = progress;
    float stime = sin(time * PI / 2.0);
    float phase = time * PI * bounces;
    float y = (abs(cos(phase))) * (1.0 - stime);
    float d = uv.y - y;
    float4 to = getToColor(uv);
    return lerp(lerp(to, float4(shadow_colour.rgb, 1.0), (float4)(step(d, shadow_height) * (1.0 - lerp(((d / shadow_height) * shadow_colour.a) + (1.0 - shadow_colour.a), 1.0, smoothstep(0.95, 1.0, progress))) * to.a)), getFromColor(float2(uv.x, uv.y + (1.0 - y))), (float4)(step(d, 0.0)));
}
