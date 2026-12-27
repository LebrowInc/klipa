// Placa de vídeo: dispositivo Direct3D 11, texturas, shaders e desenho de quadriláteros.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;

namespace Klipa
{
    [StructLayout(LayoutKind.Sequential)]
    public struct TexDesc { public uint W, H, Mips, Array, Format, Samples, Quality, Usage, Bind, Cpu, Misc; }

    public sealed class Tex : IDisposable
    {
        public IntPtr Ptr, Srv, Rtv; public int W, H; public uint Format;
        public void Dispose() { Com.Release(ref Srv); Com.Release(ref Rtv); Com.Release(ref Ptr); }
    }

    public enum Blend { None, Normal, Add, Screen, Multiply }

    public sealed unsafe class Gpu : IDisposable
    {
        public const uint RGBA = 28, BGRA = 87, BGRX = 88;
        public IntPtr Device, Ctx, Manager;
        public bool Hardware; public string Name = "";
        IntPtr vs, sampler, cbuf, query, raster;
        readonly IntPtr[] blends = new IntPtr[5];
        readonly Dictionary<string, IntPtr> ps = new Dictionary<string, IntPtr>();
        static readonly Dictionary<string, byte[]> code = new Dictionary<string, byte[]>();
        static byte[] hlsl;
        public const int ConstCount = 96;

        /// <param name="adapter">Zero para a placa padrão.</param>
        public Gpu(IntPtr adapter, bool useHardware)
        {
            MF.Startup();
            int[] levels = { 0xb100, 0xb000, 0xa100, 0xa000 };
            int lvl, hr = -1;
            if (useHardware)
            {
                // BGRA_SUPPORT | VIDEO_SUPPORT
                hr = Native.D3D11CreateDevice(adapter, adapter == IntPtr.Zero ? 1 : 0, IntPtr.Zero, 0x820, levels, 4, 7, out Device, out lvl, out Ctx);
                if (hr < 0) hr = Native.D3D11CreateDevice(adapter, adapter == IntPtr.Zero ? 1 : 0, IntPtr.Zero, 0x20, levels, 4, 7, out Device, out lvl, out Ctx);
                Hardware = hr >= 0;
            }
            if (hr < 0) // sem placa utilizável: WARP, o rasterizador por processador do Windows
                Com.Check(Native.D3D11CreateDevice(IntPtr.Zero, 5, IntPtr.Zero, 0x20, levels, 4, 7, out Device, out lvl, out Ctx), "Direct3D 11");

            IntPtr mt = Com.Query(Ctx, "9B7E4E00-342C-4106-A19F-4F2704F689F0");
            if (mt == IntPtr.Zero) mt = Com.Query(Device, "9B7E4E00-342C-4106-A19F-4F2704F689F0");
            if (mt != IntPtr.Zero) { Com.Call(mt, 5, Com.N(1)); Com.Release(ref mt); }

            if (Hardware)
            {
                uint tok;
                if (Native.MFCreateDXGIDeviceManager(out tok, out Manager) >= 0 && Com.Call(Manager, 7, (void*)Device, Com.N(tok)) < 0) Com.Release(ref Manager);
            }
            ReadName();
            CreateStates();
        }

        void ReadName()
        {
            IntPtr dx = Com.Query(Device, "54ec77fa-1377-44e6-8c32-88fd5f44c84c"); if (dx == IntPtr.Zero) return;
            IntPtr ad;
            if (Com.Call(dx, 7, &ad) >= 0)
            {
                byte* d = stackalloc byte[304];
                if (Com.Call(ad, 8, d) >= 0) Name = new string((char*)d);
                Com.Release(ref ad);
            }
            Com.Release(ref dx);
        }

