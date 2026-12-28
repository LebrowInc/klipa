// Shaders do Klipa. As mesmas contas servem para a prévia e para a exportação.
cbuffer C : register(b0) { float4 c[24]; };
Texture2D t0 : register(t0);
Texture2D t1 : register(t1);
Texture2D t2 : register(t2); // filtro trazido de fora (.cube), aberto numa faixa de N quadros lado a lado
SamplerState sm : register(s0);

struct V { float4 p : SV_Position; float2 uv : TEXCOORD0; };

V VS(uint id : SV_VertexID)
{
    V o; o.uv = float2(id & 1, id >> 1);
    float2 q = o.uv - 0.5;
    o.p = float4(dot(q, c[0].xy) + c[1].x, dot(q, c[0].zw) + c[1].y, 0, 1);
    return o;
}

float4 Copy(V i) : SV_Target { float4 k = t0.Sample(sm, lerp(c[2].xy, c[2].zw, i.uv)); if (c[3].x < 0.5) k.a = 1; return k * c[3].y; }

// quadradões: c[2].xy = quantos cabem na largura e na altura. Cada um tem a cor média do que cobre
float4 Mosaico(V i) : SV_Target
{
    float2 b = floor(i.uv * c[2].xy); float3 s = 0; [unroll] for (int y = 0; y < 5; y++) [unroll] for (int x = 0; x < 5; x++) s += t0.SampleLevel(sm, (b + (float2(x, y) + 0.5) / 5) / c[2].xy, 0).rgb;
    return float4(s / 25, 1);
}

// desfoque gaussiano separável: c[2].xy = passo
float4 Blur(V i) : SV_Target
{
    float4 s = t0.Sample(sm, i.uv) * 0.1964825;
    float2 d = c[2].xy;
    s += (t0.Sample(sm, i.uv + d * 1.4117647) + t0.Sample(sm, i.uv - d * 1.4117647)) * 0.2969069;
    s += (t0.Sample(sm, i.uv + d * 3.2941176) + t0.Sample(sm, i.uv - d * 3.2941176)) * 0.0944704;
    s += (t0.Sample(sm, i.uv + d * 5.1764706) + t0.Sample(sm, i.uv - d * 5.1764706)) * 0.0103814;
    if (c[3].x < 0.5) s.a = 1;
    return s;
}

