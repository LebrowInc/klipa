// Passa as transições do gl-transitions (GLSL, licença MIT) para o HLSL que a placa do Windows entende.
// Uso: node ferramentas/transicoes.js <gl-transitions.json> <pasta de saída> [nomes...]
// Só é preciso rodar de novo para trazer transições novas; o resultado fica em src/transicoes.
const fs = require('fs'), path = require('path');
const FT = { vec2: 2, vec3: 3, vec4: 4 }, IT = { ivec2: 2, ivec3: 3, ivec4: 4 }, BT = { bvec2: 2, bvec3: 3, bvec4: 4 }, UT = { uvec2: 2, uvec3: 3, uvec4: 4 }, MT = { mat2: 2, mat3: 3, mat4: 4, mat2x2: 2, mat3x3: 3, mat4x4: 4 };
const H = {}; for (const [k, n] of Object.entries(FT)) H[k] = 'float' + n; for (const [k, n] of Object.entries(IT)) H[k] = 'int' + n; for (const [k, n] of Object.entries(BT)) H[k] = 'bool' + n; for (const [k, n] of Object.entries(UT)) H[k] = 'uint' + n; for (const [k, n] of Object.entries(MT)) H[k] = `float${n}x${n}`;
for (const k of ['float', 'int', 'bool', 'uint', 'void']) H[k] = k;
const dim = t => FT[t] || IT[t] || BT[t] || UT[t] || 1, isM = t => t in MT, isV = t => t in FT || t in IT || t in BT || t in UT;
const el = t => t in FT || isM(t) ? 'float' : t in IT ? 'int' : t in BT ? 'bool' : t in UT ? 'uint' : t, vec = (e, n) => n === 1 ? e : ({ float: 'vec', int: 'ivec', bool: 'bvec', uint: 'uvec' })[e] + n;
const BAD = new Set('line point linear sample sampler texture pass triangle half fixed double matrix vector string technique row_major column_major noise saturate lerp frac rsqrt mad lit dst fmod log10 ddx ddy mul clip rcp asfloat asint asuint tex2D f16tof32 sincos isnan isinf isfinite register packoffset cbuffer export groupshared interface class namespace private public protected this template typename using virtual static extern shared volatile lineadj triangleadj nointerpolation centroid noperspective precise snorm unorm min16float dword compile compile_fragment discard inline asm auto case catch char const_cast default delete dynamic_cast enum explicit friend goto long mutable new operator reinterpret_cast short signed sizeof static_cast throw try typedef union unsigned in out inout T V c t0 t1 t2 sm VS H D3DCOLORtoUBYTE4 transpose any all length distance abs ceil step'.split(' '));
const KEEP = new Set('any all length distance abs ceil step transpose'.split(' '));

