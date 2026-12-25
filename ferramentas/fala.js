// Monta o pacote do reconhecedor de fala do Klipa a partir do Parakeet TDT 0.6B v3, da NVIDIA (CC BY 4.0).
// Uso: node ferramentas/fala.js <pasta com encoder*.onnx, decoder_joint-model.onnx e vocab.txt> <saída> [bits=8] [bloco=64]
// Só rearruma e comprime os números do modelo. O programa que roda a rede é o src/Fala.cs.
const fs = require('fs'), path = require('path');

// ---------- leitor mínimo de ONNX (protobuf) ----------
function R(b, s, e) { this.b = b; this.p = s; this.e = e }
R.prototype.v = function () { let r = 0n, k = 0n, c; do { c = this.b[this.p++]; r |= BigInt(c & 127) << k; k += 7n } while (c & 128); return Number(BigInt.asIntN(64, r)) };
R.prototype.each = function (f) { while (this.p < this.e) { const t = this.v(), n = Math.floor(t / 8), w = t & 7; if (w === 0) f(n, this.v()); else if (w === 2) { const l = this.v(), s = this.p; this.p += l; f(n, new R(this.b, s, s + l)) } else if (w === 5) { f(n, this.b.readFloatLE(this.p)); this.p += 4 } else if (w === 1) { f(n, this.b.readDoubleLE(this.p)); this.p += 8 } else throw Error('protobuf ' + w) } };
const txt = r => r.b.toString('utf8', r.p, r.e), nums = r => { if (!(r instanceof R)) return [r]; const o = []; while (r.p < r.e) o.push(r.v()); return o };
function tensor(r) { const t = { dims: [], ext: {} }; r.each((n, v) => { if (n === 1) t.dims.push(...nums(v)); else if (n === 2) t.type = v; else if (n === 8) t.name = txt(v); else if (n === 9) t.raw = v.b.subarray(v.p, v.e); else if (n === 4 || n === 5) t.odd = true; else if (n === 13) { let k, x; v.each((a, b) => { if (a === 1) k = txt(b); else x = txt(b) }); t.ext[k] = x } }); return t }
function abre(f) { const b = fs.readFileSync(f), g = { nodes: [], init: {}, dir: path.dirname(f) }; new R(b, 0, b.length).each((n, v) => { if (n === 7) v.each((m, w) => { if (m === 1) { const d = { i: [] }; w.each((q, z) => { if (q === 1) d.i.push(txt(z)); else if (q === 2) d.o = d.o || txt(z); else if (q === 3) d.name = txt(z); else if (q === 4) d.op = txt(z) }); g.nodes.push(d) } else if (m === 5) { const t = tensor(w); g.init[t.name] = t } }) }); return g }
function valores(g, t) {
  let b = t.raw; if (t.ext.location) { const n = +t.ext.length, h = fs.openSync(path.join(g.dir, path.basename(t.ext.location)), 'r'); b = Buffer.alloc(n); fs.readSync(h, b, 0, n, +(t.ext.offset || 0)); fs.closeSync(h) }
  if (t.odd || !b) throw Error('peso guardado de outro jeito: ' + t.name); const n = t.dims.reduce((x, y) => x * y, 1), a = b.buffer.slice(b.byteOffset, b.byteOffset + b.length);
  const o = t.type === 1 ? new Float32Array(a) : t.type === 10 ? Float32Array.from(new Float16Array(a)) : null; if (!o || o.length !== n) throw Error('tipo ' + t.type + ' em ' + t.name); return o
}

