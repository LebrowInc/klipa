// Transições escritas para o Klipa. O build cola _base.hlsl e este começo antes de cada pedaço aberto por "//# Chave"; nome, grupo e sentido ficam em Catalog.
// Seguem a receita de quem faz à mão: a borda continua espelhada, o corte cai no pico da velocidade e o borrão vem de várias poses da câmera dentro de um obturador.
// Chave publicada nunca muda de nome: projeto salvo depende dela.
static const float PI = 3.14159265;
static const int N = 22;
static float gr; // grão de cada ponto: troca degrau de borrão por ruído fino
float Hs(float2 p) { float3 q = frac(float3(p.xyx) * float3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float Ru(float x, float s) { float i = floor(x), f = frac(x); f = f * f * (3 - 2 * f); return lerp(Hs(float2(i, s)), Hs(float2(i + 1, s)), f) * 2 - 1; }
float Lu(float3 k) { return dot(k, float3(.2126, .7152, .0722)); }
float2 Es(float2 u) { return 1 - abs(1 - gmod(u, float2(2, 2))); }
float3 Sai(float2 u) { return getFromColor(Es(u)).rgb; }
float3 Ent(float2 u) { return getToColor(Es(u)).rgb; }
float3 Qual(float2 u, float t) { float3 k; [branch] if (t < .5) k = Sai(u); else k = Ent(u); return k; }
float2 Ce(float2 u) { return (u - .5) * float2(ratio, 1); }
float2 De(float2 p) { return p / float2(ratio, 1) + .5; }
float2 Gi(float2 p, float a) { float s = sin(a), o = cos(a); return float2(p.x * o - p.y * s, p.x * s + p.y * o); }
float Ida(float t, float k) { return pow(saturate(t * 2), k); }           // 0 a 1 até o corte
float Vem(float t, float k) { return pow(saturate(2 - t * 2), k); }       // 1 a 0 depois do corte
float As(float t, float k) { return t < .5 ? .5 * Ida(t, k) : -.5 * Vem(t, k); } // uma volta: sai pela metade e chega pela outra
float Pico(float t, float k) { return pow(saturate(1 - abs(2 * t - 1)), k); }
float Mola(float t) { float x = saturate(2 * t - 1); return exp(-5 * x) * cos(10 * x) * (1 - x); } // passa do ponto e assenta
float Su(float t) { t = saturate(t); return t * t * t * (t * (t * 6 - 15) + 10); }
float3 Cena(float2 u, float t);
float Abre(float a) { return a * smoothstep(0, .12, progress) * smoothstep(1, .88, progress); }
float3 Filma(float2 u, float a) { a = Abre(a); float3 s = 0; [loop] for (int i = 0; i < N; i++) s += Cena(u, saturate(progress + ((i + gr) / N - .5) * a)); return s / N; }
// o mesmo, com o vermelho chegando antes e o azul depois, como lente barata em movimento
float3 FilmaCor(float2 u, float a) { a = Abre(a); float3 s = 0, w = 0; [loop] for (int i = 0; i < N; i++) { float x = (i + gr) / N; float3 k = max(0, float3(1.5 - 2 * x, 1, 2 * x - .5)); s += Cena(u, saturate(progress + (x - .5) * a)) * k; w += k; } return s / w; }
float3 Faz(float2 u);
float4 transition(float2 u) { gr = Hs(u * float2(ratio, 1) * 917); return float4(Faz(u), 1); }

//# GiroDuplo
float3 Cena(float2 u, float t) { return Qual(De(Gi(Ce(u), As(t, 2.6) * 4 * PI) / (1 + .5 * Pico(t, 2))), t); }
float3 Faz(float2 u) { return Filma(u, .07); }

//# GiroRetorno
float3 Cena(float2 u, float t) { float x = saturate(t * 2), a = t < .5 ? PI * .5 * (pow(x, 4) - .10 * sin(PI * x) * (1 - x)) : -PI * .5 * Mola(t); return Qual(De(Gi(Ce(u), a) / (1 + .25 * Pico(t, 1.5))), t); }
float3 Faz(float2 u) { return FilmaCor(u, .07); }

//# GiroZoom
float3 Cena(float2 u, float t) { float z = t < .5 ? 1 + 2.4 * Ida(t, 3) : 1 - .64 * Vem(t, 3); return Qual(De(Gi(Ce(u), As(t, 3) * PI) / z), t); }
float3 Faz(float2 u) { return FilmaCor(u, .08); }

//# GiroEspiral
float3 Cena(float2 u, float t) { float2 p = Ce(u); float k = Pico(t, 1.8); return Qual(De(Gi(p, As(t, 2.4) * 2 * PI + k * 3.4 * exp(-2.6 * length(p))) / (1 + 1.6 * k)), t); }
float3 Faz(float2 u) { return Filma(u, .06); }

//# GiroQuarto
float3 Cena(float2 u, float t) { float a = t < .5 ? PI * .25 * Ida(t, 5) : -PI * .25 * Mola(t); return Qual(De(Gi(Ce(u), a) / (1 + .18 * Pico(t, 1))), t); }
float3 Faz(float2 u) { return Filma(u, .09); }

//# GiroCanto
bool Den(float2 u) { return all(abs(u - .5) <= .5); }
float3 Cena(float2 u, float t) { float2 c = float2(-ratio * .5, -.5), p = Ce(u) - c; float a = Su(t) * PI * .5; float2 x = De(Gi(p, a) + c), y = De(Gi(p, a - PI * .5) + c); float3 k; [branch] if (Den(y)) k = Ent(y); else if (Den(x)) k = Sai(x); else k = t < .5 ? Sai(x) : Ent(y); return k; }
float3 Faz(float2 u) { return Filma(u, .06); }

//# GiroBalanco
float3 Cena(float2 u, float t) { float2 c = float2(0, 1.15), p = Ce(u) - c; float a = t < .5 ? -1.05 * Ida(t, 2.6) : 1.05 * Mola(t); return Qual(De(Gi(p, a) + c), t); }
float3 Faz(float2 u) { return Filma(u, .06); }

//# GiroEco
float3 Cena(float2 u, float t) { return Qual(De(Gi(Ce(u), As(t, 2.6) * PI) / (1 + .3 * Pico(t, 1.5))), t); }
float3 Faz(float2 u) { float d = Abre(.052); float3 s = 0, m = 0; float w = 0; [loop] for (int i = 0; i < 8; i++) { float k = exp(-i * .32); float3 c = Cena(u, saturate(progress - i * d)); s += c * k; w += k; m = max(m, c * k); } return lerp(s / w, m, .35 * saturate(d / .052)); }

//# GiroClarao
float3 Cena(float2 u, float t) { return Qual(De(Gi(Ce(u), As(t, 3) * PI) / (1 + .7 * Pico(t, 2))), t); }
float3 Faz(float2 u) { float3 c = Filma(u, .08); float k = Pico(progress, 2.2); return 1 - (1 - saturate(c)) * (1 - saturate(c * c * 2.4 * k)) * (1 - .55 * k * k * exp(-2 * dot(Ce(u), Ce(u)))); }

//# GiroLente
float3 Cena(float2 u, float t) { float2 p = Ce(u); float k = Pico(t, 1.6); p *= (1 + 1.5 * k * dot(p, p)) / (1 + .9 * k); return Qual(De(Gi(p, As(t, 3) * 2 * PI)), t); }
float3 Faz(float2 u) { return FilmaCor(u, .06); }

//# GiroTambor
float3 Cena(float2 u, float t) { float2 p = Ce(u); float k = saturate(Pico(t, 1) * 2.4), c = max(k * 1.92, .04), g = asin(clamp(p.y * c, -.999, .999)), o = cos(g); p = float2(p.x * (1 + (1 - o) * .55), g / c); float2 x = De(p); x.y += As(t, 2.6) * 6; return Qual(x, t) * lerp(1, .12 + .88 * o, k); }
float3 Faz(float2 u) { return Filma(u, .05); }

//# GiroOrbita
float3 Cena(float2 u, float t)
{
    float2 p = Ce(u) * (1 + .5 * Pico(t, .8)); float a = Su(t) * PI, s = sin(a), o = cos(a), D = 1.7, w = p.x * s + D * o, h = D * o / (abs(w) < 1e-4 ? 1e-4 : w); float3 q = float3(p * h, D * (h - 1)); float x = q.x * o - q.z * s; float2 v = De(float2(t < .5 ? x : -x, q.y)); float3 k;
    [branch] if (h > 0 && all(abs(v - .5) <= .5)) k = Qual(v, t) * lerp(1, .55 + .45 * abs(o), saturate(Pico(t, 1) * 3)); else k = Qual(De(p * .45), t) * .16; return k;
}
float3 Faz(float2 u) { return Filma(u, .035); }

//# GiroQueda
float3 Cena(float2 u, float t) { float k = Pico(t, 1.3); float2 p = Gi(Ce(u), As(t, 2.2) * 2 * PI); p /= max(.12, 1 + p.y * .85 * k); p.y += As(t, 2.2) * 2.4; return Qual(De(p * (1 + .5 * k)), t); }
float3 Faz(float2 u) { return Filma(u, .05); }

//# CamVoo
float3 Cena(float2 u, float t) { float k = sin(PI * saturate(t)); k *= k; float2 p = Gi(Ce(u), -.10 * k); p /= max(.2, 1 - p.y * .75 * k); float2 x = De(p * (1 + 1.15 * k)); x.x += Su(t); float3 c; [branch] if (x.x < 1) c = Sai(x); else c = Ent(x - float2(1, 0)); return c; }
float3 Faz(float2 u) { return Filma(u, .035); }

//# Cam360
float3 Cena(float2 u, float t) { float2 p = Ce(u); float c = max(saturate(Pico(t, 1) * 2) * 1.25, .04), g = atan(p.x * c); p = float2(g / c, p.y * lerp(1, cos(g), saturate(c))); float2 x = De(p); x.x += As(t, 2.8) * 6; return Qual(x, t); }
float3 Faz(float2 u) { return FilmaCor(u, .05); }

//# CamOlhar
float3 Cena(float2 u, float t) { float2 p = Ce(u); float k = sin(PI * saturate(t)), c = max(k * 1.7, .04), g = atan(p.y * c); p = float2(p.x * lerp(1, cos(g), k), g / c); float2 x = De(p); x.y += Su(t); float3 r; [branch] if (x.y < 1) r = Sai(x); else r = Ent(x - float2(0, 1)); return r; }
float3 Faz(float2 u) { return Filma(u, .06); }

//# CamDiagonal
float3 Cena(float2 u, float t) { return Qual(u + As(t, 3.4) * float2(3, 2.4), t); }
float3 Faz(float2 u) { return FilmaCor(u, .06); }

//# CamDupla
float3 Cena(float2 u, float t) { return Qual(t < .5 ? u + float2(1.6 * Ida(t, 3.2), 0) : u - float2(0, 1.6 * Vem(t, 3.2)), t); }
float3 Faz(float2 u) { return Filma(u, .07); }

//# CamCurva
float3 Cena(float2 u, float t) { float2 c = float2(0, -1.7); return Qual(De(Gi(Ce(u) - c, As(t, 3) * 2.5) + c), t); }
float3 Faz(float2 u) { return Filma(u, .07); }

//# CamImpacto
float3 Cena(float2 u, float t)
{
    float2 p = Ce(u); float3 k; [branch] if (t < .4) { float x = t / .4; k = Sai(De(p / (1 + .22 * x * x * x))); }
    else { float x = (t - .4) / .6, e = exp(-5.5 * x) * (1 - x); k = Ent(De(Gi(p, .07 * e * sin(47 * x)) / (1 + .42 * e) + .085 * e * float2(sin(71 * x), cos(58 * x)))); } return k;
}
float3 Faz(float2 u) { float x = saturate((progress - .4) / .6), e = progress < .4 ? 0 : exp(-13 * x) * (1 - x); return saturate(FilmaCor(u, .035) * (1 + 1.3 * e) + .22 * e); }

//# CamCaida
float Quica(float x) { return x < .55 ? pow(x / .55, 2) : x < .82 ? 1 - .16 * (1 - pow((x - .685) / .135, 2)) : 1 - .04 * (1 - pow((x - .91) / .09, 2)); }
float3 Cena(float2 u, float t) { float x = saturate(t * 2), k = t < .5 ? Quica(x) : 1 - Su(t * 2 - 1); float2 p = Ce(u); p = Gi(p, 1.42 * k); p.y -= .22 * k; return Qual(De(p / (1 + .28 * k)), t); }
float3 Faz(float2 u) { return Filma(u, .045); }

//# CamFoco
float3 Cena(float2 u, float t) { return 0; }
float3 Faz(float2 u)
{
    float t = progress, f = t < .5 ? Su(t * 2) : (1 - Su((t - .5) / .28)) + .34 * pow(sin(PI * saturate((t - .74) / .26)), 2), m = smoothstep(.38, .62, t); float2 p = Ce(u) / (1 + .07 * f); float3 s = 0, w = 0;
    [loop] for (int i = 0; i < 40; i++) { float r = sqrt((i + gr) / 40) * .085 * f, a = i * 2.399963 + gr * 6.28; float2 x = De(p + r * float2(cos(a), sin(a))); float3 c = lerp(Sai(x), Ent(x), m), k = 1 + pow(c, 5) * 7 * saturate(f); s += c * k; w += k; } return s / w;
}

//# CamExposicao
float3 Cena(float2 u, float t) { return 0; }
float3 Faz(float2 u)
{
    float k = Pico(progress, .8), m = smoothstep(.25, .75, progress); float3 s = 0; float w = 0;
    [loop] for (int i = 0; i < 34; i++) { float x = (i + gr) / 34 * 3.2; float2 d = float2(Ru(x, 3) - Ru(0, 3), Ru(x, 8) - Ru(0, 8)) * .17 * k; float3 c = lerp(Sai(u + d), Ent(u + d * float2(-1, 1)), m); float l = Lu(c), g = 1 + 14 * k * l * l * l; s += c * g; w += g; } return saturate(s / w * (1 + .15 * k));
}

//# CamLente
float3 Cena(float2 u, float t)
{
    float2 p = Ce(u); float k = smoothstep(0, .26, t) * smoothstep(1, .74, t), e = Su((t - .16) / .68), L = ratio * 1.28, R = lerp(length(float2(ratio, 1)) * .56, .47, k); float2 a = float2(-L * e, -.35 * k * sin(PI * e * .5) * e), b = float2(L * (1 - e), -.35 * k * (1 - e)); bool s = length(p - a) < length(p - b); float2 q = p - (s ? a : b); float r = length(q) / R; q *= lerp(1, .75 + .55 * r * r, k); float3 c;
    [branch] if (s) c = Sai(De(q)); else c = Ent(De(q)); c *= lerp(1, 1 - .5 * pow(saturate(r), 6), k); float o = saturate((1 - r) * R * 260); return lerp(.035 * exp(-9 * max(0, r - 1)), c, o);
}
float3 Faz(float2 u) { return Filma(u, .03); }

//# CamGrua
float3 Cena(float2 u, float t) { float k = sin(PI * saturate(t)); float2 p = Ce(u); p /= max(.2, 1 + p.y * .8 * k * k); float2 x = De(p * (1 + .45 * k * k)); x.y += Su(t); float3 c; [branch] if (x.y < 1) c = Sai(x); else c = Ent(x - float2(0, 1)); return c; }
float3 Faz(float2 u) { return Filma(u, .04); }

//# ZoomInfinito
float3 Cena(float2 u, float t) { float e = lerp(t, Su(t), .75), s = pow(6, e); float2 p = Ce(u); float2 a = De(p / s), b = De(p * 6 / s); float2 d = min(b, 1 - b); float m = smoothstep(0, .10 * (1 - t) + .0005, min(d.x, d.y)) * smoothstep(.02, .30, t); m = t > .995 ? 1 : m; float3 k = Sai(a); [branch] if (m > 0) k = lerp(k, Ent(b), m); return k; }
float3 Faz(float2 u) { return Filma(u, .05); }

//# ZoomRetorno
float3 Cena(float2 u, float t) { float z = t < .5 ? 1 + 2.2 * Ida(t, 3.4) : 1 - .5 * Mola(t); return Qual(De(Ce(u) / z), t); }
float3 Faz(float2 u) { return FilmaCor(u, .08); }

//# ZoomVertigem
float3 Cena(float2 u, float t) { return 0; }
float3 Faz(float2 u) { float2 p = Ce(u); float r = dot(p, p), a = Su(progress * 1.25), b = 1 - Su(progress * 1.25 - .25); float2 x = De(p * (1 + 1.9 * a * r) / (1 + .25 * a)), y = De(p * (1 - .28 * b * r) / (1 + .55 * b)); return lerp(Sai(x), Ent(y), smoothstep(.36, .64, progress)); }

//# ZoomPassos
float3 Cena(float2 u, float t) { float s = t * 4, l = floor(s) + 1 - pow(1 - frac(s), 6); return Qual(De(Ce(u) / (1 + .5 * (t < .5 ? l : 4 - l))), t); }
float3 Faz(float2 u) { return FilmaCor(u, .045); }

//# ZoomSatelite
float3 Cena(float2 u, float t) { float k = Pico(t, 1); k = Su(k); return Qual(De(Gi(Ce(u), As(t, 1.8) * PI) * pow(6.5, k)), t); }
float3 Faz(float2 u) { return Filma(u, .03); }

//# ZoomBlocos
float3 Cena(float2 u, float t) { float2 g = float2(round(ratio * 5), 5), i = floor(u * g), c = Ce((i + .5) / g); float d = length(c) * .22 + Hs(i + 7) * .14, x = saturate((t - d * .9) / .62); float2 p = Ce(u); float z = x < .5 ? 1 + 1.6 * Ida(x, 2.6) : 1 + 1.6 * Vem(x, 2.6); return Qual(De(c + (p - c) / z), x) * (1 - .22 * Pico(x, 1)); }
float3 Faz(float2 u) { return Filma(u, .05); }

//# LumaLuzes
float3 Cena(float2 u, float t) { return 0; }
float3 Faz(float2 u) { float3 a = Sai(u), b = Ent(u); float l = 0; [loop] for (int i = 0; i < 12; i++) { float q = i * 2.399963, r = sqrt((i + gr) / 12) * .012; l += Lu(Sai(u + r * float2(cos(q), sin(q) * ratio))); } l /= 12; float e = lerp(1.18, -.18, progress), m = smoothstep(e - .17, e + .17, l); return saturate(lerp(a, b, m) + m * (1 - m) * 1.1 * Pico(progress, .5) * (.3 + a)); }

//# LumaSombras
float3 Cena(float2 u, float t) { return 0; }
float3 Faz(float2 u) { float3 a = Sai(u), b = Ent(u); float l = 0; [loop] for (int i = 0; i < 12; i++) { float q = i * 2.399963, r = sqrt((i + gr) / 12) * .012; l += Lu(Sai(u + r * float2(cos(q), sin(q) * ratio))); } l /= 12; float e = lerp(-.18, 1.18, progress), m = 1 - smoothstep(e - .17, e + .17, l); return lerp(a, b, m) * (1 - 1.6 * m * (1 - m) * Pico(progress, .5)); }

//# PainelDiagonal
float3 Cena(float2 u, float t) { float2 p = Ce(u), d = normalize(float2(.34, 1)), n = float2(d.y, -d.x); float s = dot(p, n), i = floor(s / (ratio * .235) + .5), x = saturate((t - (i + 3) * .055) / .67), e = Su(x), L = 1.25, w = (gmod(i, 2.0) < 1 ? 1 : -1); float2 a = p + d * w * e * L, b = p - d * w * (1 - e) * L; float f = dot(p, d) * w + e * L; float3 k; [branch] if (f < L * .5) k = Sai(De(a)); else k = Ent(De(b)); return x <= 0 ? Sai(u) : x >= 1 ? Ent(u) : k; }
float3 Faz(float2 u) { return Filma(u, .05); }

//# Prisma
float3 Cena(float2 u, float t) { float2 p = Ce(u); float k = Pico(t, 1), r = length(p), a = atan2(p.y, p.x) + As(t, 2) * 2.4, s = PI / 3; a = abs(gmod(a, s) - s * .5); float2 q = float2(cos(a), sin(a)) * r; return lerp(Qual(De(p / (1 + .35 * k)), t), Qual(De(q * (1.15 - .4 * k) + float2(-.16, -.03)), t), smoothstep(.18, .62, k)); }
float3 Faz(float2 u) { return FilmaCor(u, .04); }

//# DuplaExposicao
float3 Cena(float2 u, float t) { return 0; }
float3 Faz(float2 u) { float t = progress; float2 p = Ce(u); float3 a = Sai(De(p / (1 + .16 * t) + float2(.03 * t, 0))) * (1 - smoothstep(.42, 1, t)), b = Ent(De(p / (1 + .16 * (1 - t)) - float2(.03 * (1 - t), 0))) * smoothstep(0, .58, t); return 1 - (1 - a) * (1 - b); }