        void CreateStates()
        {
            IntPtr p;
            byte[] v = Compile("VS", "vs_4_0");
            fixed (byte* b = v) Com.Check(Com.Call(Device, 12, b, Com.N(v.Length), null, &p), "VertexShader");
            vs = p;

            int* sd = stackalloc int[13];
            for (int i = 0; i < 13; i++) sd[i] = 0;
            sd[0] = 0x15; sd[1] = sd[2] = sd[3] = 3; sd[5] = 1; sd[6] = 1; ((float*)sd)[12] = float.MaxValue;
            Com.Check(Com.Call(Device, 23, sd, &p), "Sampler"); sampler = p;

            uint* bd = stackalloc uint[6];
            bd[0] = ConstCount * 4; bd[1] = 2; bd[2] = 4; bd[3] = 0x10000; bd[4] = 0; bd[5] = 0;
            Com.Check(Com.Call(Device, 3, bd, null, &p), "ConstantBuffer"); cbuf = p;

            uint* qd = stackalloc uint[2]; qd[0] = 0; qd[1] = 0;
            Com.Check(Com.Call(Device, 24, qd, &p), "Query"); query = p;

            int* rd = stackalloc int[10];
            for (int i = 0; i < 10; i++) rd[i] = 0;
            rd[0] = 3; rd[1] = 1; rd[6] = 1;
            Com.Check(Com.Call(Device, 22, rd, &p), "Rasterizer"); raster = p;

            // cor pré-multiplicada; ZERO=1 ONE=2 INV_SRC_COLOR=4 INV_SRC_ALPHA=6 DEST_COLOR=9
            MakeBlend(Blend.Normal, 2, 6); MakeBlend(Blend.Add, 2, 2); MakeBlend(Blend.Screen, 2, 4); MakeBlend(Blend.Multiply, 9, 6);
        }

        void MakeBlend(Blend k, int src, int dst)
        {
            byte* d = stackalloc byte[264];
            for (int i = 0; i < 264; i++) d[i] = 0;
            int* q = (int*)d;
            q[2] = 1; q[3] = src; q[4] = dst; q[5] = 1; q[6] = 2; q[7] = 6; q[8] = 1; d[36] = 15;
            IntPtr p; Com.Check(Com.Call(Device, 20, d, &p), "BlendState"); blends[(int)k] = p;
        }

        /// <summary>O programa veio junto na montagem?</summary>
        public static bool Has(string entry) { return Assembly.GetExecutingAssembly().GetManifestResourceInfo(entry + ".bin") != null; }
        public static byte[] Compile(string entry, string target)
        {
            lock (code)
            {
                byte[] r;
                if (code.TryGetValue(entry, out r)) return r;
                using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(entry + ".bin")) if (s != null) { r = new byte[s.Length]; int at = 0, n; while (at < r.Length && (n = s.Read(r, at, r.Length - at)) > 0) at += n; code[entry] = r; return r; } // já veio pronto da montagem
                if (hlsl == null)
                    using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("shaders.hlsl"))
                    { hlsl = new byte[s.Length]; s.Read(hlsl, 0, hlsl.Length); if (hlsl[0] == 0xEF) { hlsl[0] = hlsl[1] = hlsl[2] = 32; } }
                IntPtr c, e;
                int hr = Native.D3DCompile(hlsl, (IntPtr)hlsl.Length, "shaders", IntPtr.Zero, IntPtr.Zero, entry, target, 1 << 15, 0, out c, out e);
                if (hr < 0)
                {
                    string msg = e == IntPtr.Zero ? "?" : Marshal.PtrToStringAnsi(BlobPtr(e));
                    throw new Exception("Shader " + entry + ": " + msg);
                }
                Com.Release(ref e);
                r = new byte[(int)BlobSize(c)];
                Marshal.Copy(BlobPtr(c), r, 0, r.Length); Com.Release(ref c);
                code[entry] = r; return r;
            }
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate IntPtr PF(IntPtr t);
        static IntPtr BlobFn(IntPtr b, int slot) { return ((PF)Marshal.GetDelegateForFunctionPointer(((IntPtr*)*(IntPtr*)b)[slot], typeof(PF)))(b); }
        static IntPtr BlobPtr(IntPtr b) { return BlobFn(b, 3); }
        static IntPtr BlobSize(IntPtr b) { return BlobFn(b, 4); }

