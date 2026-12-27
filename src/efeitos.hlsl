// Efeitos do Klipa que têm programa próprio na placa de vídeo. O build corta este arquivo: o que vem antes da primeira linha "//#" é o começo comum,
// e cada "//# chave | nome | força | b @1.1" vira um programa. "b" = precisa da imagem desfocada em t1; "d" = acompanha a duração da caixinha; "@" = segundo do efeito que a amostra parada mostra. "//= grupo: chaves" abre um grupo e põe nele
// os efeitos antigos, que moram em shaders.hlsl. Chave publicada nunca muda de nome: projeto salvo depende dela.
// Algumas ideias partiram de acervos livres (MIT): ISF-Files, da VIDVOX, e PixiJS Filters. As contas foram escritas para o Klipa.
cbuffer C : register(b0) { float4 c[24]; };
Texture2D t0 : register(t0); Texture2D t1 : register(t1); SamplerState sm : register(s0);
struct V { float4 p : SV_Position; float2 uv : TEXCOORD0; };
static float f, T, asp, dur; static float2 tam, px;
static const float PI = 3.14159265;
float H(float2 p) { float3 q = frac(float3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float2 H2(float2 p) { float3 q = frac(float3(p.xyx) * float3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
float Ru(float2 p) { float2 i = floor(p), u = frac(p); u = u * u * (3 - 2 * u); return lerp(lerp(H(i), H(i + float2(1, 0)), u.x), lerp(H(i + float2(0, 1)), H(i + 1), u.x), u.y); }
float Fu(float2 p) { float s = 0, a = .5; [unroll] for (int i = 0; i < 4; i++) { s += a * Ru(p); p = mul(p, float2x2(1.6, 1.2, -1.2, 1.6)) + 7.3; a *= .5; } return s / .9375; }
float2 Gira(float2 p, float a) { float s = sin(a), o = cos(a); return float2(p.x * o - p.y * s, p.x * s + p.y * o); }
// P lê a imagem parando na beirada; M volta espelhando; B lê a desfocada
float4 P(float2 u) { return t0.SampleLevel(sm, u, 0); }
float4 M(float2 u) { u = abs(u); return t0.SampleLevel(sm, 1 - abs(1 - frac(u * .5) * 2), 0); }
float4 B(float2 u) { return t1.SampleLevel(sm, u, 0); }
float L(float3 k) { return dot(k, float3(.2126, .7152, .0722)); }
float3 Sa(float3 k, float s) { return lerp(L(k).xxx, k, s); }
float3 Te(float3 a, float3 b) { return 1 - (1 - saturate(a)) * (1 - saturate(b)); }
float2 Ce(float2 u) { return (u - .5) * float2(asp, 1); } // do meio, com círculo redondo
float2 De(float2 p) { return p / float2(asp, 1) + .5; }
float2 Per(float2 p, float2 g) { return p / max(.2, 1 + dot(p, g)); } // plano inclinado na frente da câmera
float gmod2(float k) { return k - 2 * floor(k * .5); }
float Caixa(float2 p, float2 m, float r) { float2 q = abs(p) - m + r; return length(max(q, 0)) + min(max(q.x, q.y), 0) - r; }
float Fi(float n) { return min(n, tam.y / 3.4); } // desenho fino abre em imagem pequena, senão vira borrão
float Li(float d) { return saturate(.5 - d * tam.y); } // beirada lisa de uma distância
float Bo(float2 u) { float2 g = px * max(1, tam.y / 720); float a = L(P(u + g * float2(-1, -1)).rgb), b = L(P(u + g * float2(0, -1)).rgb), d = L(P(u + g * float2(1, -1)).rgb), e = L(P(u + g * float2(-1, 0)).rgb), h = L(P(u + g * float2(1, 0)).rgb), i = L(P(u + g * float2(-1, 1)).rgb), j = L(P(u + g * float2(0, 1)).rgb), k = L(P(u + g).rgb); return length(float2(d + 2 * h + k - a - 2 * e - i, i + 2 * j + k - a - 2 * b - d)); }
// números de 3 x 5 pontos: 0 a 9, 10 = dois-pontos, 11 = R, 12 = E, 13 = C
float Num(int n, float2 p) { static const int g[14] = { 31599, 29850, 29671, 31207, 18925, 31183, 31695, 9511, 31727, 31215, 1040, 23275, 29647, 29263 }; int2 q = (int2)floor(p); if (q.x < 0 || q.x > 2 || q.y < 0 || q.y > 4) return 0; return (g[n] >> (q.y * 3 + q.x)) & 1; }
float Relogio(float2 p, float s) { int v = (int)s; int d[8] = { v / 36000 % 10, v / 3600 % 10, 10, v / 600 % 6, v / 60 % 10, 10, v / 10 % 6, v % 10 }; int i = (int)floor(p.x / 4); if (i < 0 || i > 7) return 0; return Num(d[i], float2(p.x - i * 4, p.y)); }
float4 E(float2 u);
float4 Main(V i) : SV_Target { f = c[2].x; T = c[2].y; asp = c[2].z; dur = c[2].w; tam = c[3].xy; px = c[3].zw; float4 o = E(i.uv); o.a = saturate(o.a); return float4(clamp(o.rgb, 0, o.a), o.a); }

//= Movimento: zoomb side hand shake pulse fish
//# batida | Batida | .7 | @1.04
float4 E(float2 u) { float e = exp(-frac(T * 2) * 5.5) * f; float4 s = 0; float g = H(u * tam); [loop] for (int i = 0; i < 12; i++) { float k = (i + g) / 12; s += float4(P(lerp(u, .5, e * (.10 + .10 * k) + .012 * e)).r, P(lerp(u, .5, e * (.10 + .10 * k))).ga, 0).xyzw * float4(1, 1, 0, 1) + float4(0, 0, P(lerp(u, .5, e * (.10 + .10 * k) - .012 * e)).b, 0); } s /= 12; s.a = P(u).a; return s; }

//# tranco | Tranco | .7 | @1.13
float4 E(float2 u)
{
    float k = floor(T / 1.1), t = frac(T / 1.1) * 1.1, e = exp(-t * 6.5) * f; float a = H(float2(k, 3)) * 6.283; float2 d = float2(cos(a), sin(a)) * sin(t * 48) * e * .045; float2 q = lerp(u, .5, .05 * e); float4 s = 0;
    [loop] for (int i = 0; i < 9; i++) s += M(q + d * (.55 + i / 9.0 * .9)); return s / 9;
}

//# terremoto | Terremoto | .6
float4 E(float2 u)
{
    float2 d = (float2(Ru(float2(T * 13, 1)), Ru(float2(T * 13, 9))) - .5) * .075 * f, v = (float2(Ru(float2(T * 13 + .35, 1)), Ru(float2(T * 13 + .35, 9))) - .5) * .075 * f - d; float2 q = De(Gira(Ce(lerp(u, .5, .06 * f)), (Ru(float2(T * 9, 30)) - .5) * .07 * f)) + d; float4 s = 0;
    [loop] for (int i = 0; i < 8; i++) s += M(q + v * (i / 7.0)); s /= 8; s.r = M(q + v * 1.3).r; return s;
}

//# picado | Zoom picado | .7
float4 E(float2 u) { float k = floor(T * 2), e = 1 - pow(1 - saturate(frac(T * 2) * 5), 3); float a = .06 + .30 * H(float2(k, 1)), b = .06 + .30 * H(float2(k - 1, 1)); float2 x = .5 + (H2(float2(k, 5)) - .5) * .36, y = .5 + (H2(float2(k - 1, 5)) - .5) * .36; return P(lerp(u, lerp(y, x, e), lerp(b, a, e) * f)); }

//# respira | Respiração | .6
float4 E(float2 u) { float s = sin(T * 1.7); return M(De(Gira(Ce(u), sin(T * .85) * .022 * f) * (1 - (.055 + .045 * s) * f)) + float2(sin(T * .6), cos(T * .75)) * .008 * f); }

//# pendulo | Pêndulo | .6
float4 E(float2 u) { float a = sin(T * 2.3) * .13 * f, v = cos(T * 2.3) * .035 * f; float2 p = Ce(u) + float2(0, .5); float4 s = 0; [loop] for (int i = 0; i < 8; i++) s += M(De(Gira(p, a + v * (i / 7.0 - .5)) * (1 - .10 * f) - float2(0, .5 * (1 - .10 * f)))); return s / 8; }

//# eco | Eco | .6
float4 E(float2 u) { float4 k = P(u); float t = frac(T * .8); [loop] for (int i = 1; i < 6; i++) { float z = (i - 1 + t) * .11; float4 q = P(lerp(u, .5, z)); k = max(k, q * (1 - (i - 1 + t) / 5) * 1.05 * f); } return k; }

//# rodopio | Rodopio | .6
float4 E(float2 u) { float2 p = Ce(u); float r = length(p), g = H(u * tam); float4 s = 0; [loop] for (int i = 0; i < 20; i++) s += M(De(Gira(p, ((i + g) / 20 - .5) * .7 * f * smoothstep(.08, .7, r)))); return s / 20; }

//# velozes | Linhas de velocidade | .7
float4 E(float2 u)
{
    float2 p = Ce(u); float r = length(p) / length(float2(asp, 1) * .5), a = atan2(p.y, p.x), q = floor(T * 13); float4 s = 0; float g = H(u * tam); [loop] for (int i = 0; i < 10; i++) s += P(lerp(u, .5, (i + g) / 10 * .10 * f * smoothstep(.2, 1, r))); s /= 10;
    float v = 0; [loop] for (int j = 0; j < 3; j++) { float n = 70 + j * 47, z = floor(a / 6.283 * n), h = H(float2(z, q + j * 9)), ini = lerp(.42, .95, H(float2(z, q + 40 + j))); float w = abs(frac(a / 6.283 * n) - .5) * 2; v = max(v, step(.62, h) * smoothstep(ini, ini + .22, r) * smoothstep(.75 * saturate((r - ini) * 2.4), 0, w)); } s.rgb = lerp(s.rgb, s.a, v * .92 * saturate(f * 1.3)); return s;
}

//# choque | Onda de choque | .7 | @.55
float4 E(float2 u) { float2 p = Ce(u); float r = length(p), t = frac(T / 1.5), R = t * 1.25, d = r - R, e = exp(-d * d * 260) * (1 - t); float2 n = p / max(r, .001); float w = d * 14 * e * .11 * f; float4 k = P(De(p - n * w)); k.r = P(De(p - n * w * 1.35)).r; k.b = P(De(p - n * w * .65)).b; k.rgb += e * .12 * f * k.a; return k; }

//# semfim | Zoom sem fim | .6
float4 E(float2 u)
{ // a imagem dentro dela mesma, para sempre
    float2 p = (u - .5) * 2; float b = lerp(4, 1.9, f), s = frac(T * .42), m = max(abs(p.x), abs(p.y)); float n = floor(log2(1 / max(m, 1e-4)) / log2(b) + s); /* escrito com -log(m), o compilador do Windows trocava o sinal */ float z = pow(b, n - s); float2 q = p * z; float4 a = P(q * .5 + .5); float i = max(abs(q.x), abs(q.y)); a.rgb *= 1 - .45 * smoothstep(1 / b * 1.25, 1 / b, i) * step(1 / b, i); return a;
}

//# pulinho | Quadro pulando | .6
float4 E(float2 u) { float k = floor(T * 12), j = step(.72, H(float2(k, 1))), z = floor(T / 1.7), t = frac(T / 1.7) * 1.7; float y = (H(float2(k, 2)) - .5) * .05 * j * f; float r = step(t, .28) * step(.35, H(float2(z, 8))) * pow(1 - t / .28, 2) * f; float2 q = float2(u.x + (H(float2(k, 4)) - .5) * .006 * f, frac(u.y + y + r)); float4 o = P(q); float l = min(q.y, 1 - q.y); o.rgb *= lerp(1, smoothstep(0, .012, l), step(.001, r + abs(y))); return o; }

//= Câmera:
//# camgira | Câmera girando | .6
float4 E(float2 u) { float2 p = Ce(u) / (1 + .12 * f); float a = T * lerp(.25, 2.2, f), g = H(u * tam); float4 s = 0; [loop] for (int i = 0; i < 10; i++) s += M(De(Gira(p, a + ((i + g) / 10 - .5) * .05 * f))); return s / 10; }

//# giroritmo | Giro no ritmo | .7 | @.93
float4 E(float2 u) { float g = H(u * tam); float4 s = 0; [loop] for (int i = 0; i < 18; i++) { float t = T + ((i + g) / 18 - .5) * .035, k = floor(t), x = frac(t), e = x < .5 ? 0 : (x - .5) * 2; e = e * e * e * (e * (e * 6 - 15) + 10); s += M(De(Gira(Ce(u), (gmod2(k) < .5 ? 1 : -1) * e * 2 * PI) / (1 + .45 * f * sin(PI * e)))); } return s / 18; }

//# giratranco | Tranco de giro | .7 | @1.06
float4 E(float2 u) { float g = H(u * tam); float4 s = 0; [loop] for (int i = 0; i < 12; i++) { float t = T + (i + g) / 12 * .03, k = floor(t * 2), x = frac(t * 2) / 2, e = exp(-x * 9) * cos(x * 26); s += M(De(Gira(Ce(u), (gmod2(k) < .5 ? 1 : -1) * .30 * f * e) / (1 + .20 * f * exp(-x * 8)))); } return s / 12; }

//# balanco3d | Balanço 3D | .6
float4 E(float2 u) { float2 d = float2(sin(T * 1.35), .7 * sin(T * 1.75 + 1)) * .42 * f; return M(De(Per(Ce(u), d) * (1 - .10 * f) + d * .10)); }

//# orbita3d | Órbita lenta | .6
float4 E(float2 u) { float a = T * 1.1; float2 d = float2(cos(a), sin(a)) * .38 * f; return M(De(Per(Gira(Ce(u), d.x * .10), d) / (1 + .14 * f) - d * .09)); }

//# drone | Drone | .6
float4 E(float2 u) { float2 p = Gira(Ce(u), sin(T * .55) * .06 * f + (Ru(float2(T * 1.3, 4)) - .5) * .02 * f); p = Per(p, float2(sin(T * .55) * .16, -.34) * f) / (1 + (.20 + .07 * sin(T * .4)) * f); return M(De(p + float2(sin(T * .38) * .07, sin(T * .6) * .035) * f)); }

//# ombro | Câmera no ombro | .6
float4 E(float2 u) { float2 d = float2(Ru(float2(T * 1.4, 2)) - .5 + (Ru(float2(T * 5, 6)) - .5) * .22, Ru(float2(T * 1.6, 12)) - .5 + (Ru(float2(T * 6, 17)) - .5) * .25 + .12 * sin(T * 1.9)) * .085 * f; return M(De(Gira(Ce(u), (Ru(float2(T * 1.1, 23)) - .5) * .075 * f) / (1 + .10 * f) + d)); }

//# correndo | Correndo | .6
float4 E(float2 u) { float g = H(u * tam); float4 s = 0; [loop] for (int i = 0; i < 10; i++) { float t = (T + (i + g) / 10 * .022) * 8.6, b = abs(sin(t)); float2 d = float2(sin(t) * .035, (b * b - .5) * .075) + (float2(Ru(float2(t * .8, 1)), Ru(float2(t * .8, 7))) - .5) * .03; s += M(De(Gira(Ce(u), sin(t) * .035 * f) / (1 + .16 * f) + d * f)); } return s / 10; }

//# veiculo | Dentro do carro | .6
float4 E(float2 u) { float g = H(u * tam), h = pow(Ru(float2(T * 1.7, 40)), 4) * 1.6; float4 s = 0; [loop] for (int i = 0; i < 8; i++) { float t = T + (i + g) / 8 * .02; float2 d = float2((Ru(float2(t * 24, 3)) - .5) * .009, (Ru(float2(t * 28, 5)) - .5) * (.014 + .05 * h) + (Ru(float2(t * 2.4, 8)) - .5) * .05); s += M(De(Gira(Ce(u), (Ru(float2(t * 1.6, 13)) - .5) * .045 * f) / (1 + .08 * f) + d * f)); } return s / 8; }

//# explosao | Explosão | .8 | d @.13
float4 E(float2 u) { float e = exp(-T * 3.4) * f, g = H(u * tam); float4 s = 0; float3 w = 0; [loop] for (int i = 0; i < 16; i++) { float x = (i + g) / 16, t = T + x * .03; float2 d = float2(sin(t * 63) + .5 * sin(t * 97), cos(t * 55) + .5 * sin(t * 81)) * .045 * e; float3 k = max(0, float3(1.5 - 2 * x, 1, 2 * x - .5)); float4 c = M(De(Gira(Ce(u), sin(t * 41) * .05 * e) / (1 + e * (.12 + .20 * x)) + d)); s += float4(c.rgb * k, c.a); w += k; } s.rgb /= w; s.a /= 16; s.rgb += s.a * .55 * exp(-T * 14) * f; return s; }

//# zoomfoco | Zoom de ênfase | .6 | d @1.1
float4 E(float2 u) { float g = H(u * tam); float4 s = 0; [loop] for (int i = 0; i < 10; i++) { float t = T + (i + g) / 10 * .025, a = saturate(t / .38), b = saturate((dur - t) / .30); a = 1 - pow(1 - a, 4) * cos(a * 5); b = b * b * (3 - 2 * b); s += M(De(Ce(u) / (1 + .75 * f * a * b))); } return s / 10; }

//# aproxima | Aproximação lenta | .5 | d @2.6
float4 E(float2 u) { return P(lerp(u, .5, 1 - 1 / (1 + .6 * f * saturate(T / max(dur, .1))))); }

//# afasta | Recuo lento | .5 | d @.3
float4 E(float2 u) { return P(lerp(u, .5, 1 - 1 / (1 + .6 * f * (1 - saturate(T / max(dur, .1)))))); }

//# trilho | Trilho lateral | .5 | d @2.6
float4 E(float2 u) { float k = .22 * f, x = saturate(T / max(dur, .1)) * 2 - 1; return P((u - .5) * (1 - k) + .5 + float2(x * k * .5, 0)); }

//# vertigem | Vertigem | .7 | d @1.6
float4 E(float2 u) { float k = .5 - .5 * cos(2 * PI * saturate(T / max(dur, .1))); float2 p = Ce(u); return M(De(p * (1 + 1.3 * f * k * dot(p, p)) / (1 + .35 * f * k))); }

//# holandes | Ângulo inclinado | .6 | d @1.1
float4 E(float2 u) { float k = saturate(T / .7), z = saturate((dur - T) / .5); k = 1 - pow(1 - k, 4); z = z * z * (3 - 2 * z); k *= z; return M(De(Gira(Ce(u), .42 * f * k) / (1 + .34 * f * k))); }

//# multicam | Cortes de câmera | .7 | @1.6
float4 E(float2 u) { float k = floor(T / .9), x = frac(T / .9), h = H(float2(k, 4)), n = fmod(k, 4); float2 c = n < 1 ? float2(0, 0) : n < 2 ? float2(-.17, -.04) : n < 3 ? float2(.18, .03) : float2(0, -.10); float z = n < 1 ? 1.03 : n < 2 ? 1.75 : n < 3 ? 1.5 : 2.2, a = n < 1 ? 0 : (h - .5) * .16; z = lerp(1, z + x * .05, f); return M(De(Gira(Ce(u), a * f) / z + c * f * (1 - 1 / z) * 2)); }

//# buscafoco | Foco automático | .7 | b @.15
float4 E(float2 u) { float t = fmod(T, 2.8), k = exp(-t * 2.2) * abs(cos(t * 5.2)) * smoothstep(0, .12, t) * f * 1.25; k = saturate(k); float2 q = lerp(u, .5, .05 * k); float g = H(u * tam) * 6.283; float4 s = 0; [loop] for (int i = 0; i < 16; i++) { float r = sqrt((i + .5) / 16) * .020 * k, a = i * 2.399963 + g; s += P(q + r * float2(cos(a) / asp, sin(a))); } return lerp(s / 16, B(q), k * k * .8); }

//# exposicao | Exposição automática | .7 | @.2
float4 E(float2 u) { float4 k = P(u); float t = fmod(T, 3.2), e = exp(-t * 1.9) * cos(t * 2.6) * f; k.rgb *= exp2(e * 2.1); float3 c = k.rgb; k.rgb = lerp(c, 1 - exp(-c * 1.25), saturate(e)); return k; }

//# gelatina | Obturador rolante | .6
float4 E(float2 u) { float t = T + u.y * .085; float2 d = float2(sin(t * 21) * .030 + sin(t * 34) * .012, sin(t * 27) * .010) * f; return M(lerp(u, .5, .06 * f) + d); }

//# cameraacao | Câmera de ação | .6
float4 E(float2 u) { float2 p = Ce(u); float r = dot(p, p); float2 d = float2(Ru(float2(T * 5, 3)) - .5, Ru(float2(T * 6, 9)) - .5) * .022 * f; p = Gira(p, (Ru(float2(T * 3, 15)) - .5) * .04 * f) * (1 + .75 * f * r) / (1 + .42 * f); float2 q = De(p) + d; float4 k = M(q); float3 v = (M(q + float2(px.x, 0) * 1.5).rgb + M(q - float2(px.x, 0) * 1.5).rgb + M(q + float2(0, px.y) * 1.5).rgb + M(q - float2(0, px.y) * 1.5).rgb) / 4; k.rgb = Sa(k.rgb + (k.rgb - v) * .8 * f, 1 + .25 * f) * (1 - .30 * f * smoothstep(.3, 1.1, r)); return k; }

//# olhomagico | Olho mágico | .8
float4 E(float2 u) { float2 p = Ce(u); float R = lerp(1.05, .47, f), r = length(p) / R; float4 k = P(De(p * lerp(1, .62 + .95 * r * r, f))); float m = saturate((1 - r) * R * tam.y * .12); k.rgb *= m * (1 - .55 * pow(saturate(r), 5)); k.rgb += float3(.10, .09, .08) * exp(-abs(r - 1.03) * 60) * k.a * f; return k; }

//= Lente e foco: focus tilt blur
//# bokeh | Bokeh | .6
float4 E(float2 u)
{ // cada ponto claro vira um disco, como numa lente aberta
    float3 s = 0; float w = 0, a = P(u).a; float R = .030 * f, g = H(u * tam) * 2.4; [loop] for (int i = 0; i < 64; i++) { float r = sqrt((i + .5) / 64), t = i * 2.39996 + g * .12; float3 q = P(u + float2(cos(t) / asp, sin(t)) * r * R).rgb; float k = 1 + 14 * pow(saturate(max(q.r, max(q.g, q.b))), 7); s += q * k; w += k; } return float4(s / w, a);
}

//# prisma | Prisma | .6
float4 E(float2 u) { float2 p = Ce(u); float m = smoothstep(.10, .52, length(p)) * f; float4 k = P(u); float3 s = 0; [loop] for (int i = 0; i < 5; i++) { float a = i * 1.2566 + .4 + T * .12; float2 d = float2(cos(a) / asp, sin(a)) * .16; s += float3(P(u + d * 1.08).r, P(u + d).g, P(u + d * .92).b); } s /= 5; k.rgb = lerp(k.rgb, max(k.rgb * .55, s * 1.12), m); return k; }

//# antigalente | Lente antiga | .6
float4 E(float2 u) { float2 p = Ce(u); float r = length(p), z = smoothstep(.18, .8, r) * f, g = H(u * tam); float3 s = 0; float w = 0; [loop] for (int i = 0; i < 22; i++) { float t = ((i + g) / 22 - .5); float3 q = P(De(Gira(p, t * .30 * z) * (1 + (H(float2(i, 3)) - .5) * .05 * z))).rgb; float k = 1 + 5 * pow(L(q), 5); s += q * k; w += k; } s /= w; return float4(s * lerp(1, smoothstep(1.15, .25, r), .75 * f), P(u).a); }

//# barata | Lente barata | .6
float4 E(float2 u) { float2 p = Ce(u); float r2 = dot(p, p); p *= 1 + (r2 - .35) * .28 * f; float3 s = 0, w = 0; [loop] for (int i = 0; i < 9; i++) { float t = i / 8.0; float3 k = saturate(float3(1 - abs(t - .0) * 2.2, 1 - abs(t - .5) * 2.2, 1 - abs(t - 1) * 2.2)); s += P(De(p * (1 + (t - .5) * .055 * f * r2 * 4))).rgb * k; w += k; } s /= w; return float4(s * lerp(1, smoothstep(1.0, .12, r2), .55 * f), P(u).a); }

//# dupla | Visão dupla | .6
float4 E(float2 u) { float2 d = float2(cos(T * 1.3), sin(T * 1.7) * .5) * .035 * f; float4 a = M(u + d), b = M(u - d), k = lerp(a, b, .5); float4 s = 0; [loop] for (int i = 0; i < 6; i++) s += M(u + d * (i / 2.5 - 1)); return lerp(k, s / 6, .45); }

//# molhado | Vidro molhado | .7 | b
float2 Gotas(float2 p, float t, out float m)
{ // gotas que escorrem devagar; devolve para onde cada uma dobra a luz
    float2 g = float2(6, 1.6), i = floor(p * g); float h = H(i.xx + 3); float2 q = p * g + float2(0, -t * .35 - h * 7); i = floor(q); float2 z = frac(q) - .5; float r = H(i), x = (r - .5) * .7, y = sin(t * .9 + r * 6.28 + sin(t * .9 + r * 6.28) * .6) * .38; float2 d = (z - float2(x, y)) / g * 6; float a = smoothstep(.155, .02, length(d * float2(1, .86)));
    float tr = smoothstep(.075, .02, abs(z.x - x)) * smoothstep(y - .02, y + .06, z.y) * smoothstep(.5, y, z.y); float2 e = float2(d.x, frac(z.y * 9) - .5) * float2(1, .12); float pin = smoothstep(.055, .01, length(float2(d.x, (frac(z.y * 9) - .5) * .11))) * tr; m = saturate(a + pin + tr * .35); return d * a + e * pin;
}
float4 E(float2 u)
{
    float2 p = u * float2(asp, 1); float m1, m2; float2 n = Gotas(p, T, m1) + Gotas(p * 1.75 + 3.7, T * 1.2, m2); float s = 0; float2 n3 = 0; [unroll] for (int j = 0; j < 2; j++) { float2 q = p * (26 + j * 17), i = floor(q), z = frac(q) - .5, h = H2(i + j * 71); float2 d = z - (h - .5) * .6; float a = smoothstep(.30 * h.x, 0, length(d)) * step(.45, H(i + 9)) * smoothstep(0, .3, frac(H(i + 5) + T * .06)); n3 += d * a; s = max(s, a); }
    float m = saturate(max(max(m1, m2), s)); float4 k = P(u - (n * 1.3 + n3 * .5) * f), b = B(u); float3 o = lerp(lerp(P(u).rgb, b.rgb * .96 + .02, saturate(f * 1.35)), k.rgb * 1.08, smoothstep(.12, .5, m)); o += smoothstep(.5, .9, m) * saturate(-(n.y + n3.y) * 5) * .25 * f; return float4(o, k.a);
}

//# fosco | Vidro fosco | .6
float4 E(float2 u) { float2 g = floor(u * tam / max(1, tam.y / 540)); float4 s = 0; [loop] for (int i = 0; i < 14; i++) { float2 h = H2(g + i * 17.3) - .5; s += P(u + h * float2(1 / asp, 1) * .075 * f); } s /= 14; s.rgb = lerp(s.rgb, s.a, .05 * f); return s; }

//# fundo | Debaixo d'água | .65
float Cau(float2 p, float t) { float2 q = p; float k = 1; [unroll] for (int i = 1; i < 5; i++) { float a = t * (1 - 3.0 / (i + 2)); q = p + float2(cos(a - q.x) + sin(a + q.y), sin(a - q.y) + cos(a + q.x)); k += 1 / length(float2(p.x / (sin(q.x + a) / .005), p.y / (cos(q.y + a) / .005))); } return pow(abs(1.17 - pow(k / 5, 1.4)), 8); }
float4 E(float2 u) { float2 p = u * float2(asp, 1); float2 w = float2(Ru(p * 5 + T * .7), Ru(p * 5 + 40 - T * .6)) - .5; float4 k = M(u + w * .045 * f); float ca = saturate(Cau(fmod(p * 7.5, 6.283) - 250, T * .55 + 23)); float3 q = Sa(k.rgb, .82) * float3(.42, .93, 1.05) + float3(0, .06, .12) * k.a; q += ca * float3(.5, .85, .8) * .40 * (1.1 - u.y) * k.a; q *= lerp(1.1, .62, u.y); return float4(lerp(k.rgb, q, saturate(f * 1.4)), k.a); }

//# arquente | Ar quente | .6
float4 E(float2 u) { float q = lerp(.35, 1, smoothstep(.15, 1, u.y)); float2 p = u * float2(asp, 1) * float2(9, 5); float a = Ru(p + float2(0, T * 2.6)) - .5, b = Ru(p * 2.3 + float2(9, T * 4.1)) - .5; float2 d = float2(a + b * .5, (a - b) * .4) * .042 * f * q; float4 k = M(u + d); k.r = M(u + d * 1.15).r; return k; }

//# vaivem | Foco vai e vem | .7 | b @1.5
float4 E(float2 u) { float s = smoothstep(.15, .85, .5 - .5 * cos(T * 1.9)) * f; float4 a = P(lerp(u, .5, .02 * s)), b = B(lerp(u, .5, .03 * s)); return lerp(a, b, s); }

//# lupa | Lupa | .6
float4 E(float2 u) { float2 m = float2(sin(T * .7) * .22 * asp / 1.78, cos(T * .9) * .10), p = Ce(u) - m; float R = .27, r = length(p); float4 k = P(u); if (r < R) { float z = lerp(1, .42, f) * (.86 + .34 * pow(r / R, 4)); k = P(De(p * z + m)); k.rgb = Te(k.rgb, .22 * smoothstep(.12, 0, length(p - float2(-.10, -.12)))); } float an = smoothstep(.012, .008, abs(r - R)); k.rgb = lerp(k.rgb * (1 - .45 * smoothstep(R + .06, R, r) * step(R, r)), lerp(.55, .95, saturate(.5 - p.y * 2)) * k.a, an); return k; }

//# bolavidro | Bola de vidro | .75 | b
float4 E(float2 u) { float2 p = Ce(u) - float2(0, .02 * sin(T * 1.4)); float R = lerp(.18, .46, f), r = length(p) / R; float3 k = B(u).rgb * .82; if (r < 1) { float z = sqrt(1 - r * r); float2 q = -p / R * (.55 + .45 * (1 - z)) ; float3 g = P(q * float2(min(1, 1 / asp) , 1) * .92 + .5).rgb; float fr = pow(1 - z, 3); g = g * (1 - .55 * fr) + fr * .35; g += .7 * smoothstep(.16, .02, length(p / R - float2(-.38, -.45))); k = lerp(k, g, smoothstep(1, 1 - 3 / (R * tam.y), r)); } else k *= 1 - .5 * smoothstep(1.35, 1, r) * smoothstep(-.6, 1, p.y / R); return float4(k, P(u).a); }

//= Luz: halo mist anam leak rays glow flash
//# sonho | Sonho | .6 | b
float4 E(float2 u) { float4 k = P(u), b = B(u); float3 o = Te(k.rgb * .92, b.rgb * b.rgb * .95 + b.rgb * .18); o = Sa(o, 1.14) * float3(1.04, 1, .99); return float4(lerp(k.rgb, o, f), k.a); }

//# estrelas | Brilho de estrela | .7
float4 E(float2 u)
{ // cada ponto de luz ganha quatro riscos, como num filtro de estrela
    float4 k = P(u); float3 s = 0; float g = H(u * tam); [loop] for (int d = 0; d < 4; d++) { float a = .55 + d * 1.5708; float2 v = float2(cos(a) / asp, sin(a)); [loop] for (int i = 1; i < 18; i++) { float t = (i + g - .5) / 18; float3 q = P(u + v * t * .13).rgb; float l = smoothstep(.74, .96, max(q.r, max(q.g, q.b))); s += q * l * pow(1 - t, 3); } } s *= .42 * f * (.85 + .15 * sin(T * 5)); k.rgb = Te(k.rgb, s); return k;
}

//# sol | Reflexo do sol | .7
float4 E(float2 u)
{
    float4 k = P(u); float2 p = Ce(u), s = float2(asp * (.34 + .05 * sin(T * .4)), -.36 + .03 * cos(T * .5)), d = p - s; float r = length(d), a = atan2(d.y, d.x); float3 o = float3(1, .86, .62) * (.020 / (r * r + .016)) * .55; o += float3(1, .78, .5) * pow(saturate(1 - r * .9), 3) * .55; o += float3(1, .9, .7) * pow(abs(sin(a * 5 + .4)), 40) * .35 / (1 + r * 9);
    [loop] for (int i = 1; i < 7; i++) { float z = -.28 * i + .12 * sin(i * 7.0); float2 c0 = s * (z); float R = .028 + .032 * frac(i * .618 * 3), q = length(p - c0); float3 cor = .5 + .5 * cos(6.283 * (i * .17 + float3(0, .33, .67))); o += lerp(cor, float3(1, .8, .5), .45) * (smoothstep(R, R * .86, q) * .06 + smoothstep(.006, 0, abs(q - R)) * .05); } float h = length(d) - .46; o += (.5 + .5 * cos(6.283 * (h * 7 + float3(0, .33, .67)))) * exp(-h * h * 900) * .09; k.rgb = Te(k.rgb, o * f); return k;
}

//# persiana | Persiana | .7
float4 E(float2 u) { float4 k = P(u); float2 p = Gira(Ce(u), -.32 + .02 * sin(T * .3)); float y = p.y * 11 + T * .05, v = smoothstep(.10, .30, abs(frac(y) - .5) * 1.0) ; v = 1 - v; float cx = smoothstep(-.62 * asp, -.30 * asp, p.x) * smoothstep(.70 * asp, .25 * asp, p.x); float corda = 1 - .6 * smoothstep(.012, .004, abs(p.x - .1)); float l = v * cx * corda; k.rgb = lerp(k.rgb, k.rgb * lerp(float3(.36, .40, .52), float3(1.32, 1.12, .84), l) + float3(.09, .055, .015) * l * k.a, f); return k; }

//# janela | Luz da janela | .7
float4 E(float2 u) { float4 k = P(u); float2 p = Ce(u); p = float2(p.x + p.y * .42 + .06 * sin(T * .25), p.y - p.x * .10); float2 q = p / float2(.36, .40); float s = .05; float2 z = abs(q); float l = smoothstep(1 + s, 1 - s, z.x) * smoothstep(1 + s, 1 - s, z.y) * smoothstep(.03, .09, z.x) * smoothstep(.03, .085, abs(abs(q.y) - .02)); l *= .92 + .08 * Ru(p * 6 + T * .4); k.rgb = lerp(k.rgb, k.rgb * lerp(float3(.40, .43, .55), float3(1.36, 1.14, .82), l) + float3(.10, .06, .015) * l * k.a, f); return k; }

//# folhagem | Sombra de folhas | .7
float4 E(float2 u) { float4 k = P(u); float2 p = Ce(u) * 3.2 + float2(T * .05, 0); p += .16 * float2(sin(T * .9 + p.y * 2), cos(T * .7 + p.x * 2)); float a = Fu(p * 1.5), b = Fu(p * 2.6 + 9 + .10 * sin(T * 1.2)); float l = smoothstep(.40, .58, a * .55 + b * .5); k.rgb = lerp(k.rgb, k.rgb * lerp(float3(.42, .48, .55), float3(1.28, 1.14, .88), l) + float3(.07, .05, .01) * l * k.a, f); return k; }

//# poeira | Poeira na luz | .7
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float3 o = 0; [loop] for (int j = 0; j < 5; j++) { float e = 3.5 + j * 2.6; float2 q = p * e + float2(T * (.10 + .03 * j) + sin(T * .3 + j) * .3, -T * .07 * (j + 1) + cos(T * .25 + j * 2) * .3), i = floor(q), z = frac(q) - .5, h = H2(i + j * 37); float r = lerp(.035, .11, h.x) * (j < 2 ? 1.5 : .8), d = length(z - (h - .5) * .7); float br = .5 + .5 * sin(T * (1 + h.y * 2) + h.x * 40); o += float3(1, .90, .72) * smoothstep(r, r * .35, d) * br * step(.42, H(i + 5 + j)) * (j < 2 ? .20 : .55); } float fx = smoothstep(1.1, .1, length(u - float2(.85, .05))); k.rgb = Te(k.rgb, (o * (.45 + fx) + float3(1, .85, .6) * fx * fx * .20) * f); return k; }

//# aofundo | Luzes ao fundo | .7
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float3 o = 0; [loop] for (int j = 0; j < 14; j++) { float2 h = H2(float2(j, 3)); float2 q = float2(frac(h.x + T * .012 * (j % 3 - 1)) * 1.2 - .1, h.y + .02 * sin(T * .5 + j)); q.x *= asp; float R = lerp(.05, .13, H(float2(j, 8))), d = length(p - q); float3 cor = lerp(float3(1, .58, .22), lerp(float3(1, .30, .38), float3(.42, .66, 1), step(.5, H(float2(j, 12)))), step(.45, H(float2(j, 11)))); float a = smoothstep(R, R * .93, d) * (.42 + .5 * pow(saturate(d / R), 5)); o += cor * a * (.6 + .4 * sin(T * .8 + j * 2)) * smoothstep(.06, .42, length(Ce(q / float2(asp, 1)) )); } k.rgb = Te(k.rgb, o * .62 * f); return k; }

//# arcoiris | Arco-íris | .7
float4 E(float2 u) { float4 k = P(u); float2 p = Gira(Ce(u), .62 + .05 * sin(T * .35)); float3 o = 0; [unroll] for (int j = 0; j < 2; j++) { float x = (p.x - (j == 0 ? .16 : -.44) - .03 * sin(T * .5 + p.y * 2)) / (j == 0 ? .15 : .06); float3 e = saturate(1 - abs(x - float3(-.45, 0, .45)) * 1.45); o += e * e * (3 - 2 * e) * (j == 0 ? .62 : .42) * smoothstep(.9, .1, abs(p.y + .1)); } k.rgb = Te(k.rgb, o * f * (.55 + .45 * L(k.rgb))); return k; }

//# duasluzes | Duas luzes | .65
float4 E(float2 u) { float4 k = P(u); float l = L(k.rgb), x = saturate(u.x + .12 * sin(T * .8) + (u.y - .5) * .25); float3 a = float3(.06, .62, 1), b = float3(1, .10, .52); float3 t = lerp(a, b, smoothstep(.22, .78, x)); float w = lerp(.55, 1, abs(x - .5) * 2); float3 o = k.rgb * .50 + t * (l * 1.05 + .05) * k.a * w; o = Te(o, t * l * l * .4); return float4(lerp(k.rgb, o, f), k.a); }

//# balada | Balada | .65
float4 E(float2 u) { float4 k = P(u); float2 p = Ce(u); float3 o = 0; [loop] for (int j = 0; j < 4; j++) { float a = sin(T * (.7 + .17 * j) + j * 1.9) * .75; float2 b = float2((j - 1.5) * .42 * asp / 1.78, -.62), d = p - b; float an = atan2(d.x, d.y) - a, w = exp(-an * an * 60) * smoothstep(0, .2, d.y) * (1.25 - d.y * .5); float3 cor = .5 + .5 * cos(6.283 * (j * .26 + T * .08 + float3(0, .33, .67))); o += cor * w; } float bt = .75 + .25 * exp(-frac(T * 2) * 4); k.rgb = lerp(k.rgb, Te(k.rgb * float3(.52, .48, .66), o * .72 * bt), f); return k; }

//# sirene | Sirene | .65
float4 E(float2 u) { float4 k = P(u); float s = sin(T * 5.2), a = saturate(s * 2.5), b = saturate(-s * 2.5); float3 o = float3(1, .06, .05) * a * pow(1 - u.x, 1.6) + float3(.05, .16, 1) * b * pow(u.x, 1.6); k.rgb = lerp(k.rgb, Te(k.rgb * .72 + k.rgb * o * 1.2, o * .55), f); return k; }

//# holofote | Holofote | .75
float4 E(float2 u) { float4 k = P(u); float2 p = Ce(u) - float2(sin(T * .8) * .26 * asp / 1.78, cos(T * 1.1) * .10); float r = length(p), l = smoothstep(.36, .27, r); k.rgb *= lerp(1, lerp(.13, 1.18, l) * lerp(float3(.8, .88, 1.15), float3(1.04, 1, .93), l), f); return k; }

//# relampago | Relâmpago | .7 | @.55
float4 E(float2 u) { float4 k = P(u); float z = floor(T / 2.6), t = frac(T / 2.6) * 2.6 - .5 * H(float2(z, 1)); float e = (step(0, t) * exp(-t * 9) + step(.22, t) * exp(-(t - .22) * 5) * .85) * step(0, t); float3 b = Sa(k.rgb, .55) * float3(.36, .44, .68); float3 o = b + (k.rgb * float3(1.1, 1.35, 1.9) + float3(.10, .14, .24) * k.a) * e * 1.25; return float4(lerp(k.rgb, o, f), k.a); }

//# vela | Luz de vela | .7
float4 E(float2 u) { float4 k = P(u); float b = .82 + .24 * (Ru(float2(T * 5, 1)) - .5) + .16 * (Ru(float2(T * 11, 5)) - .5); float r = length(Ce(u) - float2(0, .16)); float l = smoothstep(.95, .05, r) * b; float3 o = Sa(k.rgb, .86) * lerp(float3(.20, .13, .13), float3(1.45, 1.02, .60), l) + float3(.10, .04, 0) * l * k.a; return float4(lerp(k.rgb, o, f), k.a); }

//= Filme e câmera: film grain night
//# super8 | Super 8 | .75
float4 E(float2 u)
{
    float q = floor(T * 16); float2 j = (H2(float2(q, 2)) - .5) * float2(.006, .014) * f; float3 k = P(u + j).rgb; float l = L(k); k = lerp(k, lerp(k * float3(1.12, .98, .74) + float3(.07, .035, .02), l * float3(1.12, .95, .70), .25), f); k = lerp(k, k * k * (3 - 2 * k), .35 * f); float g = H(floor(u * tam / max(1, tam.y / 420)) + q * 13) - .5; k += g * .12 * f * (1 - .5 * l); k *= 1 + (H(float2(q, 9)) - .5) * .13 * f;
    [loop] for (int i = 0; i < 4; i++) { float2 p = H2(float2(q, i * 5)), d = (u - p) * float2(asp, 1); k = lerp(k, .06, smoothstep(.006, .002, length(d * float2(1, .4 + H(float2(q, i)) * 2))) * step(.6, H(float2(q, i + 30))) * f); } k += float3(1, .35, .08) * smoothstep(.22, 0, u.x + .05 * sin(T * 3)) * .35 * f * saturate(sin(T * .9) + .3);
    float2 p2 = Ce(u); float m = Caixa(p2, float2(asp * .5 - .035 * f, .5 - .03 * f), .075); k *= lerp(1, smoothstep(.006, -.006, m), saturate(f * 3)); k *= lerp(1, smoothstep(1.05, .25, length(p2)), .45 * f); return float4(k, P(u).a);
}

//# dezesseis | Filme 16 mm | .7 | b
float4 E(float2 u) { float q = floor(T * 24); float2 j = (H2(float2(q, 2)) - .5) * float2(.0014, .0028) * f; float4 k = P(u + j); float3 b = B(u).rgb; float3 o = Te(k.rgb, float3(1, .30, .10) * smoothstep(.55, 1, L(b)) * .20 * f); float l = L(o); o = lerp(o, o * o * (3 - 2 * o), .30 * f) * lerp(1, float3(1.03, 1, .95), f); float2 z = u * tam / max(1, tam.y / 760); float g = (Ru(z * .8 + q * 31.7) + Ru(z * 1.7 + q * 17.1) * .7) / 1.7 - .5; o += g * .20 * f * (1 - abs(l - .42)) ; o = lerp(o, o * .95 + .022, f); return float4(o, k.a); }

//# mudo | Cinema mudo | .9
float4 E(float2 u) { float q = floor(T * 14); float2 j = (H2(float2(q, 2)) - .5) * float2(.005, .012) * f; float4 k = P(u + j); float l = saturate(k.r * .25 + k.g * .75); l = l * l * (3 - 2 * l) * (1 + (H(float2(q, 7)) - .5) * .24 * f); l += (H(floor(u * tam / max(1, tam.y / 480)) + q) - .5) * .13 * f; [unroll] for (int i = 0; i < 2; i++) { float x = H(float2(floor(q / 5), i * 3 + 1)); l += smoothstep(.0014, 0, abs(u.x - x)) * .30 * step(.4, H(float2(floor(q / 4), i))) * f; } float r = length(Ce(u) * float2(min(1, 1.5 / asp), 1)); float3 o = l * float3(1.02, .985, .90) * lerp(1, smoothstep(.74, .42, r), f); return float4(lerp(k.rgb, o, saturate(f * 1.5)), k.a); }

//# rec | Filmadora | 1
float4 E(float2 u)
{
    float4 k = P(u); k.rgb = lerp(k.rgb, Sa(k.rgb, .88) * .96 + .015, f); float2 p = u * float2(asp, 1); float m = .055, v = 0; float2 e = float2(min(p.x, asp - p.x), min(u.y, 1 - u.y)); float w = .0035; float2 d = e - m; v = max(step(0, d.x) * step(d.x, .075) * step(abs(d.y), w * .6), step(0, d.y) * step(d.y, .075) * step(abs(d.x), w * .6)); float s = .0075; float2 r = (p - float2(m + .072, m + .032)) / s; float t = 0; [unroll] for (int i = 0; i < 3; i++) t = max(t, Num(11 + i, r - float2(i * 4, 0))); v = max(v, t);
    float2 z = (p - float2(asp - m - .034 - 31 * s * .8, 1 - m - .032 - 5 * s * .8)) / (s * .8); v = max(v, Relogio(z, T)); float2 b = p - float2(asp - m - .075, m + .050); v = max(v, step(abs(Caixa(b, float2(.034, .017), .004)), .0014)); v = max(v, step(Caixa(b - float2(.038, 0), float2(.003, .008), .001), 0)); [unroll] for (int j = 0; j < 3; j++) v = max(v, step(Caixa(b - float2(-.021 + j * .018, 0), float2(.0065, .0115), .001), 0)); v = max(v, max(step(abs(p.x - asp * .5), .018) * step(abs(u.y - .5), .0012), step(abs(p.x - asp * .5), .0012) * step(abs(u.y - .5), .018)) * .8);
    k.rgb = lerp(k.rgb, k.a, v * .95 * f); float dot0 = Li(length(p - float2(m + .046, m + .051)) - .0145) * step(.5, frac(T * .8 + .4)); k.rgb = lerp(k.rgb, float3(1, .13, .10) * k.a, dot0 * f); return k;
}

//# seguranca | Câmera de segurança | .8
float4 E(float2 u)
{
    float2 p = (u - .5) * 2; p *= 1 + dot(p, p) * .045 * f; float2 q = p * .5 + .5; float2 g = max(2, tam.y / 300); float2 z = (floor(q * tam / g) + .5) * g / tam; float h = step(.985, H(float2(floor(q.y * 90), floor(T * 9)))) * .02 * f; float3 k = P(lerp(q, z, f) + float2(h, 0)).rgb; float l = L(k); k = lerp(k, l * float3(.80, .98, .86) * 1.10 + float3(.03, .05, .04), f); k += (H(floor(q * tam / g) + floor(T * 15)) - .5) * .13 * f; k *= 1 - .20 * f * (.5 + .5 * sin(q.y * 620)); k *= 1 + .07 * f * smoothstep(.10, 0, abs(frac(q.y - T * .14) - .5)); k *= lerp(1, smoothstep(2.3, .6, dot(p, p)), f);
    float2 s = float2(q.x * asp, q.y); float a = Relogio((s - float2(.06, .06)) / .0072, T + 72555); a = max(a, step(length(s - float2(asp - .07, .075)), .010) * step(.5, frac(T))); k = lerp(k, .93, a * .9 * f); float o = step(max(abs(p.x), abs(p.y)), 1); return float4(k * lerp(1, o, f), P(u).a);
}

//# digital | Câmera digital 2003 | .7 | b
float4 E(float2 u) { float4 k = P(u); float2 g = max(1, tam.y / 480); float3 a = P(u + float2(px.x * g.x, 0)).rgb + P(u - float2(px.x * g.x, 0)).rgb + P(u + float2(0, px.y * g.y)).rgb + P(u - float2(0, px.y * g.y)).rgb; float3 o = k.rgb + (k.rgb - a * .25) * 1.5 * f; float3 b = B(u).rgb; o = Te(o, max(0, b - .52) * float3(.85, 1, 1.25) * 1.1 * f); float l = L(o); o = lerp(o, (o - .5) * 1.18 + .54, f) * lerp(1, float3(.97, 1.01, 1.07), f); float2 z = floor(u * tam / (g * 1.6)) + floor(T * 24) * 7; o += (float3(H(z), H(z + 50), H(z + 90)) - .5) * .13 * f * (1.15 - l); return float4(o, k.a); }

//# instantanea | Foto instantânea | .8
float4 E(float2 u)
{
    float2 p = Ce(u); float W = min(asp, 1), s = .74 * W; float a = -.035 * f + .006 * sin(T * .8); float2 q = Gira(p, a); float2 m = float2(s * .5, s * .5 * 1.18), c0 = q - float2(0, 0); float d = Caixa(c0, m, .008); float2 r = c0 + float2(0, s * .055); float in0 = Caixa(r, float2(s * .44, s * .44), .004); float2 v = r / (s * .88); float3 k = P(float2(v.x / asp, v.y) + .5).rgb; k = (k - .5) * .86 + .5; k = Sa(k, .84) * float3(1.05, 1.0, .90) + float3(.05, .055, .065); k *= lerp(1, smoothstep(1, .25, length(v)), .25);
    float3 fu = P(u).rgb * lerp(1, .22, f); fu *= 1 - .5 * smoothstep(.06, 0, Caixa(c0 - float2(.012, .016), m, .01)); float3 pa = float3(.955, .945, .92) - .02 * Ru(q * 260); float3 o = lerp(fu, pa, Li(d)); o = lerp(o, k, Li(in0)); return float4(lerp(P(u).rgb, o, saturate(f * 2)), 1) * float4(P(u).aaa, P(u).a);
}

//# queimado | Filme queimado | .7
float4 E(float2 u) { float4 k = P(u); float t = T * .9; float2 p = u * float2(asp, 1); float n = Fu(p * 2.6 + float2(t * .35, -t * .2)), e = min(min(u.x, 1 - u.x), min(u.y, 1 - u.y)); float a = n * .75 + .52 - e * 1.75 + .16 * sin(t * 1.3), h = smoothstep(.62, 1.02, a) * f; float3 o = k.rgb; o = Te(o, float3(1, .38, .06) * smoothstep(0, .5, h) * .95); o = Te(o, float3(1, .74, .30) * smoothstep(.35, .8, h)); o = lerp(o, k.a, smoothstep(.72, 1, h)); return float4(o, k.a); }

//# projetor | Projetor | .7
float4 E(float2 u) { float q = floor(T * 18); float4 k = P(u + float2((H(float2(q, 1)) - .5) * .003, (H(float2(q, 5)) - .5) * .006) * f); float r = length(Ce(u) - float2(0, -.03)); float l = (1.14 + .12 * (H(float2(q, 3)) - .5)) * smoothstep(1.02, .12, r); float3 o = k.rgb * lerp(1, l * float3(1.08, 1.01, .86), f) + float3(.055, .045, .025) * f * k.a * l; float x = H(float2(floor(q / 9), 2)); o += smoothstep(.0012, 0, abs(u.x - x)) * .20 * f; return float4(o, k.a); }

//# visor | Visor de câmera | 1
float4 E(float2 u) { float4 k = P(u); float2 p = Ce(u); float v = 0, w = .0012; float2 t = abs(abs(p) - float2(asp, 1) / 6); v = max(v, .42 * step(min(t.x, t.y), w * .7)); [loop] for (int y = -1; y < 2; y++) [loop] for (int x = -1; x < 2; x++) { if (abs(x * y) == 1) continue; float2 q = p - float2(x * .20, y * .16); float d = abs(Caixa(q, float2(.030, .030), .002)); float cant = step(.014, max(abs(q.x), abs(q.y))) * step(.013, min(abs(q.x), abs(q.y))); float on = x == 0 && y == 0 ? 1 : 0; float b = step(d, w * 1.3) * cant; k.rgb = lerp(k.rgb, (on > .5 ? float3(1, .16, .12) : .96) * k.a, b * f); } k.rgb = lerp(k.rgb, k.a, v * f * .8); k.rgb *= lerp(1, smoothstep(1.2, .45, length(p)), .45 * f); return k; }

//# negativolaranja | Negativo de filme | 1
float4 E(float2 u) { float4 k = P(u); float3 o = (1 - k.rgb / max(k.a, .001)); o = pow(saturate(o), .85) * float3(1.0, .62, .36) + float3(.10, .02, 0); return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# xerox | Xerox | 1
float4 E(float2 u) { float4 k = P(u); float2 g = u * tam / max(1, tam.y / 720); float l = L(k.rgb) + (L(k.rgb) - L((P(u + px * 3).rgb + P(u - px * 3).rgb + P(u + px * float2(3, -3)).rgb + P(u + px * float2(-3, 3)).rgb) / 4)) * 1.6; float n = H(floor(g)) * .55 + Ru(g * .35) * .45; float v = smoothstep(.30, .42, l + (n - .5) * .52 * (1 - abs(l - .5))); v = lerp(v, 0, step(.9965, H(floor(g / 1.5))) * .7); v *= 1 - .22 * smoothstep(.48, .52, Ru(float2(u.x * 60, 3))) * Ru(float2(u.x * 9, u.y * 2)); float3 o = lerp(float3(.075, .075, .085), float3(.93, .93, .90), v) - (Ru(g * .5) - .5) * .05; return float4(lerp(k.rgb, o * k.a, f), k.a); }

//= Glitch e TV: vhs crt glitch rgb pixel
//# blocos | Blocos quebrados | .6
float4 E(float2 u) { float q = floor(T * 7), on = step(.30, H(float2(q, 1))); float2 g1 = float2(round(16 * asp / 1.78), 9), a = floor(u * g1), g2 = g1 * 3, b = floor(u * g2); float r = step(1 - .42 * f, H(a + q * 7)) * on, s = step(1 - .30 * f, H(b + q * 3)) * on; float2 d = (H2(a + q) - .5) * .20 * r + (H2(b + q * 5) - .5) * .06 * s; float4 k = P(u + d); if (r > .5) { k.r = P(u + d * 1.3).r; k.rgb = lerp(k.rgb, floor(k.rgb * 5 + .5) / 5, .55); } if (s > .5 && H(b + q) > .82) k.rgb = Sa(k.gbr, 1.5); return k; }

//# escorre | Pixels escorrendo | .6
float4 E(float2 u) { float lar = .5 + .5 * sin(T * 1.1), x = floor(u.x * tam.x / max(1, tam.x / 640)); float n = H(float2(x, 1)) * .55 + .45, m = .42 * f * n * (.55 + .45 * lar); float4 k = P(u); float best = 0; float2 at = u; [loop] for (int i = 1; i < 40; i++) { float y = u.y - m * i / 40; if (y < 0) break; float3 q = P(float2(u.x, y)).rgb; float l = L(q); if (l > .60 - .15 * f && l * (1 - i / 60.0) > best) { best = l * (1 - i / 60.0); at = float2(u.x, y); } } if (best > max(L(k.rgb) * .92, .01)) k.rgb = P(at).rgb; return k; }

//# semsinal | Sem sinal | .65
float4 E(float2 u) { float q = floor(T * 20), z = floor(T * 1.4); float cri = step(.35, H(float2(z, 2))) * smoothstep(.5, .1, abs(frac(T * 1.4) - .5)); float y = floor(u.y * 60), r = (H(float2(y, q)) - .5); float2 d = float2(r * .12 * cri * step(.55, H(float2(floor(u.y * 12), q))) + (Ru(float2(u.y * 9, T * 6)) - .5) * .02, 0) * f; float2 v = u + d; v.y = frac(v.y + cri * f * .35 * step(.7, H(float2(z, 5))) * frac(T * 1.4)); float4 k = P(v); k.r = P(v + float2(.006 * f, 0)).r; float g = H(floor(u * tam / max(1, tam.y / 360)) + q * 11); float st = saturate(.10 + cri * .75 * step(.42, Ru(float2(u.y * 5 + q, 3)))) * f; k.rgb = lerp(k.rgb, g * k.a, st); k.rgb *= 1 - .15 * f * (.5 + .5 * sin(u.y * tam.y * 1.6)); return k; }

//# holograma | Holograma | .75
float4 E(float2 u) { float q = floor(T * 12); float g = step(.93, H(float2(floor(u.y * 34), q))) * (H(float2(q, 4)) - .5) * .06 * f; float2 v = u + float2(g, 0); float4 k = P(v); float l = L(k.rgb), e = Bo(v); float lin = .72 + .28 * sin(u.y * 520 + T * 9), on = .90 + .10 * sin(T * 23) * step(.6, H(float2(q, 2))); float3 o = (float3(.05, .42, .62) * l * 1.5 + float3(.35, .95, 1) * saturate(e * 1.1) * .75 + float3(.0, .05, .09)) * lin * on; o += float3(.3, .9, 1) * smoothstep(.05, 0, abs(frac(u.y + T * .22) - .5)) * .18; o.r += L(P(v + float2(.006, 0)).rgb) * .12; return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# led | Painel de LED | .7
float4 E(float2 u) { float n = min(lerp(150, 62, f), tam.y / 4); float2 g = float2(round(n * asp), n), i = floor(u * g), z = frac(u * g) - .5; float4 k = P((i + .5) / g); float a = smoothstep(.46, .30, length(z)); float3 o = k.rgb * 1.38 * a + k.rgb * .10; return float4(lerp(P(u).rgb, o, saturate(f * 3)), k.a); }

//# portatil | Portátil verde | 1
float4 E(float2 u) { float n = 144; float2 g = float2(round(n * asp), n), i = floor(u * g); float4 k = P((i + .5) / g); int2 q = (int2)fmod(i, 4); static const float b[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 }; float l = saturate((L(k.rgb) - .5) * 1.25 + .5) + (b[q.y * 4 + q.x] / 16 - .47) * .30; l = floor(saturate(l) * 3.999); float3 o = l < .5 ? float3(.06, .22, .06) : l < 1.5 ? float3(.19, .38, .19) : l < 2.5 ? float3(.545, .675, .06) : float3(.61, .74, .06); float2 z = frac(u * g); o *= 1 - .12 * step(.86, max(z.x, z.y)); return float4(lerp(P(u).rgb, o * k.a, f), k.a); }

//# oitobits | 8 bits | .8
float4 E(float2 u) { float n = lerp(260, 110, f); float2 g = float2(round(n * asp), n), i = floor(u * g); float4 k = P((i + .5) / g); int2 q = (int2)fmod(i, 4); static const float b[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 }; float d = b[q.y * 4 + q.x] / 16 - .47; float3 o = Sa(k.rgb, 1.3); o = floor(saturate(o + d * .17) * 4 + .5) / 4; return float4(lerp(P(u).rgb, o * k.a, saturate(f * 1.6)), k.a); }

//# codigo | Código | .8
float4 E(float2 u) { float n = lerp(90, 46, f); float2 g = float2(round(n * asp * 1.25), n), i = floor(u * g), z = frac(u * g); float4 k = P((i + .5) / g); float l = L(k.rgb); float ch = floor(H(i + floor(T * (1 + 5 * H(i.xx)) + H(i) * 9)) * 9.99); float v = Num((int)ch, float2(z.x * 4 - .4, z.y * 6.4 - .7)); float col = frac(H(i.xx + 2) - T * (.18 + .22 * H(i.xx + 5)) + i.y / g.y); float trilha = pow(col, 5); float3 o = lerp(float3(.03, .75, .28), float3(.80, 1, .86), smoothstep(.93, 1, col)) * v * (l * 1.35 + trilha * .5 + .05); return float4(lerp(k.rgb, o * k.a, saturate(f * 1.25)), k.a); }

//# ruim | Vídeo travado | .7
float4 E(float2 u)
{ // o vídeo de internet ruim: blocos grandes, cor borrada, degraus
    float2 g = tam / max(1, tam.y / lerp(480, 200, f)), i = floor(u * g / 8), z = frac(u * g / 8); float n = H(i + floor(T * 3)); float2 w = floor(u * g) / g + .5 / g; float det = step(lerp(1.0, .42, f), n + L(abs(P(w + px * 6).rgb - P(w - px * 6).rgb)) * 2.2); float2 low = (i + (floor(z * 2) + .5) / 2) * 8 / g; float3 y = lerp(P(low).rgb, P(w).rgb, det), cr = P((floor(u * g / 16) + .5) * 16 / g).rgb; float3 o = cr + (L(y) - L(cr)); o = floor(o * 20 + .5) / 20; return float4(lerp(P(u).rgb, o, saturate(f * 2)), P(u).a);
}

//# frito | Meme frito | .65
float4 E(float2 u) { float2 p = Ce(u); u = De(p * (1 - .12 * f * smoothstep(.45, 0, length(p)))); float4 k = P(u); float3 a = 0; [unroll] for (int i = 0; i < 8; i++) { float t = i * .7854; a += P(u + float2(cos(t), sin(t)) * px * max(2, tam.y / 300)).rgb; } float3 o = k.rgb + (k.rgb - a / 8) * 4.5; o = (Sa(o * float3(1.25, 1.02, .72), 2.3) - .5) * 1.7 + .5; o += (H(floor(u * tam / 2) + floor(T * 12)) - .5) * .18; return float4(lerp(k.rgb, saturate(o), f), k.a); }

//# fatias | Fatias | .65
float4 E(float2 u) { float n = 9, i = floor(u.y * n), t = T * .9 + H(float2(i, 2)) * .35, q = floor(t), e = smoothstep(0, .28, frac(t)); float a = (H(float2(i, q)) - .5), b = (H(float2(i, q + 1)) - .5); float d = lerp(a, b, e) * .20 * f * step(.35, H(float2(i, 9))); float4 k = M(u + float2(d, 0)); k.r = M(u + float2(d * 1.12, 0)).r; float l = abs(frac(u.y * n) - .5); k.rgb *= 1 - .25 * f * smoothstep(.47, .5, l) * step(.004, abs(d)); return k; }

//# cores | Cores soltas | .6 | @.76
float4 E(float2 u) { float e = exp(-frac(T * 1.5) * 3.5), q = floor(T * 1.5); float a = H(float2(q, 1)) * 6.283; float2 d = float2(cos(a) / asp, sin(a)) * (.010 + .045 * e) * f; float4 k = P(u); return float4(P(u + d).r, k.g, P(u - d).b, k.a); }

//# fitagasta | Fita gasta | .7
float4 E(float2 u)
{
    float q = floor(T * 25), b = 1 - u.y; float cab = smoothstep(.09 * f, 0, b); float r = (H(float2(floor(u.y * tam.y / 2), q)) - .5); float faixa = frac(T * .23), tr = smoothstep(.055, 0, abs(u.y - faixa)) * f; float2 v = u + float2(cab * (.10 + r * .12) + tr * r * .10 + (Ru(float2(u.y * 4, T * 2)) - .5) * .006 * f, 0); float4 k = P(v); float3 cr = 0; [unroll] for (int i = 0; i < 7; i++) cr += P(v - float2((i + .5) * .0032 * f, 0)).rgb; cr /= 7; k.rgb = cr + (L(k.rgb) - L(cr)); k.rgb = lerp(k.rgb, Sa(k.rgb, .82) * float3(1.04, .98, .96) * .93 + .045, f);
    float g = H(floor(u * float2(tam.x / 5, tam.y / 2)) + q * 9); k.rgb = lerp(k.rgb, 1, step(1 - .55 * tr - .5 * cab, g) * (tr + cab) * .75); k.rgb += (H(floor(u * tam / 2) + q) - .5) * .07 * f; k.rgb *= k.a; return k;
}

//# entrelacado | Entrelaçado | .6
float4 E(float2 u) { float g = max(1, tam.y / 540), y = floor(u.y * tam.y / g), o = fmod(y, 2) * 2 - 1; float s = (Ru(float2(T * 3, 4)) - .5) * .055 * f + .006 * f; float4 k = P(u + float2(o * s, 0)); k.rgb *= 1 - .22 * f * step(0, o); return k; }

//= Arte:
//# pintura | Pintura | .7
float4 E(float2 u)
{ // Kuwahara: de quatro vizinhanças, fica a mais lisa. Vira pincelada sem borrar o contorno
    float2 g = px * max(1, tam.y / 540) * lerp(.7, 1.6, f); float3 best = 0; float bv = 1e9; [loop] for (int q = 0; q < 4; q++) { float2 s = float2(q & 1 ? 1 : -1, q & 2 ? 1 : -1); float3 m = 0, m2 = 0; [loop] for (int i = 0; i <= 4; i++) [loop] for (int j = 0; j <= 4; j++) { float3 k = P(u + float2(i, j) * s * g).rgb; m += k; m2 += k * k; } m /= 25; m2 = abs(m2 / 25 - m * m); float v = m2.r + m2.g + m2.b; if (v < bv) { bv = v; best = m; } } best = Sa(best, 1 + .22 * f); float t = Ru(u * tam / 3 * float2(.35, 1.4)) - .5; return float4(best * (1 + t * .10 * f), P(u).a);
}

//# gibi | Traço de gibi | .95
float4 E(float2 u) { float2 g = px * max(1, tam.y / 620); float3 k = 0; [unroll] for (int i = 0; i < 9; i++) k += P(u + float2(i % 3 - 1, i / 3 - 1) * g * 1.4).rgb; k /= 9; float l = L(k), z = (floor(l * 5) + smoothstep(.35, .65, frac(l * 5))) / 5; float3 o = Sa(k * (z + .06) / max(l, .04), 1.32); float e = smoothstep(.34, .78, Bo(u) * 1.35); o = lerp(o, float3(.05, .04, .08), e); return float4(lerp(P(u).rgb, o, f), P(u).a); }

//# gravura | Gravura | 1
float4 E(float2 u) { float4 k = P(u); float l = L(k.rgb); float2 p = u * float2(asp, 1); float y = p.y + .010 * sin(p.x * 7) + l * .012; float n = Fi(105), w = abs(frac(y * n) - .5) * 2, a = pow(saturate(l), .75), aa = n / tam.y * 2.4; float v = smoothstep(1 - a * 1.06 - aa, 1 - a * 1.06 + aa, 1 - w); float y2 = p.y * .75 + p.x * .66, w2 = abs(frac(y2 * n) - .5) * 2; v *= lerp(1, smoothstep(.15 - aa, .15 + aa, 1 - w2 - .45 + a * 2.4), step(a, .5)); float3 o = lerp(float3(.10, .09, .16), float3(.955, .93, .87), v); return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# risografia | Risografia | 1
float Ret(float v, float2 p, float a, float n) { float2 q = Gira(p, a) * n; q = frac(q) - .5; float r = sqrt(saturate(v)) * .72, s = n / tam.y * 1.1; return smoothstep(r + s, r - s, length(q)); }
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float3 a = P(u + float2(.0035, .002)).rgb; float az = 1 - saturate(L(k.rgb) * 1.18), co = saturate((1 - a.g) * .55 + (a.r - a.b) * .75); float t1_ = Ret(co, p, .26, Fi(95)), t2_ = Ret(az * az * 1.15, p, 1.31, Fi(95)); float3 o = float3(.965, .945, .90); o *= lerp(1, float3(1, .42, .36), t1_ * .95); o *= lerp(1, float3(.10, .28, .56), t2_ * .95); o *= 1 - .07 * Ru(p * 380); return float4(lerp(k.rgb, o * k.a, saturate(f * 1.25)), k.a); }

//# jornal | Jornal | 1
float4 E(float2 u) { float n = Fi(100); float2 p = u * float2(asp, 1), q = Gira(p, .785) * n, i = floor(q) + .5; float2 cen = Gira(i / n, -.785) / float2(asp, 1); float l = saturate(L(P(cen).rgb) * 1.1); float r = sqrt(1 - l) * .74, s = n / tam.y * 1.1; float v = smoothstep(r - s, r + s, length(q - i)); float3 o = lerp(float3(.12, .115, .12), float3(.90, .875, .81), v) * (1 - .06 * Ru(p * 240)); return float4(lerp(P(u).rgb, o * P(u).a, f), P(u).a); }

//# vitral | Vitral | .7
float4 E(float2 u) { float n = lerp(34, 12, f); float2 p = u * float2(asp, 1) * n, i = floor(p); float d1 = 9; float2 a = 0; int x, y; [loop] for (y = -1; y < 2; y++) [loop] for (x = -1; x < 2; x++) { float2 c0 = i + float2(x, y) + .15 + H2(i + float2(x, y)) * .7; float d = length(p - c0); if (d < d1) { d1 = d; a = c0; } } float bo = 9; [loop] for (y = -2; y < 3; y++) [loop] for (x = -2; x < 3; x++) { float2 b = i + float2(x, y) + .15 + H2(i + float2(x, y)) * .7; if (length(b - a) > .01) bo = min(bo, dot((a + b) * .5 - p, normalize(b - a))); } float3 k = P(a / n / float2(asp, 1)).rgb; k = Sa(k, 1.35) * (1.18 - .30 * d1) + .05 * Ru(p * 3); k *= smoothstep(.02, .02 + .06, bo); return float4(k * P(u).a, P(u).a); }

//# facetas | Facetas | .7
float4 E(float2 u) { float n = lerp(60, 18, f); float2 p = u * float2(asp, 1) * n; float2 s = float2(p.x - p.y * .57735, p.y * 1.1547), i = floor(s), z = frac(s); float up = step(1, z.x + z.y); float2 cen = i + (up > .5 ? .6667 : .3333); float2 q = float2(cen.x + cen.y * .5, cen.y * .8660) / n / float2(asp, 1); float3 k = (P(q).rgb * 2 + P(q + .22 / n).rgb + P(q - .22 / n).rgb) / 4; k *= up > .5 ? 1.06 : .93; k *= 1 + (H(i + up * 9) - .5) * .10; return float4(k, P(u).a); }

//# planta | Planta técnica | 1
float4 E(float2 u) { float4 k = P(u); float e = saturate(Bo(u) * 1.25 - .10), l = L(k.rgb); float2 p = u * float2(asp, 1), g1 = abs(frac(p * 20) - .5), g2 = abs(frac(p * 4) - .5); float w = 20 / tam.y; float g = .10 * step(.5 - w, max(g1.x, g1.y)) + .16 * step(.5 - w * .3, max(g2.x, g2.y)); float3 o = float3(.035, .19, .46) * (.78 + .42 * l) + g; o = lerp(o, float3(.93, .97, 1), e * .92); return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# caneta | Caneta | 1
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float l = L(k.rgb), v = 1, n = Fi(115), w = n / tam.y * 1.6; float2 r = p + .0035 * float2(Ru(p * 38), Ru(p * 38 + 9)); [unroll] for (int i = 0; i < 4; i++) { float lim = .72 - i * .18; float2 q = Gira(r, .7 + i * .83) * n; float t = abs(frac(q.y) - .5) * 2; float gro = saturate((lim - l) * 5) * .75; v *= 1 - smoothstep(1 - gro - w, 1 - gro + w, t) * step(l, lim) * .88; } v *= 1 - smoothstep(.30, .85, Bo(u + (r - p)) * 1.25) * .92; float3 o = lerp(float3(.07, .08, .20), float3(.97, .96, .93), v); return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# nivel | Curvas de nível | 1 | b
float4 E(float2 u) { float4 k = P(u); float l = L(B(u).rgb), n = 11, v = l * n + T * .25; float dl = max(fwidth(v), .001), a = abs(frac(v - .5) - .5) / dl; float li = 1 - smoothstep(.7, 1.7, a), fo = step(4, fmod(floor(v + .5) + 500, 5)); float3 base = lerp(float3(.05, .11, .16), float3(.20, .36, .38), l); float3 o = base + li * lerp(float3(.35, .55, .50), float3(1, .82, .55), fo) * lerp(.65, 1, fo); return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# recortes | Papel recortado | 1 | b
float4 E(float2 u) { float4 k = P(u); float n = 5; float2 s = float2(-.006, -.010); float l = saturate(L(B(u).rgb) * 1.15), a = saturate(L(B(u + s).rgb) * 1.15); float i = floor(l * n), j = floor(a * n); float som = saturate(j - i) * .30 + smoothstep(.12, 0, frac(l * n)) * 0; float3 cor = Sa(B(u).rgb, 1.5), o = cor * ((i + .75) / n) / max(L(cor), .08); o = lerp(o, 1, .10); o *= 1 - som; o *= 1 + (Ru(u * tam / 2) - .5) * .06; return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# tracodeluz | Traço de luz | 1
float4 E(float2 u) { float4 k = P(u); float e = Bo(u), g = 0; [unroll] for (int i = 0; i < 8; i++) { float a = i * .7854; g += saturate(Bo(u + float2(cos(a) / asp, sin(a)) * .006) - .2); } float3 o = k.rgb * .20 + saturate(e * 1.3 - .12) * float3(1, .97, .92) + g / 8 * float3(1, .55, .25) * .9; return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# relevo | Relevo | 1
float4 E(float2 u) { float4 k = P(u); float2 g = px * max(1, tam.y / 620) * 1.4; float d = L(P(u - g).rgb) - L(P(u + g).rgb); float3 o = .52 + d * 1.35 + (Sa(k.rgb, 1.1) - .5) * .20; return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# pontilhado | Pontilhismo | .75
float4 E(float2 u) { float n = lerp(120, 52, f); float2 p = u * float2(asp, 1) * n; float3 o = lerp(Sa(P(u).rgb, 1.2), float3(.95, .93, .87), .22); [loop] for (int j = 0; j < 3; j++) { float2 s = p + j * 31.7, i = floor(s); [loop] for (int y = -1; y < 2; y++) [loop] for (int x = -1; x < 2; x++) { float2 b = i + float2(x, y), h = H2(b + j * 7), c0 = b + h; float3 k = P((c0 - j * 31.7) / n / float2(asp, 1)).rgb; float r = lerp(.70, .46, L(k)); k = saturate(Sa(k, 1.5) + (H(b + 3) - .5) * .14); o = lerp(o, k, smoothstep(r, r - 1.5 * n / tam.y, length(s - c0))); } } return float4(lerp(P(u).rgb, o * P(u).a, saturate(f * 1.4)), P(u).a); }

//= Tela: reed quad mirror bars invert
//# cartao | Cartão no fundo | .7 | b
float4 E(float2 u) { float s = lerp(1, .70, f); float2 p = Ce(u); float2 m = float2(asp, 1) * .5 * s; float d = Caixa(p, m, .028), d2 = Caixa(p - float2(0, .014), m, .03); float3 b = B(lerp(u, .5, .12)).rgb * .58; b *= 1 - .55 * smoothstep(.07, -.01, d2); float3 k = P((u - .5) / s + .5).rgb; return float4(lerp(b, k, Li(d)), 1) * float4(P(u).aaa, P(u).a); }

//# empe | Em pé no meio | .8 | b
float4 E(float2 u) { float w = lerp(.80, .5625, saturate(f * 1.25)) * .5; float2 p = Ce(u); float3 b = B(lerp(u, .5, .20)).rgb * .50; float d = abs(p.x) - w; b *= 1 - .45 * smoothstep(.05, 0, d); float3 k = P(u).rgb; return float4(lerp(b, k, Li(d)), P(u).a); }

//# moldura | Moldura branca | .7
float4 E(float2 u) { float m = .055 * f; float2 p = Ce(u); float d = Caixa(p, float2(asp, 1) * .5 - m, .004); float s = 1 - 2 * m; float3 k = P((u - .5) / float2(1 - 2 * m / asp, s) + .5).rgb; float3 o = lerp(float3(.96, .955, .945), k * (1 - .25 * smoothstep(-.010, 0, d)), Li(d)); return float4(o, 1) * float4(P(u).aaa, P(u).a); }

//# tres | Três telas | .8
float4 E(float2 u) { float i = floor(u.y * 3), y = frac(u.y * 3); float2 q = float2(u.x, .335 + y * .33); if (abs(i - 1) > .5) { q = float2(lerp(.5, u.x, .74) + (i - 1) * .05 * sin(T * .8), .34 + y * .27); } float4 k = P(q); if (abs(i - 1) > .5) k.rgb = lerp(k.rgb, L(k.rgb) * .82, f); float l = min(y, 1 - y) / 3; k.rgb *= smoothstep(.0025, .0045, l + step(u.y, .02) + step(.98, u.y)); return k; }

//# quatrocores | Quatro cores | 1
float4 E(float2 u) { float2 i = floor(u * 2), q = frac(u * 2); float4 k = P(q); float l = saturate((L(k.rgb) - .5) * 1.35 + .5), n = i.x + i.y * 2; float3 a, b, d; if (n < .5) { a = float3(.09, .05, .30); b = float3(.96, .25, .42); d = float3(1, .90, .48); } else if (n < 1.5) { a = float3(.03, .17, .24); b = float3(.08, .66, .64); d = float3(1, .95, .80); } else if (n < 2.5) { a = float3(.28, .04, .14); b = float3(1, .48, .12); d = float3(.80, .97, .93); } else { a = float3(.06, .09, .27); b = float3(.42, .38, .92); d = float3(1, .78, .84); } l = floor(l * 4 + .5) / 4 * .7 + l * .3; float3 o = l < .5 ? lerp(a, b, l * 2) : lerp(b, d, l * 2 - 1); return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# espelhodagua | Espelho d'água | .7
float4 E(float2 u) { float h = lerp(.82, .60, f); if (u.y < h) return P(float2(u.x, u.y / h * .86 + .02)); float z = (u.y - h) / (1 - h), on = (.10 + z); float w = sin(u.y * 150 / on + T * 4) * .5 + sin(u.y * 80 / on - T * 2.6 + u.x * 9) * .5; float2 q = float2(u.x + w * .012 * on, (1 - z * .72) * .86 + .02 + w * .006); float4 k = P(q); k.rgb = lerp(k.rgb, float3(.07, .15, .22) * k.a, .32 + .30 * z) + max(0, w - .55) * .10 * k.a; k.rgb *= smoothstep(0, .012, u.y - h) * .15 + .85; return k; }

//# mosaico | Mosaico de fotos | .7
float4 E(float2 u) { float n = lerp(40, 16, f); float2 i = floor(u * n), q = frac(u * n); float3 a = P((i + .5) / n).rgb, m = P(q * .96 + .02).rgb; float3 o = a * .30 + a * m * 1.45 + (m - .5) * .12; o *= lerp(.82, 1, smoothstep(0, .05, min(min(q.x, 1 - q.x), min(q.y, 1 - q.y)))); return float4(lerp(P(u).rgb, o, saturate(f * 3)), P(u).a); }

//# tirafilme | Tira de filme | .8
float4 E(float2 u) { float2 p = Ce(u); float W = min(.62, asp * .36), h = W / asp * 1.0 + .03; float y = p.y + T * .16 * f; float i = floor(y / h + .5); float2 q = float2(p.x / W, (y - i * h) / (h - .022)); float3 o = P(u).rgb * .10; float t = abs(p.x) - W * .5 - .075; if (t < 0) { o = float3(.055, .045, .05); float2 fu = float2(abs(p.x) - W * .5 - .038, (frac(y / .052) - .5) * .052); o = lerp(o, float3(.90, .87, .80), Li(Caixa(fu, float2(.013, .010), .004))); if (abs(q.x) < .5 && abs(q.y) < .5) { float3 k = P(q + .5).rgb; o = (k - .5) * .94 + .5; o = Sa(o, .92) * float3(1.05, 1, .92); } } return float4(lerp(P(u).rgb, o, saturate(f * 2)), P(u).a); }

//# quadruplo | Espelho quádruplo | .8
float4 E(float2 u) { float2 q = .5 - abs(u - .5); q = lerp(q, q + float2(.12 * sin(T * .5) + .12, .08 * cos(T * .6) + .08), f); return M(q); }

//# discos | Discos | .7
float4 E(float2 u) { float2 p = Ce(u); float R = length(float2(asp, 1)) * .5, n = 6, r = length(p) / R * n, i = floor(r); float a = sin(T * .8 + i * .9) * .32 * f * (i + .4) / n * (fmod(i, 2) * 2 - 1); float4 k = M(De(Gira(p, a) * (1 - .05 * f))); float b = frac(r); k.rgb *= 1 - .38 * f * smoothstep(.16, 0, b) * step(.5, i); return k; }

//# tiras | Tiras | .7
float4 E(float2 u) { float n = round(9 * max(1, asp / 1.78)), i = floor(u.x * n), z = frac(u.x * n); float d = sin(T * 1.1 + i * 1.3) * .085 * f * (fmod(i, 2) * 2 - 1); float4 k = M(u + float2(0, d)); k.rgb *= 1 - .30 * f * smoothstep(.10, 0, z); return k; }

//= Clima:
//# chuvafina | Chuva fina | .65
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float s = 0; [loop] for (int j = 0; j < 4; j++) { float z = 1 + j * .55; float2 q = p; q.x += q.y * .09; q *= float2(38, 1.15) * z; float x = floor(q.x); q.y -= T * (2.9 - j * .28) * z * .62 + H(float2(x, j)) * 11; float2 i = float2(x, floor(q.y)), v = frac(q) - .5; float h = H(i + j * 40), len = lerp(.10, .26, H(i + 7)); float on = step(1 - (.14 + .30 * f), h); s += on * smoothstep(.34, 0, abs(v.x)) * smoothstep(len, 0, abs(v.y)) * (.60 - .10 * j); } float3 o = Sa(k.rgb, .80) * float3(.88, .94, 1.0); o = Te(o, s * float3(.72, .80, .92) * .52); o = lerp(o, .55 * k.a, .07); return float4(lerp(k.rgb, o, saturate(f * 1.5)), k.a); }

//# nevando | Nevando | .65
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float s = 0; [loop] for (int j = 0; j < 6; j++) { float z = 2.2 + j * 2.4; float2 q = p * z; q.y -= T * (.55 - .02 * j) * (.5 + z * .08); q.x += sin(T * (.5 + .07 * j) + q.y * .6 + j * 2) * .35; float2 i = floor(q), v = frac(q) - .5, h = H2(i + j * 19); float r = lerp(.05, .15, H(i + 5)) * (j == 0 ? 1.5 : 1), d = length(v - (h - .5) * .6); float on = step(1 - (.22 + .55 * f), H(i + j * 3 + 11)); s += on * smoothstep(r, j < 2 ? 0 : r * .35, d) * (j == 0 ? .40 : .82); } float3 o = Te(Sa(k.rgb, .86) * float3(.95, .98, 1.04), s); return float4(lerp(k.rgb, o, saturate(f * 1.6)), k.a); }

//# neblina | Neblina | .65
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float n = Fu(p * 1.6 + float2(T * .10, T * .015)) * .6 + Fu(p * 3.1 - float2(T * .06, -4)) * .4; float a = saturate(smoothstep(.22, .82, n) * lerp(.45, 1.25, u.y)) * f; float3 o = lerp(Sa(k.rgb, 1 - .35 * f), float3(.80, .84, .88) * k.a, a * .80); return float4(o, k.a); }

//# fumaca | Fumaça | .65
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1) * 2.1; float2 q = float2(Fu(p + float2(0, T * .22)), Fu(p + float2(5.2, T * .17))); float n = Fu(p * 1.1 + q * 2.6 + float2(T * .05, T * .30)); float e = max(smoothstep(.55, 0, u.x) , smoothstep(.45, 1, u.x)) * .7 + smoothstep(.25, 1, u.y) * .75; float a = smoothstep(.28, .68, n) * saturate(e + .12) * min(1, f * 1.35); float3 o = lerp(k.rgb, float3(.74, .75, .79) * (.62 + .55 * q.x) * k.a, a * .92); return float4(o, k.a); }

//# brasas | Brasas | .65
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float3 s = 0; [loop] for (int j = 0; j < 5; j++) { float z = 3 + j * 2.3; float2 q = p * z; q.y += T * (.75 + .10 * j); q.x += (Ru(float2(q.y * .8, j * 7)) - .5) * 1.6; float2 i = floor(q), v = frac(q) - .5, h = H2(i + j * 23), d = v - (h - .5) * .65; float r = lerp(.026, .085, h.y * h.y); float on = step(1 - (.16 + .42 * f), H(i + 31 + j)), pi = .55 + .45 * sin(T * (4 + 6 * h.x) + h.y * 30); float g = smoothstep(r, 0, length(d * float2(1, .72))) + .16 * smoothstep(r * 5, 0, length(d)); s += lerp(float3(1, .30, .04), float3(1, .74, .30), pi) * g * on * pi * lerp(.35, 1, u.y); } s += float3(1, .28, .05) * pow(u.y, 5) * .30 * (.8 + .2 * Ru(float2(T * 4, 2))); float3 o = Te(k.rgb * lerp(1, float3(1.02, .92, .84), f), s * saturate(f * 1.5)); return float4(o, k.a); }

//# vagalumes | Vaga-lumes | .7
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float3 s = 0; [loop] for (int j = 0; j < 22; j++) { float2 h = H2(float2(j, 4)); float2 q = float2(h.x + .07 * sin(T * (.35 + h.y * .5) + j * 3) + .03 * sin(T * 1.3 + j), .18 + h.y * .74 + .05 * cos(T * (.4 + h.x * .5) + j)); float d = length(p - q * float2(asp, 1)), pi = pow(.5 + .5 * sin(T * (1 + h.x) + j * 1.7), 3); s += float3(.92, 1, .38) * (.00016 / (d * d + .00006) + .0030 / (d + .030)) * pi * .62; } float3 o = Te(k.rgb * lerp(1, float3(.60, .70, .80), f), s * f); return float4(o, k.a); }

//# confete | Confete | .7
float4 E(float2 u) { float4 k = P(u); float2 p = u * float2(asp, 1); float3 o = k.rgb; [loop] for (int j = 0; j < 5; j++) { float z = 5.5 - j * .75; float2 q = p * z; q.y -= T * (1.25 + .16 * j); q.x += sin(T * .9 + j * 2 + q.y * .5) * .30; float2 i = floor(q), v = frac(q) - .5, h = H2(i + j * 13); float a = T * (2 + 5 * h.x) + h.y * 20, tb = cos(T * (3 + 5 * h.y) + h.x * 9); float2 d = Gira(v - (h - .5) * .5, a); float r = Caixa(d, float2(.095, .055 * max(.12, abs(tb))), .008); float n = floor(H(i + 4) * 5.99); float3 cor = n < 1 ? float3(1, .28, .30) : n < 2 ? float3(1, .77, .18) : n < 3 ? float3(.20, .72, .95) : n < 4 ? float3(.36, .83, .48) : n < 5 ? float3(.98, .52, .80) : float3(.98, .97, .94); o = lerp(o, cor * (.72 + .28 * sign(tb)) * k.a, saturate(.5 - r * tam.y / z) * step(1 - (.12 + .50 * f), H(i + 9 + j))); } return float4(o, k.a); }

//# geada | Geada | .7 | b
float4 E(float2 u) { float2 p = u * float2(asp, 1); float e = min(min(u.x * asp, (1 - u.x) * asp), min(u.y, 1 - u.y)); float n = Fu(p * 5) * .55 + Fu(p * 14) * .45; float fi = 1 - abs(Ru(p * 26 + n * 5) - .5) * 2; float a = smoothstep(0, .30, (.05 + .30 * f) - e + (n - .5) * .34 + .015 * sin(T * .8)); float2 d = (float2(Ru(p * 40), Ru(p * 40 + 9)) - .5) * .030 * a; float4 k = P(u + d); float3 b = B(u + d).rgb; float3 o = lerp(k.rgb, b * .55 + float3(.42, .50, .56) * (.62 + .55 * pow(fi, 3)), saturate(a * 1.1) * .92); return float4(o, k.a); }

//= Jogo:
//# luneta | Luneta | .8
float4 E(float2 u) { float2 p = Ce(u) - float2(Ru(float2(T * .7, 1)) - .5, Ru(float2(T * .7, 8)) - .5) * .02; float r = length(p), R = .455; float2 q = p * lerp(1, .52, f) * (.93 + .30 * r * r); float3 k = P(De(q)).rgb; k = lerp(k, k * float3(.94, 1.02, .97), f); float w = .0011; float2 a = abs(p); float v = max(step(a.x, w) , step(a.y, w)); v = max(v, max(step(a.x, .0042) * step(.20, a.y), step(a.y, .0042) * step(.20, a.x))); float2 m = abs(frac(p / .04 + .5) - .5) * .04; v = max(v, max(step(a.x, .007) * step(m.y, w * .8), step(a.y, .007) * step(m.x, w * .8)) * step(r, .2)); k = lerp(k, 0, v * .92 * f); k *= smoothstep(R, R - .09, r) * .55 + .45; float o = smoothstep(R + .004, R, r); k *= lerp(1, o, saturate(f * 3)); return float4(k * P(u).a, P(u).a); }

//# dano | Pouca vida | .7 | @.89
float4 E(float2 u) { float4 k = P(u); float t = frac(T * 1.15), b = exp(-t * 7) + .75 * exp(-abs(t - .24) * 14) * step(.16, t); float r = length((u - .5) * float2(1.15, 1.25)); float v = smoothstep(.30, .92, r + .10 * b * f + (Ru(u * 9) - .5) * .08); float3 o = Sa(k.rgb, 1 - .55 * f); o = lerp(o, o * float3(.62, .05, .05) + float3(.30, .0, .01) * k.a, v * f * (.78 + .30 * b)); return float4(o, k.a); }

//# granadaluz | Granada de luz | .85 | b @.7
float4 E(float2 u) { float t = fmod(T, 4), e = saturate(exp(-max(0, t - .25) * 1.15)) * f; float4 k = P(u); float3 b = B(u).rgb; float3 o = lerp(k.rgb, b, saturate(e * 1.6)); o = lerp(o, Sa(o, .3) * 1.4 + .15, saturate(e)); o = lerp(o, float3(1, 1, .985), smoothstep(.25, .95, e)); return float4(o * k.a, k.a); }

//# impacto | Quadro de impacto | 1 | @.05
float4 E(float2 u) { float z = frac(T / 1.6) * 1.6; float4 k = P(u); if (z > .30) return k; float2 p = Ce(u); float s = 1 - z / .30; float4 q = P(lerp(u, .5, .10 * s * f)); float l = L(q.rgb), a = atan2(p.y, p.x), r = length(p); float li = step(.72, H(float2(floor(a / 6.283 * 130), floor(T * 24)))) * smoothstep(.22, .55, r); float v = smoothstep(.40, .48, l); if (z < .10) v = 1 - v; v = lerp(v, z < .10 ? 1 : 0, li); float3 o = lerp(float3(.03, .02, .05), .98, v); return float4(lerp(k.rgb, o * k.a, saturate(f * 1.25)), k.a); }

//# sovermelho | Só o vermelho | 1
float4 E(float2 u) { float4 k = P(u); float3 q = k.rgb; float m = saturate((q.r - max(q.g, q.b)) * 5 - .25) * smoothstep(1.25, .85, q.g / max(q.b, .02) * .62); float3 g = L(q).xxx; g = lerp(g, g * g * (3 - 2 * g), .45); return float4(lerp(q, lerp(g, float3(q.r * 1.12, q.g * .62, q.b * .62), m), f), k.a); }

//# adrenalina | Adrenalina | .7 | @1.36
float4 E(float2 u) { float t = frac(T * 1.5), b = exp(-t * 6); float2 p = Ce(u); float r = smoothstep(.12, .75, length(p)), g = H(u * tam); float2 q = lerp(u, .5, .025 * b * f); float3 s = 0; [loop] for (int i = 0; i < 12; i++) { float k = (i + g) / 12; float2 v = lerp(q, .5, k * .13 * r * f * (.6 + .6 * b)); s += float3(P(v + (u - .5) * .014 * r * f).r, P(v).g, P(v - (u - .5) * .014 * r * f).b); } s /= 12; s = Sa(s, 1 + .35 * f); s = (s - .5) * (1 + .16 * f) + .5; return float4(s * lerp(1, 1 - r * .55, f), P(u).a); }

//# detector | Detector | 1
float4 E(float2 u) { float4 k = P(u); float l = L(k.rgb), e = saturate(Bo(u) * 1.2 - .25); float t = frac(T * .45) * 1.5 - .2, r = length(Ce(u) - float2(0, .5)), on = smoothstep(.16, 0, abs(r - t)) , ap = smoothstep(t, t - .5, r) * step(r, t); float3 o = l * float3(.24, .36, .46) + e * float3(1, .58, .12) * (.35 + .9 * ap + on) + on * float3(.10, .30, .40); return float4(lerp(k.rgb, o * k.a, f), k.a); }

//# vitoria | Vitória | .7
float4 E(float2 u) { float4 k = P(u); float2 p = Ce(u) - float2(0, .62); float a = atan2(p.x, -p.y), r = length(p); float ra = (Ru(float2(a * 7 + T * .25, 1)) * .6 + Ru(float2(a * 15 - T * .35, 5)) * .4); ra = smoothstep(.40, .85, ra) * smoothstep(1.35, .1, r); float3 s = float3(1, .74, .28) * ra * .85; float2 q0 = u * float2(asp, 1); [loop] for (int j = 0; j < 4; j++) { float z = 5 + j * 3; float2 q = q0 * z; q.y += T * (.5 + .12 * j); q.x += sin(T + q.y + j) * .2; float2 i = floor(q), v = frac(q) - .5, h = H2(i + j * 9); float d = length(v - (h - .5) * .6), pi = pow(.5 + .5 * sin(T * (3 + 4 * h.x) + h.y * 20), 2); s += float3(1, .84, .46) * smoothstep(.055, 0, d) * step(.45, H(i + 3)) * pi; } float3 o = Te(k.rgb * lerp(1, float3(1.06, .98, .82), f), s * f); return float4(o, k.a); }

//# alvo | Mira limpa | .7 | b
float4 E(float2 u) { float4 k = P(u); float r = length((u - .5) * float2(min(asp, 1.6), 1)), m = smoothstep(.20, .62, r) * f; float3 a = P(u + px * float2(1.5, 0)).rgb + P(u - px * float2(1.5, 0)).rgb + P(u + px * float2(0, 1.5)).rgb + P(u - px * float2(0, 1.5)).rgb; float3 q = k.rgb + (k.rgb - a * .25) * .9 * f * (1 - m); q = Sa(q, 1 + .15 * f); float3 b = Sa(B(u).rgb, .35) * .55; return float4(lerp(q, b, m), k.a); }
