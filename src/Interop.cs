// Ponte direta com as APIs nativas do Windows (Direct3D 11, Media Foundation, WASAPI).
// Tudo é chamado pela tabela virtual COM: nenhuma biblioteca de terceiros é usada.
// Só funciona em 64 bits: todo argumento inteiro ou ponteiro ocupa 8 bytes.
using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Security;

namespace Klipa
{
    public class HResultException : Exception
    {
        public int Code;
        public HResultException(string what, int hr) : base(what + " (0x" + hr.ToString("X8") + ")") { Code = hr; }
    }

    public static unsafe class Com
    {
        [UnmanagedFunctionPointer(CallingConvention.StdCall), SuppressUnmanagedCodeSecurity] delegate int F0(void* t);
        [UnmanagedFunctionPointer(CallingConvention.StdCall), SuppressUnmanagedCodeSecurity] delegate int F1(void* t, void* a);
        [UnmanagedFunctionPointer(CallingConvention.StdCall), SuppressUnmanagedCodeSecurity] delegate int F2(void* t, void* a, void* b);
        [UnmanagedFunctionPointer(CallingConvention.StdCall), SuppressUnmanagedCodeSecurity] delegate int F3(void* t, void* a, void* b, void* c);
        [UnmanagedFunctionPointer(CallingConvention.StdCall), SuppressUnmanagedCodeSecurity] delegate int F4(void* t, void* a, void* b, void* c, void* d);
        [UnmanagedFunctionPointer(CallingConvention.StdCall), SuppressUnmanagedCodeSecurity] delegate int F5(void* t, void* a, void* b, void* c, void* d, void* e);
        [UnmanagedFunctionPointer(CallingConvention.StdCall), SuppressUnmanagedCodeSecurity] delegate int F6(void* t, void* a, void* b, void* c, void* d, void* e, void* f);
        [UnmanagedFunctionPointer(CallingConvention.StdCall), SuppressUnmanagedCodeSecurity] delegate int F8(void* t, void* a, void* b, void* c, void* d, void* e, void* f, void* g, void* h);

        static class Cache<T> where T : class
        {
            static readonly ConcurrentDictionary<IntPtr, T> map = new ConcurrentDictionary<IntPtr, T>();
            public static T Get(IntPtr obj, int slot)
            {
                if (obj == IntPtr.Zero) throw new ObjectDisposedException("COM");
                IntPtr fn = ((IntPtr*)*(IntPtr*)obj)[slot];
                T d;
                if (!map.TryGetValue(fn, out d))
                {
                    d = (T)(object)Marshal.GetDelegateForFunctionPointer(fn, typeof(T));
                    map[fn] = d;
                }
                return d;
            }
        }

        public static void* N(long v) { return (void*)v; }
        public static int Call(IntPtr o, int s) { return Cache<F0>.Get(o, s)((void*)o); }
        public static int Call(IntPtr o, int s, void* a) { return Cache<F1>.Get(o, s)((void*)o, a); }
        public static int Call(IntPtr o, int s, void* a, void* b) { return Cache<F2>.Get(o, s)((void*)o, a, b); }
        public static int Call(IntPtr o, int s, void* a, void* b, void* c) { return Cache<F3>.Get(o, s)((void*)o, a, b, c); }
        public static int Call(IntPtr o, int s, void* a, void* b, void* c, void* d) { return Cache<F4>.Get(o, s)((void*)o, a, b, c, d); }
        public static int Call(IntPtr o, int s, void* a, void* b, void* c, void* d, void* e) { return Cache<F5>.Get(o, s)((void*)o, a, b, c, d, e); }
        public static int Call(IntPtr o, int s, void* a, void* b, void* c, void* d, void* e, void* f) { return Cache<F6>.Get(o, s)((void*)o, a, b, c, d, e, f); }
        public static int Call(IntPtr o, int s, void* a, void* b, void* c, void* d, void* e, void* f, void* g, void* h) { return Cache<F8>.Get(o, s)((void*)o, a, b, c, d, e, f, g, h); }