        IntPtr Shader(string name)
        {
            IntPtr p;
            if (ps.TryGetValue(name, out p)) return p;
            byte[] c = Compile(name, "ps_4_0");
            fixed (byte* b = c) Com.Check(Com.Call(Device, 15, b, Com.N(c.Length), null, &p), "PixelShader");
            ps[name] = p; return p;
        }

        // ---- texturas ----
        public Tex Create(int w, int h, uint format, bool target, bool shared)
        {
            TexDesc d = new TexDesc(); d.W = (uint)w; d.H = (uint)h; d.Mips = 1; d.Array = 1; d.Format = format; d.Samples = 1;
            d.Bind = target ? 0x28u : 8u; d.Misc = shared ? 2u : 0u;
            Tex t = new Tex(); t.W = w; t.H = h; t.Format = format; IntPtr p;
            Com.Check(Com.Call(Device, 5, &d, null, &p), "Texture " + w + "x" + h); t.Ptr = p;
            Com.Check(Com.Call(Device, 7, (void*)t.Ptr, null, &p), "SRV"); t.Srv = p;
            if (target) { Com.Check(Com.Call(Device, 9, (void*)t.Ptr, null, &p), "RTV"); t.Rtv = p; }
            return t;
        }

        /// <summary>Quadro de 10 bits em duas partes: luz e cor. Numa peça só (P010) quando vem do decodificador da placa; em duas quando vem da memória.</summary>
        public void EnsureTen(ref Tex y, ref Tex c, int w, int h, bool one)
        {
            uint f = one ? 104u : 56u; if (y != null && c != null && y.W == w && y.H == h && y.Format == f) return; if (y != null) y.Dispose(); if (c != null) c.Dispose(); y = c = null; if (!one) { y = Create(w, h, 56, false, false); c = Create(w / 2, h / 2, 35, false, false); return; }
            TexDesc d = new TexDesc(); d.W = (uint)w; d.H = (uint)h; d.Mips = 1; d.Array = 1; d.Format = 104; d.Samples = 1; d.Bind = 8; Tex a = new Tex { W = w, H = h, Format = 104 }, b = new Tex { W = w / 2, H = h / 2, Format = 35 }; IntPtr p;
            try { Com.Check(Com.Call(Device, 5, &d, null, &p), "Texture P010"); a.Ptr = p; uint* v = stackalloc uint[6]; v[1] = 4; v[2] = 0; v[3] = 1; v[4] = v[5] = 0; v[0] = 56; Com.Check(Com.Call(Device, 7, (void*)a.Ptr, v, &p), "SRV luz"); a.Srv = p; v[0] = 35; Com.Check(Com.Call(Device, 7, (void*)a.Ptr, v, &p), "SRV cor"); b.Srv = p; } catch (Exception) { a.Dispose(); b.Dispose(); throw; }
            y = a; c = b;
        }
        int ten; /// <summary>A placa sabe ler o quadro de 10 bits como veio do decodificador?</summary>
        public bool Ten { get { if (ten == 0) { Tex a = null, b = null; try { EnsureTen(ref a, ref b, 64, 64, true); ten = 1; } catch (Exception) { ten = 2; } if (a != null) a.Dispose(); if (b != null) b.Dispose(); } return ten == 1; } }

        public void Ensure(ref Tex t, int w, int h, uint format, bool target)
        {
            if (t != null && t.W == w && t.H == h && t.Format == format) return;
            if (t != null) t.Dispose();
            t = null; t = Create(w, h, format, target, false);
        }

        public void Upload(Tex t, IntPtr data, int stride) { Com.Call(Ctx, 48, (void*)t.Ptr, null, null, (void*)data, Com.N(stride), null); }

        public static TexDesc Describe(IntPtr tex) { TexDesc d; Com.Call(tex, 10, &d); return d; }

        /// <summary>Copia uma fatia (ex.: superfície do decodificador) para uma textura própria.</summary>
        public void CopyFrom(IntPtr src, uint sub, Tex dst)
        {
            uint* box = stackalloc uint[6]; box[0] = box[1] = box[2] = 0; box[3] = (uint)dst.W; box[4] = (uint)dst.H; box[5] = 1;
            Com.Call(Ctx, 46, (void*)dst.Ptr, null, null, null, null, (void*)src, Com.N(sub), box);
        }
        public void Copy(Tex src, Tex dst) { Com.Call(Ctx, 47, (void*)dst.Ptr, (void*)src.Ptr); }