float H(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Luma(float3 k) { return dot(k, float3(0.2126, 0.7152, 0.0722)); }

float2 Map(float2 uv)
{
    if (c[13].z > 0.5) uv.x = 1 - uv.x;
    if (c[13].w > 0.5) uv.y = 1 - uv.y;
    uv = lerp(c[2].xy, c[2].zw, saturate(uv));
    int r = (int)c[3].x;
    if (r == 1) uv = float2(uv.y, 1 - uv.x);
    else if (r == 2) uv = 1 - uv;
    else if (r == 3) uv = float2(1 - uv.y, uv.x);
    return uv;
}
float4 S(float2 uv)
{
    float2 m = Map(uv);
    float4 k = t0.SampleLevel(sm, m, 0);
    if (c[3].y < 0.5) k.a = 1;
    if (c[8].x > 0.001) { float4 b = t1.SampleLevel(sm, m, 0); if (c[3].y < 0.5) b.a = 1; k = lerp(k, b, saturate(c[8].x * 6)); }
    return k;
}

float3 HueRotate(float3 k, float a)
{
    float s = sin(a), o = cos(a); float3 w = float3(0.57735, 0.57735, 0.57735);
    return k * o + cross(w, k) * s + w * dot(w, k) * (1 - o);
}
float3 Sat(float3 k, float s) { return lerp(Luma(k).xxx, k, s); }
float3 Con(float3 k, float s) { return (k - 0.5) * s + 0.5; }

float3 Filter(int id, float3 k, float2 uv)
{
    float l = Luma(k);
    if (id == 1) return Con(l.xxx, 1.08);                                                        // preto e branco
    if (id == 2) return lerp(l.xxx, float3(l * 1.16 + 0.05, l * 0.94 + 0.02, l * 0.68), 0.95);       // sépia
    if (id == 3) return Con(Sat(k, 0.72), 0.86) * float3(1.07, 0.99, 0.84) + float3(0.05, 0.03, 0.05); // vintage
    if (id == 4) { float t = smoothstep(0.15, 0.75, l); return Con(k * lerp(float3(0.78, 1.0, 1.16), float3(1.14, 1.0, 0.84), t), 1.12); } // cinema
    if (id == 5) return Sat(k * float3(1.13, 1.02, 0.84), 1.08);                                    // quente
    if (id == 6) return Sat(k * float3(0.86, 1.0, 1.16), 0.98);                                     // frio
    if (id == 7) { float v = smoothstep(0.08, 0.86, l); return (v * v * (3 - 2 * v)).xxx; }            // noir
    if (id == 8) return Con(Sat(k, 1.5), 1.1);                                                    // vívido
    if (id == 9) return Con(Sat(k, 0.62), 0.74) + 0.07;                                            // desbotado
    if (id == 10) { float3 n = lerp(float3(0.10, 0.02, 0.32), float3(1.0, 0.35, 0.78), smoothstep(0, 0.65, l)); n = lerp(n, float3(0.55, 1.0, 1.0), smoothstep(0.6, 1, l)); return lerp(k, n, 0.55); } // neon
    if (id == 11) return Con(k * lerp(float3(1.12, 0.82, 0.92), float3(1.12, 1.0, 0.78), uv.y * 0 + l), 1.04); // pôr do sol
    if (id == 12) return Con(Sat(k, 0.85), 1.05) * float3(0.92, 1.06, 0.92) + float3(0, 0.02, 0);     // floresta
    float s = smoothstep(0, 1, l);
    if (id == 13) { float3 q = Sat(k, 0.88); q = lerp(q, q * q * (3 - 2 * q), 0.7); return q * lerp(float3(0.9, 1.02, 1.03), float3(1.07, 1.0, 0.9), s) + float3(0.018, 0.022, 0.03) * (1 - l); } // película
    if (id == 14) return Con(lerp(k, l.xxx, 0.58), 1.38) + 0.02;                                     // prata
    if (id == 15) return Con(Sat(k, 0.6), 1.1) * float3(0.36, 0.5, 0.86) * 0.95 + float3(0, 0.005, 0.03); // noite
    if (id == 16) return 1 - (1 - saturate(k * float3(1.1, 0.98, 0.76))) * (1 - float3(0.13, 0.07, 0.0) * (0.35 + l)); // dourado
    if (id == 17) { float g = saturate(k.g - max(k.r, k.b)); return Con(float3(k.r * 1.08 + g * 0.9, k.g * 0.94 + g * 0.05, k.b * 0.76), 1.06); } // outono
    if (id == 18) return lerp(Sat(k, 0.82), float3(1.0, 0.93, 0.95), 0.26);                          // pastel
    if (id == 19) return Con(lerp(Sat(k, 0.55), float3(l * 1.05 + 0.16, l * 0.62 + 0.01, l * 0.72 + 0.06), 0.62), 1.12); // cereja
    if (id == 20) return Con(Sat(k, 0.75), 0.94) * lerp(float3(0.84, 1.07, 1.0), float3(0.98, 1.05, 0.95), s) + float3(0, 0.025, 0.02); // menta
    if (id == 21) { float3 n = lerp(float3(0.09, 0.03, 0.30), float3(0.10, 0.86, 1.0), smoothstep(0.12, 0.9, l)); n += float3(1.0, 0.05, 0.45) * smoothstep(0.02, 0.35, k.r - k.b) * 0.75; return Con(lerp(k, n, 0.62), 1.15); } // cyberpunk
    if (id == 22) return Con(Sat(k, 0.78), 0.82) * float3(1.05, 1.02, 0.88) + float3(0.045, 0.06, 0.05) * (1.2 - l); // instantânea
    if (id == 23) return Con(lerp(Sat(k, 0.62), float3(l * 1.12 + 0.03, l * 0.86, l * 0.55), 0.38), 0.95) + float3(0.05, 0.02, 0); // anos 70
    if (id == 24) return lerp(float3(0.12, 0.07, 0.05), float3(0.98, 0.91, 0.81), s) * 0.8 + k * 0.2;  // café
    if (id == 25) return lerp(float3(0.02, 0.05, 0.22), float3(0.80, 0.94, 1.0), smoothstep(0.02, 0.95, l)); // azul e gelo
    if (id == 26) { float3 n = lerp(float3(0.03, 0, 0.01), float3(0.90, 0.07, 0.09), smoothstep(0.02, 0.55, l)); return lerp(n, float3(1, 0.93, 0.88), smoothstep(0.55, 1, l)); } // vermelho
    if (id == 27) { float3 q = k + k * 0.75 * pow(saturate(1 - l), 4); return Con(lerp(Sat(q, 1.32), q, saturate(max(q.r, max(q.g, q.b)) - min(q.r, min(q.g, q.b))) * 0.5), 1.1); } // partida
    if (id == 28) return Con(Sat(k, 0.6), 1.04) * float3(0.92, 1.0, 1.1) + float3(0.03, 0.05, 0.08) * l;  // gelo
    if (id == 29) return Con(l.xxx, 0.86) * float3(0.86, 0.9, 0.96) * 0.86;                          // grafite
    if (id == 30) return pow(saturate(l * 1.22 + 0.06), 0.82).xxx * float3(1, 0.995, 0.98);            // giz
    if (id == 31) { float3 q = Sat(k, 0.9); q = lerp(q, q * q * (3 - 2 * q), 0.35); return q * lerp(float3(0.90, 0.99, 1.10), float3(0.99, 1.01, 1.0), s) + float3(0.02, 0.035, 0.05) * (1 - l); } // filme frio
    if (id == 32) { float3 q = Sat(k, 0.94); q = lerp(q, q * q * (3 - 2 * q), 0.45); return q * lerp(float3(0.97, 1.0, 1.0), float3(1.09, 1.01, 0.87), s) + float3(0.035, 0.022, 0.018) * (1 - l); } // filme quente
    if (id == 33) return Sat(k, 0.86) * 0.84 + 0.075 - float3(0.0, 0.004, 0.01) * l;                 // fosco
    if (id == 34) return Con(Sat(k, 0.5), 1.18) * lerp(float3(0.92, 0.99, 1.07), float3(1.02, 1.0, 0.97), s); // concreto
    if (id == 35) { float quente = saturate((k.r - k.b) * 1.6); float3 q = lerp(Sat(k, 0.62) * float3(0.88, 1.0, 1.04), Sat(k, 1.05) * float3(1.06, 0.97, 0.9), quente); return Con(q, 1.14); } // rua
    if (id == 36) return Con(Sat(k, 0.85) * lerp(float3(0.74, 0.89, 1.20), float3(1.15, 0.99, 0.79), smoothstep(0.18, 0.72, l)), 1.08) + float3(0, 0.004, 0.02); // tungstênio
    if (id == 37) return (l * 0.92 + 0.07 - 0.05 * l * l).xxx * float3(1.01, 1, 0.985);                 // macio
    if (id == 38) { float v = saturate(k.r * 0.92 + k.g * 0.22 - k.b * 0.16); return Con((v * v * (3 - 2 * v) * 0.6 + v * 0.4).xxx, 1.1); } // céu escuro
    if (id == 39) { float3 q = k + k * 0.22 * pow(saturate(1 - l), 3); return Con(Sat(q, 1.1), 1.06); }  // limpo
    return k;
}
/// filtro .cube: duas leituras vizinhas no azul, o resto a placa já mistura
float3 Cubo(float3 k)
{
    float n = c[22].z, b = saturate(k.b) * (n - 1), z = floor(b); float2 p = saturate(k.rg) * (n - 1) + 0.5; float2 d = float2(n * n, n);
    return lerp(t2.SampleLevel(sm, float2(p.x + z * n, p.y) / d, 0).rgb, t2.SampleLevel(sm, float2(p.x + min(z + 1, n - 1) * n, p.y) / d, 0).rgb, b - z);
}

float2 H2(float2 p) { return float2(H(p), H(p + 17.31)); }
float Tira(float2 p, float2 cel, float seed, float dens, out float2 f, out float2 id) { float2 q = p * cel; id = floor(q) + seed; f = frac(q) - 0.5; return step(1 - dens, H(id * 1.37 + 3.1)); }
float3 Borda(float2 uv, float2 px)
{ // força da borda em x; luz média em y
    float a = Luma(S(uv + px * float2(-1, -1)).rgb), b = Luma(S(uv + px * float2(0, -1)).rgb), d = Luma(S(uv + px * float2(1, -1)).rgb), e = Luma(S(uv + px * float2(-1, 0)).rgb);
    float g = Luma(S(uv + px * float2(1, 0)).rgb), h = Luma(S(uv + px * float2(-1, 1)).rgb), i = Luma(S(uv + px * float2(0, 1)).rgb), j = Luma(S(uv + px * float2(1, 1)).rgb);
    float x = d + 2 * g + j - a - 2 * e - h, y = h + 2 * i + j - a - 2 * b - d; return float3(sqrt(x * x + y * y), (a + b + d + e + g + h + i + j) / 8, 0);
}

/// "mais" é sempre uma constante: quem não usa os efeitos extras recebe um programa menor na placa.
float4 Tudo(V i, uniform bool mais)
{
    float2 uv = i.uv; float time = c[3].w; float seed = c[14].z;
    float2 dst = c[14].xy; float asp = c[12].w;

    // máscara: cantos arredondados e cortina
    float mask = 1;
    if (c[12].z > 0.001)
    {
        float2 h = float2(asp, 1) * 0.5; float r = c[12].z * min(h.x, h.y);
        float2 q = abs((uv - 0.5) * float2(asp, 1)) - h + r;
        float dd = length(max(q, 0)) + min(max(q.x, q.y), 0) - r;
        mask = saturate(0.5 - dd * dst.y);
    }
    if (c[13].x > 0.001) mask *= smoothstep(-0.02, 0.02, (1 - c[13].x) * 1.04 - 0.02 - uv.x);

    // efeitos que deformam
    float fish = c[10].x, pix = c[9].y, vhs = c[9].z, gl = c[8].z;
    if (fish > 0.001) { float2 p = (uv - 0.5) * 2; float d2 = dot(p, p) * 0.5; uv = p * (1 - fish * 0.45 * (1 - d2)) * 0.5 + 0.5; }
    if (c[9].w > 0.5) uv.x = 0.5 - abs(uv.x - 0.5);
    if (c[10].w > 0.001) { float2 p = (uv - 0.5) * float2(asp, 1); float a = atan2(p.y, p.x), r = length(p); float seg = 6.2831853 / 6; a = abs(frac(a / seg + time * 0.02) - 0.5) * seg; uv = lerp(uv, float2(cos(a) / asp, sin(a)) * r + 0.5, c[10].w); }
    if (c[11].x < -0.5) uv.x += sin(uv.y * 14 + time * 4) * 0.02 * -c[11].x;
    if (pix > 0.001) { float n = lerp(160, 14, sqrt(pix)); float2 g = float2(round(n * asp), n); uv = (floor(uv * g) + 0.5) / g; }
    float fora = 0; float fase = floor(time * 14);
    if (mais)
    {
        if (c[21].y > 0.001) { float n = c[21].y < 0.63 ? 2 : c[21].y < 0.86 ? 3 : 4; uv = frac(uv * n); }
        float onda = c[19].w; if (onda > 0.001) { uv = (uv - 0.5) * (1 - 0.06 * onda) + 0.5; uv += float2(sin(uv.y * 11 + time * 3), cos(uv.x * 8 + time * 2.3) * 0.8) * 0.028 * onda; }
        float giro = c[20].x; if (giro > 0.001) { float2 p = (uv - 0.5) * float2(asp, 1); float r = length(p), an = giro * 4.5 * pow(saturate(1 - r / 0.62), 1.6) * (0.85 + 0.15 * sin(time * 1.5)), s = sin(an), o = cos(an); p = float2(p.x * o - p.y * s, p.x * s + p.y * o); uv = p / float2(asp, 1) + 0.5; }
        float tubo = c[18].z; if (tubo > 0.001) { float2 p = (uv - 0.5) * 2; p *= 1 + float2(p.y * p.y, p.x * p.x) * float2(0.045, 0.06) * tubo * 1.6; uv = p * 0.5 + 0.5; float2 e = abs(p) - 1; fora = saturate(max(e.x * asp, e.y) * dst.y * 0.5 + 0.5); }
        float ripa = c[23].z; if (ripa > 0.001) { float n = round(lerp(46, 20, ripa) * asp / 1.78), fr = frac(uv.x * n) * 2 - 1; uv.x = saturate(uv.x + fr * abs(fr) * 0.085 * ripa); } // vidro canelado: cada ripa puxa a imagem do lado
        float velho = c[18].y; if (velho > 0.001) uv += (H2(float2(fase, 5)) - 0.5) * float2(0.004, 0.008) * velho;
    }
    float band = 0;
    if (gl > 0.001)
    {
        float ft = floor(time * 12); float on = step(0.3, H(float2(ft, seed + 3)));
        float row = floor(uv.y * 18); band = (H(float2(row, ft + seed)) - 0.5) * step(0.6, H(float2(row + 7, ft))) * on * gl;
        uv.x += band * 0.35;
    }
    if (vhs > 0.001)
    {
        uv.x += (H(float2(floor(uv.y * dst.y * 0.5), floor(time * 30))) - 0.5) * 0.004 * vhs;
        uv.x += sin(uv.y * 3 + time * 1.7) * 0.0025 * vhs + smoothstep(0.985, 1, sin(uv.y * 2.4 - time * 1.1)) * 0.03 * vhs;
    }

    float split = c[8].w * 0.014 + abs(band) * 0.09 + gl * 0.012 + vhs * 0.0035;
    float4 k = S(uv);
    if (split > 0.0001) { float4 r = S(uv + float2(split, 0)), b = S(uv - float2(split, 0)); k = float4(r.r, k.g, b.b, max(k.a, max(r.a, b.a) * step(0.5, c[3].y))); }

    if (mais)
    {
        float zb = c[17].x, lat = c[17].y, foco = c[17].z, j; float4 soma = 0; float gr = H(i.uv * dst + 0.37);
        if (zb > 0.001) { [loop] for (j = 0; j < 18; j++) soma += S(lerp(uv, 0.5, (j + gr) / 18 * 0.34 * zb)); float cen = smoothstep(0.04, 0.34, length((uv - 0.5) * float2(asp, 1))); k = lerp(k, soma / 18, cen); }
        if (lat > 0.001) { soma = 0; [loop] for (j = 0; j < 18; j++) soma += S(uv + float2(((j + gr) / 18 - 0.5) * 0.16 * lat, 0)); k = soma / 18; }
        if (foco > 0.001) { float4 b = t1.SampleLevel(sm, Map(uv), 0); if (c[3].y < 0.5) b.a = 1; float2 p = (uv - 0.5) * float2(min(asp, 1.5), 1); k = lerp(k, b, smoothstep(0.5 - 0.34 * foco, 0.78 - 0.4 * foco, length(p))); }
    }

    if (mais) { float mini = c[23].w; if (mini > 0.001) { float4 b = t1.SampleLevel(sm, Map(uv), 0); if (c[3].y < 0.5) b.a = 1; k = lerp(k, b, smoothstep(0.10, 0.40, abs(uv.y - 0.52)) * saturate(mini * 1.6)); } }

    float sharp = c[5].w;
    if (sharp > 0.001)
    {
        float2 px = 1.0 / max(c[7].zw, 1);
        float4 n = S(uv + float2(px.x, 0)) + S(uv - float2(px.x, 0)) + S(uv + float2(0, px.y)) + S(uv - float2(0, px.y));
        k.rgb = max(0, k.rgb + (k.rgb * 4 - n.rgb) * sharp * 0.6);
    }
    float a = k.a; float3 col = a > 0.0001 ? k.rgb / a : 0;

    // recorte de cor (fundo verde)
    if (c[11].x > 0.5)
    {
        float3 key = c[11].yzw;
        float2 kc = float2(dot(key, float3(-0.1146, -0.3854, 0.5)), dot(key, float3(0.5, -0.4542, -0.0458)));
        float2 pc = float2(dot(col, float3(-0.1146, -0.3854, 0.5)), dot(col, float3(0.5, -0.4542, -0.0458)));
        float dk = distance(kc, pc);
        float m = smoothstep(c[12].x, c[12].x + c[12].y + 0.001, dk);
        if (c[9].x > 0.001)
        { // encolhe a borda: usa o menor valor da vizinhança
            float2 px = c[9].x * 3 / max(c[7].zw, 1); float2 o[4] = { float2(px.x, 0), float2(-px.x, 0), float2(0, px.y), float2(0, -px.y) };
            [unroll] for (int q = 0; q < 4; q++) { float3 n = S(uv + o[q]).rgb; float2 nc = float2(dot(n, float3(-0.1146, -0.3854, 0.5)), dot(n, float3(0.5, -0.4542, -0.0458))); m = min(m, smoothstep(c[12].x, c[12].x + c[12].y + 0.001, distance(kc, nc))); }
        }
        if (c[14].w > 0.5) return float4(m.xxx, 1) * mask;
        a *= m; float sp = c[10].z;
        if (key.g > key.r && key.g > key.b) col.g = lerp(col.g, min(col.g, max(col.r, col.b) * 1.02), sp);
        else if (key.b > key.r && key.b > key.g) col.b = lerp(col.b, min(col.b, max(col.r, col.g) * 1.02), sp);
    }

    // brilho (glow)
    if (c[8].y > 0.001) { float3 g = t1.SampleLevel(sm, Map(uv), 0).rgb; g = max(0, g - 0.25) * 1.6; col = 1 - (1 - saturate(col)) * (1 - saturate(g * c[8].y)); }

    float3 raio = 0; float2 borda = 0; if (mais)
    {
        if (c[22].w > 0.001) { float3 g = t1.SampleLevel(sm, Map(uv), 0).rgb; float hl = smoothstep(0.30, 0.90, max(g.r, max(g.g, g.b))) * (1 - 0.75 * smoothstep(0.45, 0.95, Luma(col))); col = 1 - (1 - saturate(col)) * (1 - saturate(float3(1.0, 0.26, 0.07) * hl * 0.7 * c[22].w)); } // halação: o vermelho que vaza em volta do claro no filme
        if (c[23].x > 0.001) { float3 g = t1.SampleLevel(sm, Map(uv), 0).rgb; col = lerp(col, 1 - (1 - saturate(col)) * (1 - g * 0.62), 0.75 * c[23].x) * (1 - 0.10 * c[23].x) + 0.03 * c[23].x; } // névoa: o claro se espalha e o contraste baixa
        if (c[23].y > 0.001) { float j, gr = H(i.uv * dst + 0.61); float3 q2 = 0; [loop] for (j = 0; j < 26; j++) { float u = ((j + gr) / 26 - 0.5) * 2, w = 1 - abs(u); float3 q = S(float2(uv.x + u * 0.42, uv.y)).rgb; q2 += smoothstep(0.50, 0.95, Luma(q)) * w * w; } raio += float3(0.30, 0.58, 1.0) * q2 * 0.20 * c[23].y; } // reflexo de lente de cinema: um risco azul deitado
        if (c[18].x > 0.001)
        { // raios que saem do que já é claro, na direção de um ponto no alto
            float2 sol = float2(0.5 + 0.28 * sin(time * 0.45), 0.02); float j, gr = H(i.uv * dst + frac(time) * 7); [loop] for (j = 0; j < 22; j++) { float u = (j + gr) / 22; float3 q = S(lerp(uv, sol, u * 0.72)).rgb; raio += q * smoothstep(0.42, 0.9, Luma(q)) * (1 - u); } raio *= c[18].x * 0.2;
        }
        if (c[19].y > 0.001 || c[19].z > 0.001 || c[18].w > 0.001) borda = Borda(uv, max(1.2 / dst, 0.0011 * float2(1 / asp, 1))).xy;
    }

    // ajustes de cor
    col *= exp2(c[4].x * 1.5);
    col *= float3(1 + c[4].w * 0.22, 1 - abs(c[4].w) * 0.01, 1 - c[4].w * 0.22);
    col *= float3(1 + c[5].x * 0.1, 1 - c[5].x * 0.14, 1 + c[5].x * 0.1);
    float l = Luma(col);
    col += col * c[5].z * 0.9 * pow(saturate(1 - l), 3);
    col += (c[5].y > 0 ? (1 - saturate(col)) : col) * c[5].y * 0.6 * smoothstep(0.4, 1, l);
    col += c[15].rgb * (1 - saturate(l)) * (1 - saturate(l)) * 0.35 + c[16].rgb * saturate(l) * 0.35;
    col = Con(col, 1 + c[4].y * (c[4].y > 0 ? 0.9 : 0.7));
    float mx = max(col.r, max(col.g, col.b)), mn = min(col.r, min(col.g, col.b));
    col = Sat(col, 1 + c[4].z + c[6].w * (1 - saturate(mx - mn)));
    if (abs(c[6].y) > 0.001) col = HueRotate(col, c[6].y * 3.14159);
    col = lerp(col, col * 0.78 + 0.13, c[6].z);
    col = saturate(col);

    int f = (int)c[7].x;
    if (f > 900) col = saturate(lerp(col, saturate(Cubo(col)), c[7].y));
    else if (f > 0) col = saturate(lerp(col, saturate(Filter(f, col, i.uv)), c[7].y));

    if (mais)
    {
        float2 tela = i.uv * float2(asp, 1); float j, l2 = Luma(col); float2 fr, id;
        if (c[19].x > 0.001) { float n = lerp(9, 2.4, c[19].x); float3 q = Sat(col, 1.25); col = lerp(col, saturate(floor(q * n + 0.5) / n), saturate(c[19].x * 4)); }
        if (c[18].w > 0.001)
        { // retícula de quadrinho: o tamanho do ponto vem da luz no centro dele
            float cel = lerp(1.0 / 120, 1.0 / 46, c[18].w); float2x2 g = float2x2(0.7071, -0.7071, 0.7071, 0.7071); float2 q = mul(g, tela) / cel, z = floor(q) + 0.5, ce = mul(z * cel, g); float4 a4 = S(uv + (ce - tela) / float2(asp, 1)); float3 p3 = saturate(a4.rgb); float lz = Luma(p3), mz = max(p3.r, max(p3.g, p3.b)) + 0.001;
            float cl = pow(saturate(lz), 0.55), ra = sqrt(saturate(1.04 - cl * 1.12)) * 0.66, bor = 1.2 / (cel * dst.y); float dot1 = 1 - smoothstep(ra - bor, ra + bor, length(q - z)); float3 papel = lerp(float3(1, 0.98, 0.93), saturate(Sat(p3 / mz, 1.25)), 0.8 * smoothstep(0.02, 0.2, mz)) * lerp(0.62, 1, smoothstep(0.05, 0.45, cl)), tinta = papel * float3(0.16, 0.15, 0.24); float traco = saturate(borda.x * 1.3 - 0.22); col = lerp(col, lerp(lerp(papel, tinta, dot1), float3(0.03, 0.03, 0.06), traco), saturate(c[18].w * 3));
        }
        if (c[19].z > 0.001) { float t = 1 - saturate(borda.x * 1.9 - 0.08), h1 = 0.5 + 0.5 * sin((tela.x + tela.y) * 420), h2 = 0.5 + 0.5 * sin((tela.x - tela.y) * 420); t *= 1 - (1 - smoothstep(0.08, 0.3, borda.y)) * 0.34 * h1 - (1 - smoothstep(0.0, 0.12, borda.y)) * 0.4 * h2; col = lerp(col, float3(0.965, 0.955, 0.93) * lerp(0.16, 1, t), c[19].z); }
        if (c[19].y > 0.001) { float3 cr = 0.5 + 0.5 * cos(6.2831853 * (tela.x * 0.35 + tela.y * 0.25 + time * 0.12 + float3(0.0, 0.33, 0.67))); cr = lerp(cr, 1, 0.18); float e = saturate(borda.x * 1.5 - 0.1); col = lerp(col, col * 0.14 + cr * e * 1.25, c[19].y); }
        if (c[21].w > 0.001) col = lerp(col, 1 - col, c[21].w);
        if (c[22].x > 0.001) { float3 q = lerp(float3(0.02, 0.0, 0.16), float3(0.42, 0.0, 0.62), smoothstep(0, 0.25, l2)); q = lerp(q, float3(0.95, 0.16, 0.22), smoothstep(0.22, 0.48, l2)); q = lerp(q, float3(1, 0.72, 0.08), smoothstep(0.45, 0.72, l2)); q = lerp(q, float3(1, 1, 0.9), smoothstep(0.72, 0.96, l2)); col = lerp(col, q, c[22].x); }
        if (c[22].y > 0.001) { float g = saturate(pow(l2, 0.72) * 1.15 + (H(floor(i.uv * dst / 1.5) + frac(fase * 0.137) * 91) - 0.5) * 0.2); float2 p = (i.uv - 0.5) * float2(min(asp, 1.6), 1); col = lerp(col, float3(0.10, 1.0, 0.30) * g * (0.93 + 0.07 * sin(i.uv.y * 700)) * smoothstep(0.86, 0.36, length(p)), c[22].y); }
        col = 1 - (1 - saturate(col)) * (1 - saturate(raio));
        if (c[17].w > 0.001)
        { // luz que entra pela beirada do filme
            float t = time * 0.55; float2 a1 = float2(-0.08 + 0.16 * sin(t), 0.3 + 0.35 * cos(t * 0.8)), a2 = float2(1.06 + 0.12 * sin(t * 1.2 + 2), 0.65 + 0.3 * sin(t * 0.7 + 1)); float2 p1 = (i.uv - a1) * float2(1.7, 0.62), p2 = (i.uv - a2) * float2(2.1, 0.6);
            float3 lz = float3(1, 0.42, 0.10) * exp(-dot(p1, p1) * 5) * (1.0 + 0.25 * sin(t * 3)) + float3(1, 0.16, 0.28) * exp(-dot(p2, p2) * 6.5) * 0.9 + float3(1, 0.8, 0.45) * exp(-dot(p1, p1) * 11) * 0.3; col = 1 - (1 - col) * (1 - saturate(lz * c[17].w * 1.35));
        }
        if (c[20].z > 0.001) { [loop] for (j = 0; j < 5; j++) { float e = 4 + j * 3.2; float2 p = tela; p.y -= time * (0.36 - j * 0.045); p.x += sin(time * 0.7 + j * 2.1 + tela.y * 2.4) * 0.035; float on = Tira(p, e, j * 31, 0.25 + 0.65 * c[20].z, fr, id); float2 o = (H2(id) - 0.5) * 0.62; float r = lerp(0.05, 0.13, H(id + 9.7)); col = lerp(col, float3(0.96, 0.98, 1), on * smoothstep(r, r * 0.25, length(fr - o)) * (0.92 - j * 0.12)); } }
        if (c[20].w > 0.001)
        {
            col = lerp(col, Sat(col, 0.72) * float3(0.84, 0.91, 1.0), 0.75 * c[20].w); [loop] for (j = 0; j < 3; j++) { float2 p = tela; p.x += tela.y * (0.10 + j * 0.02); float2 cel = float2(46 + j * 26, 2.2 + j * 0.8); p.y -= time * (2.1 - j * 0.35) + H(float2(floor(p.x * cel.x), j)) * 7; float on = Tira(p, cel, j * 53, 0.12 + 0.4 * c[20].w, fr, id); col += on * smoothstep(0.16, 0, abs(fr.x)) * smoothstep(-0.5, 0.35, fr.y) * step(fr.y, 0.4) * float3(0.8, 0.9, 1) * (0.34 - j * 0.07); }
        }
        if (c[21].x > 0.001) { [loop] for (j = 0; j < 4; j++) { float e = 5 + j * 3; float2 p = tela; p.y += time * (0.34 - j * 0.05); p.x += sin(time * 1.1 + j * 1.7 + tela.y * 5) * 0.03; float on = Tira(p, e, j * 23 + 7, 0.1 + 0.42 * c[21].x, fr, id); float2 o = (H2(id) - 0.5) * 0.6; float d = length(fr - o), pis = 0.6 + 0.4 * sin(time * (6 + 7 * H(id)) + id.x * 3), g = on * pis * (smoothstep(0.055, 0.015, d) * 1.3 + 0.0045 / (d * d + 0.008) * smoothstep(0.4, 0.05, d)); col += lerp(float3(1, 0.26, 0.04), float3(1, 0.72, 0.28), H(id + 4)) * g * smoothstep(-0.25, 0.9, i.uv.y); } }
        if (c[18].y > 0.001)
        {
            float v = c[18].y; col = lerp(col, lerp(col, l2 * float3(1.06, 0.97, 0.80) + float3(0.03, 0.02, 0.01), 0.72), v); col *= 1 + (H(float2(fase, 2)) - 0.5) * 0.2 * v;
            [loop] for (j = 0; j < 3; j++) { float x = H(float2(floor(fase / (2 + j)), j * 7 + 1)); col += step(0.45, H(float2(floor(fase / 3), j + 11))) * smoothstep(0.0016, 0, abs(i.uv.x - x + 0.002 * sin(i.uv.y * 9 + j))) * 0.3 * v * (0.6 + 0.4 * H(float2(floor(i.uv.y * 40), fase))); }
            [loop] for (j = 0; j < 7; j++) { float2 p = H2(float2(fase * 1.3, j * 3.7)); float2 d = (i.uv - p) * float2(asp, 1); d.x *= 1 + 0.8 * sin(j * 4); float r = 0.0015 + 0.005 * H(float2(j, fase)); col = lerp(col, j < 4 ? 0.04 : 0.93, smoothstep(r, r * 0.5, length(d)) * 0.8 * v * step(0.35, H(float2(fase, j + 40)))); }
            float2 q = (i.uv - 0.5) * 1.5; col *= lerp(1, smoothstep(1.15, 0.3, dot(q, q)), 0.75 * v);
        }
        if (c[18].z > 0.001)
        {
            float v = c[18].z, n = min(dst.y / 3, 300); float lin = 0.5 + 0.5 * cos(uv.y * n * 6.2831853); float m = frac(uv.x * n * asp) * 3; float3 tri = float3(m < 1, m >= 1 && m < 2, m >= 2); col = lerp(col, col * 1.32 * lerp(1, 0.42 + 0.58 * lin, 0.8) * lerp(1, 0.72 + tri * 0.84, dst.y > 500 ? 0.7 : 0.08), v); col *= 1 + 0.05 * v * smoothstep(0.92, 1, sin(uv.y * 3 - time * 2.4)); float2 q = (uv - 0.5) * 1.5; col *= lerp(1, smoothstep(1.35, 0.35, dot(q, q)), 0.6 * v); col *= 1 - fora;
        }
        if (c[20].y > 0.001) col = lerp(col, 1, pow(1 - frac(time * 2), 4) * 0.85 * c[20].y); // duas vezes por segundo: rápido no olho, abaixo do limite de três que pode fazer mal
        if (c[21].z > 0.001) { float b = c[21].z * 0.2; col *= smoothstep(-0.7, 0.7, (min(i.uv.y, 1 - i.uv.y) - b) * dst.y); }
        col = saturate(col);
    }

    // acabamento
    if (vhs > 0.001)
    {
        col = lerp(col, Sat(col, 0.75) * float3(1.04, 0.98, 1.04), vhs);
        col *= 1 - vhs * 0.14 * (0.5 + 0.5 * sin(i.uv.y * dst.y * 1.6));
        col += (H(i.uv * dst + frac(time) * 61) - 0.5) * 0.09 * vhs;
    }
    if (c[10].y > 0.001) col += (H(floor(i.uv * dst / 1.5) + frac(floor(time * 24) * 0.137) * 97) - 0.5) * 0.32 * c[10].y * (1 - 0.5 * Luma(col));
    if (c[6].x > 0.001) { float2 p = (i.uv - 0.5) * 1.5; col *= lerp(1, smoothstep(1.05, 0.25, dot(p, p)), c[6].x); }
    col = lerp(saturate(col), 1, c[13].y);

    a *= mask * c[3].z;
    return float4(col * a, a);
}
float4 Main(V i) : SV_Target { return Tudo(i, false); }
float4 MainX(V i) : SV_Target { return Tudo(i, true); }

// ---------------- câmera lenta lisa ----------------
// Acha, para cada ponto do quadro que falta, de onde ele veio no quadro A (t0) e para onde vai no quadro B (t1). Começa numa imagem bem pequena, onde
// um movimento grande vira poucos pontos, e vai acertando nas maiores. O movimento é guardado em partes do quadro: x, y e, em z, o quanto não bateu.
// Menor: reduz a imagem com quatro leituras espalhadas. c[2].xy = distância das leituras.
float4 Menor(V i) : SV_Target { float2 d = c[2].xy; return (t0.SampleLevel(sm, i.uv - d, 0) + t0.SampleLevel(sm, i.uv + d, 0) + t0.SampleLevel(sm, i.uv + float2(d.x, -d.y), 0) + t0.SampleLevel(sm, i.uv + float2(-d.x, d.y), 0)) / 4; }
// c[2].xy = um ponto desta imagem; c[2].z = instante entre A e B (0 a 1)
// Compara o desenho, não o brilho: numa tela que escurece, o que está parado continua parado.
float Bate(float2 a, float2 b, float2 d, int n)
{
    float3 k[25], m = 0; int j = 0, r = n * 2 + 1; [unroll(5)] for (int y = 0; y < r; y++) [unroll(5)] for (int x = 0; x < r; x++) { float2 o = float2(x - n, y - n) * d; k[j] = t0.SampleLevel(sm, a + o, 0).rgb - t1.SampleLevel(sm, b + o, 0).rgb; m += k[j]; j++; }
    m /= j; float s = 0; [unroll(25)] for (int i = 0; i < r * r; i++) s += dot(abs(k[i] - m), 1); return s / (r * r) + dot(abs(m), 0.2);
}
float Erro(float2 p, float2 v)
{
    float2 a = p - v * c[2].z, b = p + v * (1 - c[2].z), f = step(0, min(a, b)) * step(max(a, b), 1); return Bate(a, b, c[2].xy, 2) + (1 - f.x * f.y) * 0.08; // sair do quadro só se valer muito a pena
}
// c[2].w = já existe um resultado para melhorar (t2); c[3].x = até onde procurar em volta; c[3].y = tamanho do passo, em pontos
float4 Mover(V i) : SV_Target
{
    float2 px = c[2].xy, m = 0; float e = Erro(i.uv, 0) * 0.92 - 0.004; // empate fica parado: placar e mira não tremem
    if (c[2].w > 0.5) [loop] for (int k = 0; k < 5; k++) { float2 o = k == 0 ? 0 : k == 1 ? float2(3, 0) : k == 2 ? float2(-3, 0) : k == 3 ? float2(0, 3) : float2(0, -3); float2 v = t2.SampleLevel(sm, i.uv + o * px, 0).xy; float q = Erro(i.uv, v) + (k > 0 ? 0.002 : 0); if (q < e) { e = q; m = v; } }
    float2 base = m; int r = (int)c[3].x;
    [loop] for (int y = -r; y <= r; y++) [loop] for (int x = -r; x <= r; x++) { if (x == 0 && y == 0) continue; float2 v = base + float2(x, y) * px * c[3].y; float q = Erro(i.uv, v) + 0.0015 * (abs(x) + abs(y)) * c[3].y; if (q < e) { e = q; m = v; } }
    return float4(m, max(e, 0), 1);
}
// Alisa: de cada ponto e seus vizinhos, fica o movimento mais parecido com o de todos. Tira os pontos soltos sem borrar a beirada das coisas.
float4 Alisar(V i) : SV_Target
{
    float3 q[9]; int j; [unroll] for (j = 0; j < 9; j++) q[j] = t0.SampleLevel(sm, i.uv + float2(j % 3 - 1, j / 3 - 1) * c[2].xy, 0).xyz; float best = 1e9; float3 r = q[4];
    [unroll] for (j = 0; j < 9; j++) { float d = 0; [unroll] for (int k = 0; k < 9; k++) d += length(q[j].xy - q[k].xy); if (j == 4) d *= 0.95; if (d < best) { best = d; r = q[j]; } } return float4(r, 1);
}
// Junta: cada lado é puxado para o meio do caminho, mas só onde isso encaixa melhor do que deixar parado, conferido na imagem inteira.
float4 Meio(V i) : SV_Target
{
    float f = c[2].z; float2 v = t2.SampleLevel(sm, i.uv, 0).xy; float still = Bate(i.uv, i.uv, c[3].zw * 1.5, 1) + 0.002, moved = Bate(i.uv - v * f, i.uv + v * (1 - f), c[3].zw * 1.5, 1) + 0.012; // quase igual parado: fica parado
    v *= 1 - smoothstep(0.75, 1.05, moved / still); float2 pa = i.uv - v * f, pb = i.uv + v * (1 - f); float g = f; bool oa = any(pa < 0) || any(pa > 1), ob = any(pb < 0) || any(pb > 1); if (oa && !ob) g = 1; if (ob && !oa) g = 0;
    return float4(lerp(t0.SampleLevel(sm, pa, 0).rgb, t1.SampleLevel(sm, pb, 0).rgb, g), 1);
}
// Sem placa de vídeo: só mistura os dois.
float4 Mistura(V i) : SV_Target { return float4(lerp(t0.SampleLevel(sm, i.uv, 0).rgb, t1.SampleLevel(sm, i.uv, 0).rgb, c[2].z), 1); }

// Vídeo de 10 bits, como o HDR do iPhone, direto do decodificador: t0 = luz, t1 = cor. c[2] = tamanho de origem e de saída; c[3].x = 0 comum, 1 HLG, 2 PQ, 3 cores largas sem HDR; c[3].y = faixa cheia.
float4 Dez(V i) : SV_Target
{
    float2 px = 1 / c[2].xy, k = c[2].xy / c[2].zw * px; float y = 0; float2 q = 0, side = float2(px.x * 0.5, 0); // a cor fica alinhada com a coluna da esquerda
    if (c[2].x < c[2].z * 1.05) { y = t0.SampleLevel(sm, i.uv, 0).r; q = t1.SampleLevel(sm, i.uv + side, 0).rg; }
    else { [unroll] for (int a = 0; a < 4; a++) [unroll] for (int b = 0; b < 4; b++) y += t0.SampleLevel(sm, i.uv + (float2(a, b) - 1.5) / 4 * k, 0).r / 16; [unroll] for (int d = 0; d < 4; d++) q += t1.SampleLevel(sm, i.uv + side + (float2(d & 1, d >> 1) - 0.5) / 2 * k, 0).rg / 4; }
    y *= 65535.0 / 64; q = q * (65535.0 / 64) - 512; if (c[3].y > 0.5) { y /= 1023; q /= 1023; } else { y = (y - 64) / 876; q /= 896; } int mode = (int)c[3].x;
    if (mode == 0) return float4(saturate(float3(y + 1.5748 * q.y, y - 0.1873 * q.x - 0.4681 * q.y, y + 1.8556 * q.x)), 1);
    float3 e = saturate(float3(y + 1.4746 * q.y, y - 0.16455 * q.x - 0.57135 * q.y, y + 1.8814 * q.x)); // 1 = branco comum, 203 nits
    if (mode == 1) { e = e <= 0.5 ? e * e / 3 : (exp((e - 0.55991073) / 0.17883277) + 0.28466892) / 12; e *= pow(max(dot(e, float3(0.2627, 0.6780, 0.0593)), 1e-6), 0.2) * (1000.0 / 203); }
    else if (mode == 2) { float3 p = pow(e, 1 / 78.84375); e = pow(max(p - 0.8359375, 0) / (18.8515625 - 18.6875 * p), 1 / 0.1593017578125) * (10000.0 / 203); }
    else e = pow(e, 2.2);
    e = float3(dot(e, float3(1.6605, -0.5876, -0.0728)), dot(e, float3(-0.1246, 1.1329, -0.0083)), dot(e, float3(-0.0182, -0.1006, 1.1187))); float l = max(Luma(e), 0), low = min(e.r, min(e.g, e.b)); if (low < 0) e = lerp(l, e, l / (l - low));
    if (mode < 3) { float m = max(e.r, max(e.g, e.b)); if (m > 0.5) { float x = min((m - 0.5) / (1000.0 / 203 - 0.5), 1); float3 each = max(e - 0.5, 0) / (1000.0 / 203 - 0.5); each = min(e, 0.5) + 0.5 * each * 1.1272 / (each + 0.1272); e = lerp(e * (0.5 + 0.5 * x * 1.1272 / (x + 0.1272)) / m, each, 0.5); } } // até a metade não muda; dali para cima o brilho é dobrado para caber na tela
    return float4(pow(saturate(e), 1 / 2.2), 1);
}