        public static void Check(int hr, string what) { if (hr < 0) throw new HResultException(what, hr); }

        public static void Release(ref IntPtr p)
        {
            if (p != IntPtr.Zero) { IntPtr q = p; p = IntPtr.Zero; Marshal.Release(q); }
        }

        public static IntPtr Query(IntPtr o, string iid)
        {
            Guid g = new Guid(iid); IntPtr r;
            return Marshal.QueryInterface(o, ref g, out r) < 0 ? IntPtr.Zero : r;
        }

        public static IntPtr Create(string clsid, string iid)
        {
            Guid c = new Guid(clsid), i = new Guid(iid); IntPtr r;
            Check(Native.CoCreateInstance(ref c, IntPtr.Zero, 23, ref i, out r), "CoCreateInstance");
            return r;
        }

        /// <summary>Todo o motor roda em threads MTA; chame no começo de cada uma.</summary>
        public static void InitThread() { Native.CoInitializeEx(IntPtr.Zero, 0); }
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    public struct PropVariant
    {
        [FieldOffset(0)] public ushort vt;
        [FieldOffset(8)] public long i64;
        [FieldOffset(8)] public IntPtr ptr;
    }

    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct WAVEFORMATEX
    {
        public ushort tag, channels; public uint rate, avgBytes; public ushort blockAlign, bits, cb;
    }

    public static class Native
    {
        [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentThread(); [DllImport("kernel32.dll")] public static extern bool SetThreadPriority(IntPtr t, int p);
        [DllImport("ole32.dll")] public static extern int CoInitializeEx(IntPtr r, int f);
        [DllImport("ole32.dll")] public static extern int CoCreateInstance(ref Guid c, IntPtr o, int ctx, ref Guid i, out IntPtr r);
        [DllImport("ole32.dll")] public static extern int PropVariantClear(ref PropVariant v);

        [DllImport("d3d11.dll")]
        public static extern int D3D11CreateDevice(IntPtr adapter, int type, IntPtr sw, uint flags, int[] levels, int nLevels, int sdk, out IntPtr dev, out int level, out IntPtr ctx);
        [DllImport("dxgi.dll")] public static extern int CreateDXGIFactory1(ref Guid iid, out IntPtr f);
        [DllImport("d3d9.dll")] public static extern int Direct3DCreate9Ex(uint sdk, out IntPtr d3d);
        [DllImport("d3dcompiler_47.dll", CharSet = CharSet.Ansi)]
        public static extern int D3DCompile(byte[] src, IntPtr len, string name, IntPtr defs, IntPtr inc, string entry, string target, uint f1, uint f2, out IntPtr code, out IntPtr err);

        [DllImport("mfplat.dll")] public static extern int MFStartup(int ver, int flags);
        [DllImport("mfplat.dll")] public static extern int MFCreateAttributes(out IntPtr a, int n);
        [DllImport("mfplat.dll")] public static extern int MFCreateMediaType(out IntPtr t);
        [DllImport("mfplat.dll")] public static extern int MFCreateSample(out IntPtr s);
        [DllImport("mfplat.dll")] public static extern int MFCreateMemoryBuffer(int n, out IntPtr b);
        [DllImport("mfplat.dll")] public static extern int MFCreateDXGIDeviceManager(out uint token, out IntPtr m);
        [DllImport("mfplat.dll")] public static extern int MFCreateDXGISurfaceBuffer(ref Guid iid, IntPtr tex, uint sub, [MarshalAs(UnmanagedType.Bool)] bool bottomUp, out IntPtr buf);
        [DllImport("mfplat.dll")] public static extern int MFTEnumEx(Guid cat, uint flags, IntPtr inType, IntPtr outType, out IntPtr acts, out int count);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] public static extern int MFCreateSourceReaderFromURL(string url, IntPtr attrs, out IntPtr r);
        [DllImport("mfreadwrite.dll", CharSet = CharSet.Unicode)] public static extern int MFCreateSinkWriterFromURL(string url, IntPtr stream, IntPtr attrs, out IntPtr w);

