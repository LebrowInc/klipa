// A imagem de uma janela só, sem o que passa por cima dela. É o próprio Windows quem entrega os quadros (Windows.Graphics.Capture).
using System;
using System.Runtime.InteropServices;

namespace Klipa
{
    public sealed unsafe class WindowGrab : IDisposable
    {
        [DllImport("combase.dll", CharSet = CharSet.Unicode)] static extern int WindowsCreateString(string s, int n, out IntPtr h);
        [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr h);
        [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr cls, ref Guid iid, out IntPtr f);
        [DllImport("d3d11.dll")] static extern int CreateDirect3D11DeviceFromDXGIDevice(IntPtr dxgi, out IntPtr o);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        const string Texture = "6f15aaf2-d208-4e89-9ab4-489535d34f9c"; IntPtr item, dev, pool, session; long size; public int W { get { return (int)size; } } public int H { get { return (int)(size >> 32); } }

        static IntPtr Factory(string cls, string iid) { IntPtr h, f; Com.Check(WindowsCreateString(cls, cls.Length, out h), "Texto"); try { Guid g = new Guid(iid); Com.Check(RoGetActivationFactory(h, ref g, out f), "Captura de janela"); return f; } finally { WindowsDeleteString(h); } }
        /// <summary>Este Windows sabe capturar uma janela só?</summary>
        public static bool Works { get { if (works == 0) try { Com.InitThread(); IntPtr f = Factory("Windows.Graphics.Capture.Direct3D11CaptureFramePool", "589b103f-6bbc-5df5-a991-02e28b3b66d5"); Com.Release(ref f); works = 1; } catch (Exception) { works = 2; } return works == 1; } } static int works;

        public WindowGrab(IntPtr wnd, Gpu g, bool cursor)
        {
            IntPtr f = IntPtr.Zero, dx = IntPtr.Zero, o = IntPtr.Zero; try
            {
                f = Factory("Windows.Graphics.Capture.GraphicsCaptureItem", "3628e81b-3cac-4c60-b7f4-23ce0e0c3356"); Guid i = new Guid("79c3f95b-31f7-4ec2-a464-632ef5d30760"); IntPtr p; Com.Check(Com.Call(f, 3, (void*)wnd, &i, &p), "Esta janela não pode ser gravada"); item = p; Com.Release(ref f); long s; Com.Check(Com.Call(item, 7, &s), "Tamanho da janela"); size = s; if (W < 1 || H < 1) throw new Exception("Esta janela está minimizada.");
                dx = Com.Query(g.Device, "54ec77fa-1377-44e6-8c32-88fd5f44c84c"); Com.Check(CreateDirect3D11DeviceFromDXGIDevice(dx, out o), "Placa"); dev = Com.Query(o, "a37624ab-8d5f-4650-9d3e-9eae3d9bc670");
                f = Factory("Windows.Graphics.Capture.Direct3D11CaptureFramePool", "589b103f-6bbc-5df5-a991-02e28b3b66d5"); Com.Check(Com.Call(f, 6, (void*)dev, Com.N(87), Com.N(2), Com.N(size), &p), "Quadros da janela"); pool = p; Com.Check(Com.Call(pool, 10, (void*)item, &p), "Captura da janela"); session = p;
                Put("2c39ae40-7d2e-5044-804e-8b6799d4cf9e", cursor); /* sem a borda amarela, onde o Windows deixa */ Put("f2cdd966-22ae-5ea1-9596-3a289344c3be", false); Com.Check(Com.Call(session, 6), "Começar a captura");
            }
            catch { Dispose(); throw; }
            finally { Com.Release(ref f); Com.Release(ref dx); Com.Release(ref o); }
        }
        void Put(string iid, bool v) { IntPtr q = Com.Query(session, iid); if (q == IntPtr.Zero) return; Com.Call(q, 7, Com.N(v ? 1 : 0)); Com.Release(ref q); }
        /// <summary>Traz o quadro mais novo, se houver. A janela pode mudar de tamanho no meio.</summary>
        public void Grab(Gpu g, ref Tex desk)
        {
            for (int n = 0; n < 4; n++)
            {
                IntPtr fr; if (Com.Call(pool, 7, &fr) < 0 || fr == IntPtr.Zero) return; IntPtr sf = IntPtr.Zero, ac = IntPtr.Zero, t = IntPtr.Zero; long now = size; try
                {
                    long c; if (Com.Call(fr, 8, &c) >= 0) now = c; int w = (int)now, h = (int)(now >> 32); IntPtr p; if (w > 0 && h > 0 && w <= W && h <= H && Com.Call(fr, 6, &p) >= 0) { sf = p; ac = Com.Query(sf, "a9b3d012-3df2-4ee3-b8d1-8695f457d3c1"); Guid i = new Guid(Texture); if (ac != IntPtr.Zero && Com.Call(ac, 3, &i, &p) >= 0) { t = p; g.Ensure(ref desk, w, h, Gpu.BGRA, false); g.CopyFrom(t, 0, desk); } }
                }
                finally { Com.Release(ref t); Com.Release(ref ac); Com.Release(ref sf); Close(ref fr); }
                if (now != size && (int)now > 0 && (int)(now >> 32) > 0) { size = now; Com.Call(pool, 6, (void*)dev, Com.N(87), Com.N(2), Com.N(size)); }
            }
        }
        static void Close(ref IntPtr o) { if (o == IntPtr.Zero) return; IntPtr c = Com.Query(o, "30d5a829-7fa4-4026-83bb-d75bae4ea99e"); if (c != IntPtr.Zero) { Com.Call(c, 6); Com.Release(ref c); } Com.Release(ref o); }
        public void Dispose() { Close(ref session); Close(ref pool); Com.Release(ref item); Com.Release(ref dev); }
    }
}