function lex(src) {
  const mac = {}, out = []; src = src.replace(/\/\*[\s\S]*?\*\//g, ' ').replace(/\\\n/g, ' '); const st = [];
  const re = /\s*(?:([A-Za-z_]\w*)|((?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?[fFuU]?|0x[0-9a-fA-F]+)|(<<=|>>=|\+\+|--|&&|\|\||\^\^|[-+*\/%<>=!&|^]=|<<|>>|[-+*\/%<>=!&|^~?:;,.(){}\[\]]))/y;
  const toks = s => { const r = []; re.lastIndex = 0; let m; while (re.lastIndex < s.length) { const at = re.lastIndex; m = re.exec(s); if (!m) { if (/^\s*$/.test(s.slice(at))) break; throw Error('símbolo: ' + s.slice(at, at + 20)); } r.push(m[1] ? { k: 'id', v: m[1] } : m[2] ? { k: 'num', v: m[2] } : { k: 'op', v: m[3] }); } return r; };
  const grow = (ts, hide) => { const r = []; for (let i = 0; i < ts.length; i++) { const t = ts[i], d = t.k === 'id' && mac[t.v]; if (!d || hide.has(t.v)) { r.push(t); continue; } const h = new Set(hide); h.add(t.v); if (!d.args) { r.push(...grow(d.body, h)); continue; } if (!ts[i + 1] || ts[i + 1].v !== '(') { r.push(t); continue; } let dep = 0, a = [[]]; for (i++; i < ts.length; i++) { const x = ts[i]; if (x.v === '(' && dep++ === 0) continue; if (x.v === ')' && --dep === 0) break; if (x.v === ',' && dep === 1) a.push([]); else a[a.length - 1].push(x); } const b = []; for (const x of d.body) { const n = d.args.indexOf(x.v); if (n >= 0) b.push(...grow(a[n], hide)); else b.push(x); } r.push(...grow(b, h)); } return r; };
  let buf = ''; const flush = () => { if (buf.trim()) out.push(...grow(toks(buf), new Set())); buf = ''; };
  for (let l of src.split('\n')) { l = l.replace(/\/\/.*$/, ''); const m = /^\s*#\s*(\w+)\s*(.*)$/.exec(l); if (m) { flush(); const [, d, r] = m; if (d === 'ifdef') st.push(r.trim() === 'GL_ES' || r.trim() in mac); else if (d === 'ifndef') st.push(!(r.trim() in mac)); else if (d === 'if') st.push(/^\s*(1|defined\(GL_ES\))/.test(r)); else if (d === 'else') st.push(!st.pop()); else if (d === 'endif') st.pop(); else if (st.every(x => x) && d === 'define') { const f = /^(\w+)\(([^)]*)\)\s*(.*)$/.exec(r), o = /^(\w+)\s*(.*)$/.exec(r); if (f) mac[f[1]] = { args: f[2].split(',').map(s => s.trim()), body: toks(f[3]) }; else mac[o[1]] = { body: toks(o[2]) }; } continue; } if (st.every(x => x)) buf += l + '\n'; }
  flush(); return out;
}

function convert(t) {
  const k = lex(t.glsl); let i = 0; const structs = {}, fn = { getFromColor: [{ a: ['vec2'], r: 'vec4' }], getToColor: [{ a: ['vec2'], r: 'vec4' }] }, scopes = [{ progress: 'float', ratio: 'float' }]; const out = []; let ind = '';
  const nm = s => BAD.has(s) ? s + '_' : s, peek = (n = 0) => k[i + n] || { v: '', k: 'fim' }, is = v => peek().v === v, eat = v => { if (!is(v)) throw Error(`esperava "${v}" e veio "${peek().v}" perto de ${k.slice(Math.max(0, i - 6), i + 4).map(x => x.v).join(' ')}`); return k[i++]; }, opt = v => is(v) && !!k[i++];
  const type = s => s in H || s in structs, look = n => { for (let q = scopes.length - 1; q >= 0; q--) if (n in scopes[q]) return scopes[q][n]; return null; }, ali = n => { for (let q = scopes.length - 1; q >= 0; q--) if (n in scopes[q]) return scopes[q]['@' + n] || nm(n); return nm(n); }, ht = s => H[s] || nm(s);
  const cast = (e, ty) => e.t === ty ? e.s : `(${ht(ty)})(${e.s})`;
  const wide = a => { let e = 'int', n = 1; for (const x of a) { if (el(x.t) !== 'int') e = el(x.t); n = Math.max(n, dim(x.t)); } if (a.some(x => el(x.t) === 'float')) e = 'float'; return vec(e, n); };
  const PREC = { '||': 1, '^^': 2, '&&': 3, '|': 4, '^': 5, '&': 6, '==': 7, '!=': 7, '<': 8, '>': 8, '<=': 8, '>=': 8, '<<': 9, '>>': 9, '+': 10, '-': 10, '*': 11, '/': 11, '%': 11 }, ASG = new Set(['=', '+=', '-=', '*=', '/=', '%=', '|=', '&=', '^=', '<<=', '>>=']);
  function args() { eat('('); const a = []; if (!is(')')) do a.push(assign()); while (opt(',')); eat(')'); return a; }
  function ctor(ty) {
    const a = args(), n = dim(ty); if (isM(ty)) { const m = MT[ty]; if (a.length === 1 && dim(a[0].t) === 1 && !isM(a[0].t)) return { t: ty, s: `(${H[ty]})(${Array.from({ length: m * m }, (_, q) => q % (m + 1) ? '0' : a[0].s).join(', ')})`.replace(/^\((float\dx\d)\)/, '$1') }; if (a.length === 1) return { t: ty, s: `(${H[ty]})(${a[0].s})` }; return { t: ty, s: `${H[ty]}(${a.map(x => x.s).join(', ')})` }; }
    if (ty in structs) return { t: ty, s: `mk_${nm(ty)}(${a.map(x => x.s).join(', ')})` }; if (a.length === 1) return { t: ty, s: `((${H[ty]})(${a[0].s}))` };
    let left = n; const p = a.map(x => { const d = isM(x.t) ? 99 : dim(x.t); const r = d > left ? `(${x.s}).${'xyzw'.slice(0, left)}` : x.s; left -= Math.min(d, left); return r; }); if (left > 0) throw Error('faltam números em ' + ty); return { t: ty, s: `${H[ty]}(${p.join(', ')})` };
  }
  const CMP = { lessThan: '<', lessThanEqual: '<=', greaterThan: '>', greaterThanEqual: '>=', equal: '==', notEqual: '!=' }, SAME = new Set('sin cos tan asin acos atan sinh cosh tanh exp log exp2 log2 sqrt inversesqrt abs sign floor ceil fract round trunc roundEven radians degrees normalize dFdx dFdy fwidth'.split(' ')), MANY = new Set('min max clamp pow step smoothstep mix mod'.split(' ')), REN = { fract: 'frac', inversesqrt: 'rsqrt', dFdx: 'ddx', dFdy: 'ddy', roundEven: 'round', mix: 'lerp', mod: 'gmod' };
  function call(n) {
    const a = args(); if (n in fn) { const f = fn[n].find(f => f.a.length === a.length && f.a.every((x, q) => x === a[q].t)) || fn[n].find(f => f.a.length === a.length); if (!f) throw Error('função ' + n); return { t: f.r, s: `${n === 'getFromColor' || n === 'getToColor' ? n : nm(n)}(${a.map(x => x.s).join(', ')})` }; }
    if (n in CMP) return { t: vec('bool', dim(a[0].t)), s: `((${a[0].s}) ${CMP[n]} (${a[1].s}))` }; if (n === 'not') return { t: a[0].t, s: `(!(${a[0].s}))` }; if (n === 'any' || n === 'all') return { t: 'bool', s: `${n}(${a[0].s})` };
    if (n === 'atan' && a.length === 2) { const w = wide(a); return { t: w, s: `atan2(${a.map(x => cast(x, w)).join(', ')})` }; }
    if (SAME.has(n)) { const w = el(a[0].t) === 'int' && n !== 'abs' && n !== 'sign' ? vec('float', dim(a[0].t)) : a[0].t; const s = `${REN[n] || n}(${cast(a[0], w)})`; return { t: w, s: n === 'sign' ? `((${H[w]})${s})` : s }; }
    if (MANY.has(n)) { const w = wide(a); if (n === 'mix' && el(a[2].t) === 'bool') return { t: a[0].t, s: `((${a[2].s}) ? (${a[1].s}) : (${a[0].s}))` }; const z = n === 'pow' || n === 'smoothstep' || n === 'mix' || n === 'mod' || n === 'step' ? vec('float', dim(w)) : w; return { t: z, s: `${REN[n] || n}(${a.map(x => cast(x, z)).join(', ')})` }; }
    if (n === 'length' || n === 'distance' || n === 'dot') return { t: 'float', s: `${n}(${a.map(x => x.s).join(', ')})` }; if (n === 'cross' || n === 'reflect' || n === 'refract' || n === 'faceforward') return { t: a[0].t, s: `${n}(${a.map(x => x.s).join(', ')})` };
    if (n === 'transpose') return { t: a[0].t, s: `transpose(${a[0].s})` }; if (n === 'determinant') return { t: 'float', s: `determinant(${a[0].s})` }; if (n === 'isnan' || n === 'isinf') return { t: vec('bool', dim(a[0].t)), s: `${n}(${a[0].s})` };
    throw Error('não conheço a função ' + n);
  }
  function prim() {
    const t = k[i++]; if (t.v === '(') { const e = expr(); eat(')'); return { t: e.t, s: `(${e.s})` }; } if (t.k === 'num') { const f = /[.eE]/.test(t.v) && !/^0x/.test(t.v); let v = t.v.replace(/[fF]$/, ''); if (f) { if (/^\./.test(v)) v = '0' + v; v = v.replace(/\.(?=$|[eE])/, '.0'); } return { t: f ? 'float' : /[uU]$/.test(v) ? 'uint' : 'int', s: v }; }
    if (t.v === 'true' || t.v === 'false') return { t: 'bool', s: t.v }; if (t.k !== 'id') throw Error('não esperava ' + t.v); if (type(t.v)) { if (is('[')) { eat('['); while (!is(']')) i++; eat(']'); const a = args(); return { t: t.v + '[]', s: `{ ${a.map(x => x.s).join(', ')} }` }; } return ctor(t.v); } if (is('(')) return call(t.v);
    const ty = look(t.v); if (!ty) throw Error('não conheço ' + t.v); return { t: ty, s: ali(t.v) };
  }
  function post() {
    let e = prim(); for (; ;) {
      if (opt('.')) { const f = k[i++].v; if (e.t.endsWith('[]') && f === 'length') { throw Error('.length()'); } if (e.t in structs) e = { t: structs[e.t].find(x => x.n === f).t, s: `${e.s}.${nm(f)}` }; else { const m = f.replace(/[stpq]/g, c => 'xyzw'['stpq'.indexOf(c)]); if (!isV(e.t)) throw Error('campo ' + f + ' em ' + e.t); e = { t: vec(el(e.t), m.length), s: `${e.s}.${m}` }; } }
      else if (opt('[')) { const x = expr(); eat(']'); e = { t: e.t.endsWith('[]') ? e.t.slice(0, -2) : isM(e.t) ? 'vec' + MT[e.t] : el(e.t), s: `${e.s}[${x.s}]` }; } else if (is('++') || is('--')) e = { t: e.t, s: e.s + k[i++].v }; else return e;
    }
  }
  function un() { if (is('-') || is('+') || is('!') || is('~') || is('++') || is('--')) { const o = k[i++].v, e = un(); return { t: e.t, s: o + (e.s[0] === o[0] ? ' ' : '') + e.s }; } return post(); }
  function bin(p) {
    let a = un(); for (; ;) {
      const o = peek().v, q = PREC[o]; if (peek().k !== 'op' || !q || q < p) return a; i++; const b = bin(q + 1);
      if (o === '*' && (isM(a.t) || isM(b.t)) && (isM(a.t) ? isM(b.t) || isV(b.t) : isV(a.t))) a = { t: isM(a.t) && isM(b.t) ? a.t : isM(a.t) ? b.t : a.t, s: `mul(${b.s}, ${a.s})` };
      else if (o === '^^') a = { t: 'bool', s: `((${a.s}) != (${b.s}))` }; else if (q === 7) a = { t: 'bool', s: isV(a.t) || isV(b.t) ? `${o === '==' ? 'all' : 'any'}((${a.s}) ${o} (${b.s}))` : `${a.s} ${o} ${b.s}` }; else if (q === 8 || q <= 3) a = { t: 'bool', s: `${a.s} ${o} ${b.s}` };
      else { const ty = isM(a.t) ? a.t : isM(b.t) ? b.t : wide([a, b]); a = { t: ty, s: `${a.s} ${o} ${b.s}` }; }
    }
  }
  function tern() { const e = bin(1); if (!opt('?')) return e; const a = assign(); eat(':'); const b = assign(); return { t: a.t, s: `${e.s} ? ${a.s} : ${b.s}` }; }
  function assign() { const a = tern(); if (ASG.has(peek().v)) { const o = k[i++].v, b = assign(); if (o === '*=' && isM(b.t)) return { t: a.t, s: `${a.s} = mul(${b.s}, ${a.s})` }; return { t: a.t, s: `${a.s} ${o} ${b.s}` }; } return a; }
  function expr() { let a = assign(); while (opt(',')) { const b = assign(); a = { t: b.t, s: `${a.s}, ${b.s}` }; } return a; }
  function decl(global, uni) {
    let konst = false; while (is('const') || is('highp') || is('mediump') || is('lowp')) konst = k[i++].v === 'const' || konst; let ty = k[i++].v; if (!type(ty)) throw Error('tipo ' + ty); let arr0 = ''; if (is('[')) { eat('['); arr0 = `[${is(']') ? '' : expr().s}]`; eat(']'); } const l = [];
    do { const n = k[i++].v; let arr = arr0, ini = null; if (is('[')) { eat('['); arr = `[${is(']') ? '' : expr().s}]`; eat(']'); } if (opt('=')) { ini = assign(); } const again = !global && look(n); /* local com o nome de um de fora: no HLSL o de dentro já valeria no próprio valor inicial */ scopes[scopes.length - 1][n] = ty + (arr ? '[]' : ''); const as = again ? nm(n) + '_l' : nm(n); if (again) scopes[scopes.length - 1]['@' + n] = as; let s = ini ? ini.s : null; if (arr === '[]') arr = `[${s.split(',').length}]`; if (uni) s = lit(ty, t.defaultParams[n]); else if (!s && !arr) s = isM(ty) || isV(ty) || ty in structs ? `(${ht(ty)})0` : ty === 'bool' ? 'false' : '0'; l.push(`${as}${arr}${s ? ' = ' + s : ''}`); } while (opt(',')); eat(';'); return `${global ? (konst || uni ? 'static const ' : 'static ') : konst ? 'const ' : ''}${ht(ty)} ${l.join(', ')};`;
  }
  const f1 = v => typeof v === 'boolean' ? String(v) : Number.isInteger(v) ? v + '.0' : String(v); const lit = (ty, v) => { if (v === undefined) throw Error('sem valor padrão'); if (ty === 'int' || ty === 'bool') return String(v); if (ty === 'float') return f1(v); const e = el(ty) === 'float' ? f1 : String; return `${H[ty]}(${v.map(e).join(', ')})`; };
  const isDecl = () => is('const') || is('highp') || is('mediump') || is('lowp') || (peek().k === 'id' && type(peek().v) && (peek(1).k === 'id' || peek(1).v === '[' && !['(', '.'].includes(peek(4).v)));
  function stmt() {
    const o = s => out.push(ind + s); if (is('{')) { eat('{'); o('{'); block(); o('}'); return; } if (opt(';')) return;
    if (is('if')) { i++; eat('('); const e = expr(); eat(')'); o(`if (${e.s})`); sub(); if (opt('else')) { o('else'); sub(); } return; }
    if (is('for')) { i++; eat('('); scopes.push({}); const a = is(';') ? (eat(';'), ';') : isDecl() ? decl(false) : (() => { const e = expr(); eat(';'); return e.s + ';'; })(); const b = is(';') ? '' : expr().s; eat(';'); const c = is(')') ? '' : expr().s; eat(')'); o(`for (${a} ${b}; ${c})`); sub(); scopes.pop(); return; }
    if (is('while')) { i++; eat('('); const e = expr(); eat(')'); o(`while (${e.s})`); sub(); return; } if (is('do')) { i++; o('do'); sub(); eat('while'); eat('('); const e = expr(); eat(')'); eat(';'); o(`while (${e.s});`); return; }
    if (is('return')) { i++; if (opt(';')) { o('return;'); return; } const e = expr(); eat(';'); o(`return ${e.s};`); return; } if (is('break') || is('continue')) { o(k[i++].v + ';'); eat(';'); return; } if (isDecl()) { o(decl(false)); return; } const e = expr(); eat(';'); o(e.s + ';');
  }
  function sub() { if (is('{')) return stmt(); out.push(ind + '{'); const w = ind; ind += '    '; scopes.push({}); stmt(); scopes.pop(); ind = w; out.push(ind + '}'); }
  function block() { const w = ind; ind += '    '; scopes.push({}); while (!is('}')) stmt(); eat('}'); scopes.pop(); ind = w; }
  while (i < k.length) {
    if (is('precision')) { while (!opt(';')) i++; continue; } if (opt(';')) continue;
    if (is('uniform')) { i++; if (is('sampler2D')) throw Error('precisa de outra imagem'); while (['highp', 'mediump', 'lowp'].includes(peek().v)) i++; out.push(decl(true, true)); continue; }
    if (is('struct')) { i++; const n = k[i++].v; eat('{'); const f = []; while (!opt('}')) { const ty = k[i++].v; do { f.push({ t: ty, n: k[i++].v }); } while (opt(',')); eat(';'); } eat(';'); structs[n] = f; out.push(`struct ${nm(n)} { ${f.map(x => `${ht(x.t)} ${nm(x.n)};`).join(' ')} };`, `${nm(n)} mk_${nm(n)}(${f.map((x, q) => `${ht(x.t)} a${q}`).join(', ')}) { ${nm(n)} r; ${f.map((x, q) => `r.${nm(x.n)} = a${q};`).join(' ')} return r; }`); continue; }
    let j = i; while (['const', 'highp', 'mediump', 'lowp'].includes(peek(j - i).v)) j++; if (k[j + 2] && k[j + 2].v === '(' && type(k[j].v)) {
      i = j; const r = k[i++].v, n = k[i++].v; eat('('); const p = [], sc = {}; if (is('void')) i++; while (!is(')')) { let q = ''; while (['in', 'out', 'inout', 'const', 'highp', 'mediump', 'lowp'].includes(peek().v)) { const w = k[i++].v; if (w === 'out' || w === 'inout') q = w + ' '; } const ty = k[i++].v; let nn = '', arr = ''; if (is('[')) { eat('['); arr = `[${expr().s}]`; eat(']'); } if (peek().k === 'id') nn = k[i++].v; if (is('[')) { eat('['); arr = `[${expr().s}]`; eat(']'); } p.push({ q, ty, nn, arr }); sc[nn] = ty + (arr ? '[]' : ''); if (!opt(',')) break; } eat(')');
      (fn[n] = Object.hasOwn(fn, n) ? fn[n] : []).push({ a: p.map(x => x.ty), r }); const head = `${ht(r)} ${nm(n)}(${p.map(x => `${x.q}${ht(x.ty)} ${nm(x.nn)}${x.arr}`).join(', ')})`; if (opt(';')) { out.push(head + ';'); continue; } eat('{'); out.push(head, '{'); scopes.push(sc); block(); scopes.pop(); out.push('}'); continue;
    } out.push(decl(true));
  }
  if (!fn.transition) throw Error('sem transition()'); const who = String(t.author || '').replace(/\s+/g, ' ').trim();
  return `// ${t.name}, de ${who || 'autor não informado'}. Coleção gl-transitions, licença ${t.license}. Passada para HLSL por ferramentas/transicoes.js.\n` + out.join('\n') + '\n';
}
module.exports = { convert };
if (require.main === module) {
  const [, , json, to, ...names] = process.argv, all = JSON.parse(fs.readFileSync(json, 'utf8')); fs.mkdirSync(to, { recursive: true }); let ok = 0; for (const t of all) { if (names.length && !names.includes(t.name)) continue; try { fs.writeFileSync(path.join(to, t.name + '.hlsl'), convert(t)); ok++; } catch (e) { console.log(t.name + ': ' + e.message); } } console.log(ok + ' convertidas'); for (const n of names) if (!all.some(t => t.name === n)) console.log('não existe: ' + n);
}