// ---------- pesos com nomes simples ----------
const [, , de, para, B, L] = process.argv, bits = +(B || 8), bloco = +(L || 64), pesos = [], arq = fs.readdirSync(de).find(x => /^encoder.*\.onnx$/.test(x));
// Uma das exportações perdeu os nomes das camadas e só guardou a ordem.
const linear = ['feed_forward1.linear1', 'feed_forward1.linear2', 'self_attn.linear_q', 'self_attn.linear_k', 'self_attn.linear_v', 'self_attn.linear_pos', 'self_attn.linear_out', 'feed_forward2.linear1', 'feed_forward2.linear2'], norma = ['norm_feed_forward1', 'norm_self_att', 'norm_conv', 'norm_feed_forward2', 'norm_out'];
function nomeia(n, w) {
  let m = /^node_(linear|layer_norm|conv2d|Conv|MatMul)(?:_(\d+))?$/.exec(n); if (!m) return n; const k = +(m[2] || 0), l = (i, x) => 'layers.' + i + '.' + x;
  return m[1] === 'linear' ? l(Math.floor((k - 1) / 9), linear[(k - 1) % 9]) : m[1] === 'layer_norm' ? l(Math.floor(k / 5), norma[k % 5]) : m[1] === 'conv2d' ? 'pre_encode.conv.conv.' + [0, 2, 3, 5, 6][k] : m[1] === 'MatMul' ? 'pre_encode.out' : k >= 3576 ? l(k - 3576, 'conv.depthwise_conv') : l(Math.floor((k - 3274) / 13), 'conv.pointwise_conv' + (w === 2048 ? 1 : 2))
}
function junta(g) {
  for (const n of g.nodes) if (n.op === 'Cast' && g.init[n.i[0]]) { g.init[n.o] = g.init[n.i[0]]; n.i = [] } // peso guardado com metade da precisão
  for (const n of g.nodes) {
    const com = n.i.map((x, k) => [k, g.init[x]]).filter(x => x[1] && (x[1].type === 1 || x[1].type === 10) && x[1].dims.length); if (!com.length) continue;
    let base = (n.name || '').replace(/^\/(encoder\/)?/, '').replace(/\/[^/]*$/, '').replace(/\//g, '.'); base = nomeia(base, com[0][1].dims[0]);
    com.forEach(([k, t], j) => {
      if (/^node_slice/.test(base)) return; // a tabela de posições o Klipa calcula
      const seu = t.name.replace(/^encoder\./, ''); let nome = n.op === 'Add' || n.op === 'Gather' ? seu : base + '.' + (n.op === 'LSTM' ? (n.name.endsWith('_1') ? 'b' : 'a') + 'WRB'[k - 1] : k === 0 || n.op === 'MatMul' || j === 0 ? 'w' : 'b'), d = t.dims.slice(), v = valores(g, t);
      if (/pointwise_conv/.test(nome)) { const [o, i] = d, x = new Float32Array(o * i); for (let a = 0; a < o; a++) for (let b = 0; b < i; b++) x[b * o + a] = v[a * i + b]; v = x; d = [i, o] } // vira multiplicação de matriz
      pesos.push({ nome, d, v })
    })
  }
}
junta(abre(path.join(de, arq))); junta(abre(path.join(de, 'decoder_joint-model.onnx')));
const visto = {}; for (const p of pesos) { if (visto[p.nome]) throw Error('repetido ' + p.nome); visto[p.nome] = 1 }

// ---------- compressão: cada bloco de números divide uma escala ----------
const f16 = a => Buffer.from(Float16Array.from(a).buffer);
function comprime(v) {
  const top = 1 << (bits - 1), nb = Math.ceil(v.length / bloco), esc = new Float32Array(nb), q = new Uint8Array(v.length); let erro = 0, total = 0;
  for (let b = 0; b < nb; b++) {
    const s = b * bloco, e = Math.min(v.length, s + bloco); let pico = 0; for (let i = s; i < e; i++) if (Math.abs(v[i]) > Math.abs(pico)) pico = v[i];
    let melhor = 0, me = Infinity; const passos = bits >= 8 ? 1 : 12; for (let k = 0; k < passos && pico; k++) { const c = Math.fround(new Float16Array([-pico / top * (1 - k * .02)])[0]); if (!c) continue; let x = 0; for (let i = s; i < e; i++) { const r = Math.max(-top, Math.min(top - 1, Math.round(v[i] / c))), d = v[i] - r * c; x += d * d } if (x < me) { me = x; melhor = c } }
    esc[b] = melhor; for (let i = s; i < e; i++) { const r = melhor ? Math.max(-top, Math.min(top - 1, Math.round(v[i] / melhor))) : 0; q[i] = r + top; const d = v[i] - r * melhor; erro += d * d; total += v[i] * v[i] }
  }
  let dados = Buffer.from(q.buffer); if (bits < 8) { dados = Buffer.alloc(Math.ceil(v.length * bits / 8)); let ac = 0, n = 0, o = 0; for (let i = 0; i < q.length; i++) { ac |= q[i] << n; n += bits; while (n >= 8) { dados[o++] = ac & 255; ac >>>= 8; n -= 8 } } if (n) dados[o++] = ac & 255 }
  return { dados: Buffer.concat([f16(esc), dados]), ruido: 10 * Math.log10(total / erro) }
}
const sai = fs.openSync(para, 'w'), lista = []; let pos = 0, pior = 999; const grava = [];
for (const p of pesos) { const grande = p.d.length === 2 && p.v.length >= 500000 && bits < 16 && /^(layers|pre_encode)/.test(p.nome); let b; if (grande) { const c = comprime(p.v); b = c.dados; pior = Math.min(pior, c.ruido) } else b = f16(p.v); lista.push({ n: p.nome, d: p.d, k: grande ? bits : 16, o: pos, l: b.length }); grava.push(b); pos += b.length }
const vocab = fs.readFileSync(path.join(de, 'vocab.txt'), 'utf8').split('\n').filter(Boolean).map(l => l.slice(0, l.lastIndexOf(' ')));
const cabeca = Buffer.from(JSON.stringify({ versao: 1, bloco, vocab, pesos: lista })), ini = Buffer.alloc(12); ini.write('KLFALA1\n', 0, 'latin1'); ini.writeInt32LE(cabeca.length, 8);
for (const b of [ini, cabeca, ...grava]) fs.writeSync(sai, b); fs.closeSync(sai);
console.log(para, pesos.length, 'pesos', (fs.statSync(para).size / 1e6).toFixed(0), 'MB', 'sinal/ruído pior', pior.toFixed(1), 'dB'); if (process.env.LISTA) console.log(lista.filter(x => !/^layers\.([1-9])/.test(x.n) || /^layers\.23\.conv/.test(x.n)).map(x => x.n + ' ' + x.d.join('x') + ' ' + x.k).join('\n'));