        [DllImport("winmm.dll")] public static extern int timeBeginPeriod(int ms);
        [DllImport("winmm.dll")] public static extern int timeEndPeriod(int ms);
        [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h, int i, int v);
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, int f);
        [DllImport("user32.dll", CharSet = CharSet.Auto)] public static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO i);
        [DllImport("user32.dll")] public static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern uint SetThreadExecutionState(uint f);
        [DllImport("avrt.dll", CharSet = CharSet.Unicode)] public static extern IntPtr AvSetMmThreadCharacteristics(string task, ref uint idx);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct MONITORINFO { public int cb; public RECT rcMonitor, rcWork; public uint flags; }
    }

    /// <summary>Identificadores do Media Foundation.</summary>
    public static class G
    {
        public static readonly Guid MajorType = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f");
        public static readonly Guid Subtype = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        public static readonly Guid FrameSize = new Guid("1652c33d-d6b2-4012-b834-72030849a37d");
        public static readonly Guid FrameRate = new Guid("c459a2e8-3d2c-4e44-b132-fee5156c7bb0");
        public static readonly Guid PixelAspect = new Guid("c6376a1e-8d0a-4027-be45-6d9a0ad39bb6");
        public static readonly Guid Interlace = new Guid("e2724bb8-e676-4806-b4b2-a8d6efb44ccd");
        public static readonly Guid AvgBitrate = new Guid("20332624-fb0d-4d9e-bd0d-cbf6786c102e");
        public static readonly Guid Independent = new Guid("c9173739-5e56-461c-b713-46fb995cb95f");
        public static readonly Guid DefaultStride = new Guid("644b4e48-1e02-4516-b0eb-c01ca9d49ac6");
        public static readonly Guid Profile = new Guid("ad76a80b-2d5c-4e0b-b375-64e520137036");
        public static readonly Guid Rotation = new Guid("c380465d-2271-428c-9b83-ecea3b4a85c1");
        public static readonly Guid Channels = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a");
        public static readonly Guid SampleRate = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
        public static readonly Guid AudioBytes = new Guid("1aab75c8-cfef-451c-ab95-ac034b8e1731");
        public static readonly Guid BlockAlign = new Guid("322de230-9eeb-43bd-ab7a-ff412251541d");
        public static readonly Guid Bits = new Guid("f2deb57f-40fa-4764-aa33-ed4f2d1ff669");
        public static readonly Guid YuvMatrix = new Guid("3e23d450-2c75-4d25-a00e-b91670d12327");
        public static readonly Guid Primaries = new Guid("dbfbe4d7-0740-4ee0-8192-850ab0e21935");
        public static readonly Guid Transfer = new Guid("5fb0fce9-be5c-4935-a811-ec838f8eed93");
        public static readonly Guid NominalRange = new Guid("c21b8ee5-b956-4071-8daf-325edf5cab11");
        public static readonly Guid HwTransforms = new Guid("a634a91c-822b-41b9-a494-4de4643612b0");
        public static readonly Guid D3DManager = new Guid("ec822da2-e1e9-4b29-a0d8-563c719f5269");
        public static readonly Guid AdvancedVideo = new Guid("0f81da2c-b537-4672-a8b2-a681b17307a3");
        public static readonly Guid NoThrottle = new Guid("08b845d8-2b74-4afe-9d53-be16d2d5ae4f");
        public static readonly Guid Aperture = new Guid("d7388766-18fe-48c6-a177-ee894867c8c4");
        public static readonly Guid ForceKey = new Guid("398c1b98-8353-475a-9ef2-8f265d260345");
        public static readonly Guid Duration = new Guid("6c990d33-bb8e-477a-8598-0d5d96fcd88a");
        public static readonly Guid GopSize = new Guid("95f31b26-95a4-41aa-9303-246a7fc6eef1");
        public static readonly Guid RateControl = new Guid("1c0608e9-370c-4710-8a58-cb6181c42423");
        public static readonly Guid RateQuality = new Guid("fcbf57a3-7ea5-4b0c-9644-69b40c39c391"), MaxBitrate = new Guid("9651eae4-39b9-4ebf-85ef-d7f444ec7465");
        public static readonly Guid BFrames = new Guid("8d390aac-dc5c-4200-b57f-814d04babab2");
        public static readonly Guid CleanPoint = new Guid("9cdf01d8-a0f0-43ba-b077-eaa06cbd728e");
        public static readonly Guid DecodeTime = new Guid("73a954d4-09e2-4861-befc-94bd97c08e6e");
        public static readonly Guid Container = new Guid("150ff23f-4abc-478b-ac4f-e1916fba1cca");
        public static readonly Guid FriendlyName = new Guid("314ffbae-5b41-4c95-9c19-4e7d586face3");
        public static readonly Guid CatVideoEncoder = new Guid("f79eac7d-e545-4387-bdee-d647d7bde42a");

        public static readonly Guid Video = new Guid("73646976-0000-0010-8000-00AA00389B71");
        public static readonly Guid Audio = new Guid("73647561-0000-0010-8000-00AA00389B71");
        public static readonly Guid P010 = Fourcc("P010"), RGB32 = Fmt(22), ARGB32 = Fmt(21);
        public static readonly Guid H264 = Fourcc("H264"), HEVC = Fourcc("HEVC"), AV1 = Fourcc("AV01"), WMV3 = Fourcc("WMV3");
        public static readonly Guid PCM = Fmt(1), Float = Fmt(3), AAC = Fmt(0x1610), MP3 = Fmt(0x55), WMA = Fmt(0x162);

        static Guid Fmt(uint d) { return new Guid(d, 0, 0x10, 0x80, 0, 0, 0xAA, 0, 0x38, 0x9B, 0x71); }
        static Guid Fourcc(string s) { return Fmt((uint)(s[0] | s[1] << 8 | s[2] << 16 | s[3] << 24)); }
    }

    /// <summary>Atalhos para objetos do Media Foundation.</summary>
    public static unsafe class MF
    {
        static bool started; static readonly object gate = new object();
        public static void Startup()
        {
            lock (gate) { if (!started) { Com.Check(Native.MFStartup(0x20070, 0), "MFStartup"); started = true; } }
        }

        public static IntPtr Attributes() { IntPtr a; Com.Check(Native.MFCreateAttributes(out a, 8), "MFCreateAttributes"); return a; }
        public static IntPtr MediaType(Guid major, Guid sub)
        {
            IntPtr t; Com.Check(Native.MFCreateMediaType(out t), "MFCreateMediaType");
            Set(t, G.MajorType, major); Set(t, G.Subtype, sub); return t;
        }

        public static void Set(IntPtr a, Guid k, uint v) { Com.Check(Com.Call(a, 21, &k, Com.N(v)), "SetUINT32"); }
        public static void Set(IntPtr a, Guid k, ulong v) { Com.Check(Com.Call(a, 22, &k, (void*)v), "SetUINT64"); }
        public static void Set(IntPtr a, Guid k, Guid v) { Com.Check(Com.Call(a, 24, &k, &v), "SetGUID"); }
        public static void SetObj(IntPtr a, Guid k, IntPtr v) { Com.Check(Com.Call(a, 27, &k, (void*)v), "SetUnknown"); }
        public static void Set2(IntPtr a, Guid k, int hi, int lo) { Set(a, k, ((ulong)(uint)hi << 32) | (uint)lo); }
        public static void Delete(IntPtr a, Guid k) { Com.Call(a, 19, &k); }

        public static uint U32(IntPtr a, Guid k, uint def) { uint v; return Com.Call(a, 7, &k, &v) < 0 ? def : v; }
        public static bool U64(IntPtr a, Guid k, out int hi, out int lo)
        {
            ulong v; hi = lo = 0;
            if (Com.Call(a, 8, &k, &v) < 0) return false;
            hi = (int)(v >> 32); lo = (int)(v & 0xffffffff); return true;
        }
        public static Guid GuidOf(IntPtr a, Guid k) { Guid v; return Com.Call(a, 10, &k, &v) < 0 ? Guid.Empty : v; }
        /// <summary>Tamanho visível: alguns codificadores guardam 1088 linhas e marcam só 1080 como imagem.</summary>
        public static void VisibleSize(IntPtr t, out int w, out int h)
        {
            U64(t, G.FrameSize, out w, out h); byte* b = stackalloc byte[16]; uint n; Guid k = G.Aperture;
            if (Com.Call(t, 15, &k, b, Com.N(16), &n) >= 0 && n >= 16) { int aw = *(int*)(b + 8), ah = *(int*)(b + 12); if (aw > 0 && ah > 0 && aw <= w && ah <= h) { w = aw; h = ah; } }
        }
        public static string Str(IntPtr a, Guid k)
        {
            IntPtr p; uint n;
            if (Com.Call(a, 13, &k, &p, &n) < 0) return null;
            string s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); return s;
        }

        public static IntPtr AudioType(Guid sub, int rate, int ch, int bits)
        {
            IntPtr t = MediaType(G.Audio, sub);
            Set(t, G.Channels, (uint)ch); Set(t, G.SampleRate, (uint)rate); Set(t, G.Bits, (uint)bits);
            Set(t, G.BlockAlign, (uint)(ch * bits / 8)); Set(t, G.AudioBytes, (uint)(rate * ch * bits / 8)); Set(t, G.Independent, 1u);
            return t;
        }

        /// <summary>Amostra com bytes copiados da memória.</summary>
        public static IntPtr Sample(void* data, int bytes, long time, long dur)
        {
            IntPtr buf, s; Com.Check(Native.MFCreateMemoryBuffer(bytes, out buf), "MFCreateMemoryBuffer");
            byte* p; int max, cur;
            Com.Check(Com.Call(buf, 3, &p, &max, &cur), "Lock");
            Buffer.MemoryCopy(data, p, max, bytes);
            Com.Call(buf, 4); Com.Call(buf, 6, Com.N(bytes));
            s = Wrap(buf, time, dur); Com.Release(ref buf); return s;
        }

        public static IntPtr Wrap(IntPtr buf, long time, long dur)
        {
            IntPtr s; Com.Check(Native.MFCreateSample(out s), "MFCreateSample");
            Com.Check(Com.Call(s, 42, (void*)buf), "AddBuffer");
            Com.Call(s, 36, (void*)time); Com.Call(s, 38, (void*)dur); return s;
        }

        /// <summary>O Windows sabe abrir vídeos neste formato? Em alguns PCs falta a extensão do HEVC.</summary>
        public static bool Opens(Guid sub)
        {
            Startup(); Guid[] pair = new Guid[] { G.Video, sub }; fixed (Guid* g = pair)
            {
                IntPtr acts; int n; if (Native.MFTEnumEx(new Guid("d6c02d4b-6833-45b4-971a-05a4b04bab91"), 0x47, (IntPtr)g, IntPtr.Zero, out acts, out n) < 0) return false;
                for (int i = 0; i < n; i++) { IntPtr a = ((IntPtr*)acts)[i]; Com.Release(ref a); } if (n > 0) Marshal.FreeCoTaskMem(acts); return n > 0;
            }
        }
        /// <summary>Lista de codificadores de vídeo por placa disponíveis para um formato.</summary>
        public static string HardwareEncoder(Guid sub)
        {
            Startup();
            Guid[] pair = new Guid[] { G.Video, sub };
            fixed (Guid* g = pair)
            {
                IntPtr acts; int n;
                // HARDWARE | SORTANDFILTER
                if (Native.MFTEnumEx(G.CatVideoEncoder, 0x44, IntPtr.Zero, (IntPtr)g, out acts, out n) < 0 || n == 0) return null;
                string name = null;
                for (int i = 0; i < n; i++)
                {
                    IntPtr a = ((IntPtr*)acts)[i];
                    if (name == null) name = Str(a, G.FriendlyName);
                    Com.Release(ref a);
                }
                Marshal.FreeCoTaskMem(acts);
                return name;
            }
        }
    }
}
