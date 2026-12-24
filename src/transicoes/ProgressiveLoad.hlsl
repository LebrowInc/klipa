// ProgressiveLoad, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const int blocks = 18;
float luma(float3 c_)
{
    return dot(c_, float3(0.299, 0.587, 0.114));
}
float decoded(float row, float rows, float start, float dur)
{
    return step(row + 1.0, floor(clamp((progress - start) / dur, 0.0, 1.0) * (rows + 0.999)));
}
float4 transition(float2 uv)
{
    float rows = max(((float)(blocks)), 1.0);
    float2 grid = float2(max(floor(rows * ratio + 0.5), 1.0), rows);
    float2 bs = 1.0 / grid;
    float2 cell = min(floor(float2(uv.x, 1.0 - uv.y) * grid), grid - 1.0);
    float2 org = float2(cell.x * bs.x, 1.0 - (cell.y + 1.0) * bs.y);
    float2 f = (uv - org) / bs;
    float4 a = getToColor(org + bs * float2(0.25, 0.25));
    float4 b = getToColor(org + bs * float2(0.75, 0.25));
    float4 c_ = getToColor(org + bs * float2(0.25, 0.75));
    float4 d = getToColor(org + bs * float2(0.75, 0.75));
    float4 dc = 0.25 * (a + b + c_ + d);
    float2 w = clamp(f * 2.0 - 0.5, (float2)(-0.5), (float2)(1.5));
    float4 lo = clamp(lerp(lerp(a, b, (float4)(w.x)), lerp(c_, d, (float4)(w.x)), (float4)(w.y)), (float4)(0.0), (float4)(1.0));
    float s0 = decoded(cell.y, rows, 0.02, 0.32);
    float s1 = decoded(cell.y, rows, 0.34, 0.2);
    float s2 = decoded(cell.y, rows, 0.54, 0.2);
    float s3 = decoded(cell.y, rows, 0.74, 0.24);
    float4 col = getFromColor(uv);
    col = lerp(col, float4(((float3)(luma(dc.rgb))), dc.a), (float4)(s0));
    col = lerp(col, dc, (float4)(s1));
    col = lerp(col, lo, (float4)(s2));
    return lerp(col, getToColor(uv), (float4)(s3));
}
