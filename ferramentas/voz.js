// Monta voz/voz.bin: os pesos da DeepFilterNet3 em meia precisão, com nomes curtos. O desenho da rede fica em src/Voz.cs.
// Uso: node ferramentas/voz.js pasta-com-enc.onnx-erb_dec.onnx-df_dec.onnx
// Os três arquivos vêm de https://github.com/Rikorose/DeepFilterNet (models/DeepFilterNet3_onnx.tar.gz), licença MIT ou Apache 2.0.
const fs = require('fs'), path = require('path');
// ---- leitor mínimo de ONNX (protobuf) ----
function read(b) {
  let p = 0; const o = [], int = () => { let s = 0n, r = 0n; for (;;) { const x = b[p++]; r |= BigInt(x & 127) << s; if (!(x & 128)) return r; s += 7n; } };
  while (p < b.length) { const k = Number(int()), w = k & 7; let v; if (w === 0) v = int(); else if (w === 2) { const n = Number(int()); v = b.subarray(p, p + n); p += n; } else { v = b.subarray(p, p + (w === 5 ? 4 : 8)); p += v.length; } o.push([k >>> 3, v, w]); }
  return o;
}
const all = (m, f) => m.filter(x => x[0] === f).map(x => x[1]), str = v => v ? Buffer.from(v).toString() : '';
function ints(m, f) { const r = []; for (const [k, v, w] of m) if (k === f) { if (w === 0) r.push(Number(v)); else for (const [, x] of read(Buffer.concat([...split(v)].map(q => Buffer.concat([Buffer.from([8]), q]))))) r.push(Number(x)); } return r; }
function* split(b) { let a = 0; for (let i = 0; i < b.length; i++) if (!(b[i] & 128)) { yield b.subarray(a, i + 1); a = i + 1; } }
function tensor(b) { const m = read(b); let raw = all(m, 9)[0]; if (!raw) { const f = m.filter(x => x[0] === 4); raw = Buffer.concat(f.map(x => x[1])); } raw = Buffer.from(raw); return { name: str(all(m, 8)[0]), dims: ints(m, 1), v: new Float32Array(raw.buffer.slice(raw.byteOffset, raw.byteOffset + raw.length)) }; }
function model(file) {
  const g = read(all(read(fs.readFileSync(file)), 7)[0]), t = {}; for (const x of all(g, 5)) { const w = tensor(x); t[w.name] = w; }
  for (const x of all(g, 1)) { const n = read(x); if (str(all(n, 4)[0]) !== 'Constant') continue; for (const a of all(n, 5)) { const v = all(read(a), 5)[0]; if (v && ints(read(v), 2)[0] === 1) t[str(all(n, 2)[0])] = tensor(v); } } return t;
}
function half(f) { const b = Buffer.alloc(4); b.writeFloatLE(f); const u = b.readUInt32LE(), s = u >>> 16 & 0x8000, e = (u >>> 23 & 255) - 112, m = u & 0x7fffff; if (e >= 31) throw new Error('peso grande demais: ' + f); if (e <= 0) { const x = Math.round(Math.abs(f) / 5.9604644775390625e-8); return s | x; } const h = (e << 10 | m >>> 13) + (m >>> 12 & 1 && (m & 0xfff || m >>> 13 & 1) ? 1 : 0); return s | h; }
const gru = (k, a) => [k + '.w', a[0], k + '.r', a[1], k + '.b', a[2]], conv = (k, n) => [k + '.w', 'onnx::Conv_' + n, k + '.b', 'onnx::Conv_' + (n + 1)], emb = (...n) => n.map(x => '/emb_gru/Constant_' + x + '_output_0');
const want = {
  'enc.onnx': [...conv('e0', 282), 'e1.d', 'erb_conv1.0.weight', ...conv('e1', 285), 'e2.d', 'erb_conv2.0.weight', ...conv('e2', 288), 'e3.d', 'erb_conv3.0.weight', ...conv('e3', 291), 'c0.d', 'df_conv0.1.weight', ...conv('c0', 294), 'c1.d', 'df_conv1.0.weight', ...conv('c1', 297), 'ce', 'df_fc_emb.0.weight', 'ei', 'emb_gru.linear_in.0.weight', ...gru('eg', emb(3, 4, 5)), 'eo', 'emb_gru.linear_out.0.weight', 'l.w', 'onnx::MatMul_337', 'l.b', 'lsnr_fc.0.bias'],
  'erb_dec.onnx': ['di', 'emb_gru.linear_in.0.weight', ...gru('dg', emb(3, 4, 5)), ...gru('dh', emb(9, 10, 11)), 'do', 'emb_gru.linear_out.0.weight', ...conv('p3', 288), 't3.d', 'convt3.0.weight', ...conv('t3', 291), ...conv('p2', 294), 't2.d', 'convt2.0.weight', ...conv('t2', 297), ...conv('p1', 300), 't1.d', 'convt1.0.weight', ...conv('t1', 303), ...conv('p0', 306), ...conv('m', 309)],
  'df_dec.onnx': ['fi', 'df_gru.linear_in.0.weight', ...gru('fg', [291, 292, 293].map(x => 'onnx::GRU_' + x)), ...gru('fh', [311, 312, 313].map(x => 'onnx::GRU_' + x)), 'fs', 'df_skip.weight', 'fp.d', 'df_convp.1.weight', ...conv('fp', 268), 'fo', 'df_out.0.weight'],
};
let head = 'KLVOZ1\n'; const body = [];
for (const f in want) { const t = model(path.join(process.argv[2], f)); for (let i = 0; i < want[f].length; i += 2) { const w = t[want[f][i + 1]]; if (!w || w.v.length !== w.dims.reduce((a, b) => a * b, 1)) throw new Error('falta ' + f + ' ' + want[f][i + 1]); head += want[f][i] + ' ' + w.dims.join(' ') + '\n'; const b = Buffer.alloc(w.v.length * 2); w.v.forEach((x, k) => b.writeUInt16LE(half(x), k * 2)); body.push(b); } }
head += '\n'; if (head.length % 2) head = head.replace(/\n\n$/, ' \n\n'); const out = Buffer.concat([Buffer.from(head, 'latin1'), ...body]); fs.writeFileSync(path.join(__dirname, '..', 'voz', 'voz.bin'), out); console.log(body.length + ' pesos, ' + out.length + ' bytes');