        public byte[] ReadBack(Tex t)
        {
            byte[] r = new byte[t.W * t.H * 4]; fixed (byte* b = r) ReadBack(t, b); return r;
        }
        Tex staging;
        public void ReadBack(Tex t, byte* dst)
        {
            if (staging == null || staging.W != t.W || staging.H != t.H || staging.Format != t.Format)
            {
                if (staging != null) staging.Dispose();
                TexDesc d = new TexDesc(); d.W = (uint)t.W; d.H = (uint)t.H; d.Mips = 1; d.Array = 1; d.Format = t.Format; d.Samples = 1; d.Usage = 3; d.Cpu = 0x20000;
                IntPtr p; Com.Check(Com.Call(Device, 5, &d, null, &p), "Staging");
                staging = new Tex(); staging.Ptr = p; staging.W = t.W; staging.H = t.H; staging.Format = t.Format;
            }
            Com.Call(Ctx, 47, (void*)staging.Ptr, (void*)t.Ptr);
            long* m = stackalloc long[2];
            Com.Check(Com.Call(Ctx, 14, (void*)staging.Ptr, null, Com.N(1), null, m), "Map");
            byte* s = (byte*)m[0]; int pitch = *(int*)(m + 1), row = t.W * 4;
            for (int y = 0; y < t.H; y++) Buffer.MemoryCopy(s + (long)y * pitch, dst + (long)y * row, row, row);
            Com.Call(Ctx, 15, (void*)staging.Ptr, null);
        }

        Tex later; /// <summary>Pede uma cópia sem esperar; TryBack devolve null enquanto a placa não terminou.</summary>
        public void AskBack(Tex t)
        {
            if (later == null || later.W != t.W || later.H != t.H) { if (later != null) later.Dispose(); TexDesc d = new TexDesc(); d.W = (uint)t.W; d.H = (uint)t.H; d.Mips = 1; d.Array = 1; d.Format = t.Format; d.Samples = 1; d.Usage = 3; d.Cpu = 0x20000; IntPtr p; Com.Check(Com.Call(Device, 5, &d, null, &p), "Staging"); later = new Tex(); later.Ptr = p; later.W = t.W; later.H = t.H; later.Format = t.Format; }
            Com.Call(Ctx, 47, (void*)later.Ptr, (void*)t.Ptr);
        }
        public byte[] TryBack(Tex t) { return TryBack(t, later); }
        byte[] TryBack(Tex t, Tex from)
        {
            long* m = stackalloc long[2]; if (Com.Call(Ctx, 14, (void*)from.Ptr, null, Com.N(1), Com.N(0x100000), m) < 0) return null; byte* s = (byte*)m[0]; int pitch = *(int*)(m + 1), row = t.W * 4; byte[] r = new byte[row * t.H]; fixed (byte* o = r) for (int y = 0; y < t.H; y++) Buffer.MemoryCopy(s + (long)y * pitch, o + (long)y * row, row, row); Com.Call(Ctx, 15, (void*)from.Ptr, null); return r;
        }

        Tex peek; /// <summary>O mesmo, só com um pedaço da textura, e numa cópia separada.</summary>
        public void AskBox(Tex t, int x, int y, int w, int h)
        {
            if (peek == null || peek.W != w || peek.H != h) { if (peek != null) peek.Dispose(); peek = null; TexDesc d = new TexDesc(); d.W = (uint)w; d.H = (uint)h; d.Mips = 1; d.Array = 1; d.Format = t.Format; d.Samples = 1; d.Usage = 3; d.Cpu = 0x20000; IntPtr p; Com.Check(Com.Call(Device, 5, &d, null, &p), "Staging"); peek = new Tex { Ptr = p, W = w, H = h, Format = t.Format }; }
            uint* box = stackalloc uint[6]; box[0] = (uint)x; box[1] = (uint)y; box[2] = 0; box[3] = (uint)(x + w); box[4] = (uint)(y + h); box[5] = 1; Com.Call(Ctx, 46, (void*)peek.Ptr, null, null, null, null, (void*)t.Ptr, null, box);
        }
        public byte[] TryBox() { return TryBack(peek, peek); }

