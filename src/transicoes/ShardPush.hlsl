// ShardPush, de gre. Coleção gl-transitions, licença MIT. Passada para HLSL por ferramentas/transicoes.js.
static const float size = 0.62;
static const float angle = 14.0;
static const float stagger = 0.4;
static const float shadow = 0.5;
static const float AA = 0.0012;
static const float TRIANGLE_HEIGHT = 0.86603;
float eased(float t)
{
    t = clamp(t, 0.0, 1.0);
    return t * t * t * (t * (6.0 * t - 15.0) + 10.0);
}
float2 mirrored(float2 p)
{
    return 1.0 - abs(gmod(p, (float2)(2.0)) - 1.0);
}
float2 rotated(float2 p, float2 cs)
{
    return float2(cs.x * p.x - cs.y * p.y, cs.y * p.x + cs.x * p.y);
}
float3 triangleAt(float2 q)
{
    float2 k = float2(q.x - q.y * 0.57735, q.y * 1.1547);
    float2 cell = floor(k);
    return float3(cell, step(k.x - cell.x + k.y - cell.y, 1.0));
}
float3 barycentric(float2 q, float3 tri)
{
    float2 f = float2(q.x - q.y * 0.57735, q.y * 1.1547) - tri.xy;
    return tri.z > 0.5 ? float3(f, 1.0 - f.x - f.y) : float3(1.0 - f, f.x + f.y - 1.0);
}
float2 towardCorner(float corner, float up)
{
    float2 d = corner < 0.5 ? float2(0.86603, -0.5) : corner < 1.5 ? float2(0.0, 1.0) : float2(-0.86603, -0.5);
    return up > 0.5 ? d : -d;
}
float4 shard(float2 uv, float2 q, float2 cs)
{
    float3 tri = triangleAt(q);
    float3 bary = barycentric(q, tri);
    float corner = gmod(tri.x + 2.0 * tri.y + tri.z, 3.0);
    float along = corner < 0.5 ? bary.x : corner < 1.5 ? bary.y : bary.z;
    float2 mid = tri.xy + lerp(((float2)(0.6667)), ((float2)(0.3333)), (float2)(tri.z));
    mid = rotated(float2(mid.x + mid.y * 0.5, mid.y * TRIANGLE_HEIGHT) * size, cs);
    float order = clamp(0.5 + dot(mid, float2(0.8, -0.6)) / (0.8 * ratio + 0.6), 0.0, 1.0);
    float e = eased(progress * (1.0 + stagger) - stagger * order);
    float run = size * TRIANGLE_HEIGHT;
    float2 move = rotated(towardCorner(corner, tri.z), cs) * run / float2(ratio, 1.0);
    float4 from = getFromColor(mirrored(uv - move * e));
    float4 to = getToColor(mirrored(uv + move * (1.0 - e)));
    float px = AA / run;
    float seam = along - e - 0.12 * smoothstep(0.5, 1.0, e) + px;
    float busy = smoothstep(0.0, 0.15, e) * (1.0 - smoothstep(0.85, 1.0, e));
    from.rgb *= 1.0 - shadow * busy * exp(-max(0.0, seam) * run * 16.0);
    float4 col = lerp(from, to, (float4)(1.0 - smoothstep(-px, px, seam)));
    float rim = min(bary.x, min(bary.y, bary.z)) * run;
    col.rgb *= 1.0 - 0.4 * shadow * busy * exp(-rim * 110.0);
    return col;
}
float4 transition(float2 uv)
{
    float a = radians(angle);
    float2 cs = float2(cos(a), sin(a));
    float2 q = rotated((uv - 0.5) * float2(ratio, 1.0), float2(cs.x, -cs.y)) / size;
    float3 tri = triangleAt(q);
    float3 bary = barycentric(q, tri);
    float rim = min(bary.x, min(bary.y, bary.z));
    float side = bary.x <= rim ? 0.0 : bary.y <= rim ? 1.0 : 2.0;
    float dist = rim * TRIANGLE_HEIGHT;
    float2 beyond = q - towardCorner(side, tri.z) * (2.0 * dist + 1e-4);
    float blend = 0.5 * (1.0 - smoothstep(0.0, AA / size, dist));
    return lerp(shard(uv, q, cs), shard(uv, beyond, cs), (float4)(blend));
}