        // ---- desenho ----
        public void Target(Tex t)
        {
            void* none = null; Com.Call(Ctx, 8, null, Com.N(1), &none);
            void** two = stackalloc void*[2]; two[0] = two[1] = null;
            Com.Call(Ctx, 8, null, Com.N(2), two);
            IntPtr r = t.Rtv; Com.Call(Ctx, 33, Com.N(1), &r, null);
            float* v = stackalloc float[6]; v[0] = v[1] = 0; v[2] = t.W; v[3] = t.H; v[4] = 0; v[5] = 1;
            Com.Call(Ctx, 44, Com.N(1), v);
        }
        public void Clear(Tex t, float r, float g, float b, float a)
        {
            float* c = stackalloc float[4]; c[0] = r; c[1] = g; c[2] = b; c[3] = a; Com.Call(Ctx, 50, (void*)t.Rtv, c);
        }

        /// <summary>Desenha um quadrilátero; c contém as constantes do shader (ver shaders.hlsl).</summary>
        public void Draw(string shader, float[] c, Tex a, Tex b, Blend blend, Tex e = null)
        {
            long* m = stackalloc long[2];
            Com.Check(Com.Call(Ctx, 14, (void*)cbuf, null, Com.N(4), null, m), "Map");
            float* d = (float*)m[0];
            for (int i = 0; i < ConstCount; i++) d[i] = i < c.Length ? c[i] : 0;
            Com.Call(Ctx, 15, (void*)cbuf, null);

            IntPtr p = cbuf;
            Com.Call(Ctx, 7, null, Com.N(1), &p); Com.Call(Ctx, 16, null, Com.N(1), &p);
            Com.Call(Ctx, 17, null); Com.Call(Ctx, 24, Com.N(5)); // sem layout, tira de triângulos
            Com.Call(Ctx, 11, (void*)vs, null, null);
            Com.Call(Ctx, 9, (void*)Shader(shader), null, null);
            p = sampler; Com.Call(Ctx, 10, null, Com.N(1), &p);
            Com.Call(Ctx, 43, (void*)raster);
            IntPtr* s = stackalloc IntPtr[3]; s[0] = a == null ? IntPtr.Zero : a.Srv; s[1] = b == null ? IntPtr.Zero : b.Srv; s[2] = e == null ? IntPtr.Zero : e.Srv;
            Com.Call(Ctx, 8, null, Com.N(3), s);
            float* bf = stackalloc float[4];
            Com.Call(Ctx, 35, (void*)blends[(int)blend], bf, Com.N(0xffffffff));
            Com.Call(Ctx, 13, Com.N(4), null);
        }

        /// <summary>Espera a placa terminar, para outra API poder ler a textura.</summary>
        public void Finish()
        {
            Com.Call(Ctx, 28, (void*)query); Com.Call(Ctx, 111);
            int done = 0; int spins = 0;
            while (Com.Call(Ctx, 29, (void*)query, &done, Com.N(4), null) == 1 && spins < 2000)
            { if (++spins > 20) System.Threading.Thread.Sleep(spins > 60 ? 1 : 0); }
        }
        public void Flush() { Com.Call(Ctx, 111); }

        public void Dispose()
        {
            if (staging != null) staging.Dispose();
            foreach (IntPtr p in ps.Values) { IntPtr q = p; Com.Release(ref q); }
            ps.Clear();
            for (int i = 0; i < 5; i++) Com.Release(ref blends[i]);
            Com.Release(ref vs); Com.Release(ref sampler); Com.Release(ref cbuf); Com.Release(ref query); Com.Release(ref raster);
            if (later != null) later.Dispose();             if (Ctx != IntPtr.Zero) { Com.Call(Ctx, 110); Com.Call(Ctx, 111); }
            Com.Release(ref Manager); Com.Release(ref Ctx); Com.Release(ref Device);
        }
    }
}
