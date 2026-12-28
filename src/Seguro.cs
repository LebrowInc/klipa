// Tudo o que vem de fora passa por aqui antes de ser usado: um projeto pode ter sido feito por outra pessoa e baixado da internet.
// O risco maior é um caminho de rede: só de procurar o arquivo, o Windows apresenta a conta da pessoa ao servidor de lá.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
// as DLLs do Windows saem sempre da pasta do Windows, nunca da pasta onde o programa foi aberto
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace Klipa
{
    public static class Seguro
    {
        [DllImport("kernel32.dll")] static extern bool SetDefaultDllDirectories(uint f);
        /// <summary>Vale também para as DLLs que o próprio Windows carrega depois. É a primeira coisa que cada programa faz.</summary>
        public static void Portas() { try { SetDefaultDllDirectories(0x800); } catch (EntryPointNotFoundException) { } }

        /// <summary>Servidores da rede de onde a pessoa já trouxe arquivos com as próprias mãos. Só estes um projeto pode usar.</summary>
        public static List<string> Casa = new List<string>();
        static readonly Regex local = new Regex(@"^[A-Za-z]:[\\/][^:*?""<>|\x00-\x1f]*$"), rede = new Regex(@"^[\\/]{2}([^\\/?.:*""<>|\x00-\x1f][^\\/?:*""<>|\x00-\x1f]*)[\\/][^:*?""<>|\x00-\x1f]*$"), tinta = new Regex("^#([0-9A-Fa-f]{3,4}|[0-9A-Fa-f]{6}|[0-9A-Fa-f]{8})$");
        static string Servidor(string p) { Match m = rede.Match(p ?? ""); return m.Success ? m.Groups[1].Value : null; }
        /// <summary>Disco deste computador ou servidor já conhecido. Endereço de internet e qualquer outra coisa ficam de fora.</summary>
        public static bool Livre(string p) { if (string.IsNullOrEmpty(p)) return false; if (local.IsMatch(p)) return true; string s = Servidor(p); return s != null && Casa.Contains(s, StringComparer.OrdinalIgnoreCase); }
        /// <summary>A pessoa escolheu este arquivo: o servidor dele passa a ser conhecido. Devolve se a lista mudou.</summary>
        public static bool Conhecer(string p) { string s = Servidor(p); if (s == null || Casa.Contains(s, StringComparer.OrdinalIgnoreCase)) return false; Casa.Add(s); return true; }
        /// <summary>Caminho que não vale vira o mesmo nome ao lado do projeto: se o arquivo veio junto, é achado; senão, aparece como não encontrado.</summary>
        static string Perto(string p, string projeto)
        {
            if (Livre(p)) return p; string n = (p ?? "").Split('\\', '/').Last(); n = string.Concat(n.Split(Path.GetInvalidFileNameChars())).Trim(' ', '.'); if (n == "") n = "arquivo"; if (n.Length > 200) n = n.Substring(n.Length - 200); string d = projeto == null ? Log.Dir : Path.GetDirectoryName(Path.GetFullPath(projeto)); return Path.Combine(d, n);
        }

        static double Entre(double v, double a, double b) { return v < a ? a : v > b ? b : v; } static int Entre(int v, int a, int b) { return v < a ? a : v > b ? b : v; }
        static bool Conta(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
        /// <summary>Número impossível, texto sem fim, opção que não existe ou campo vazio voltam ao valor de fábrica.</summary>
        static void Campos(object o)
        {
            object z = Activator.CreateInstance(o.GetType()); foreach (FieldInfo f in o.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                object v = f.GetValue(o), d = f.GetValue(z); if (v == null) { if (d != null) f.SetValue(o, d); }
                else if (v is double) f.SetValue(o, Conta((double)v) ? Entre((double)v, -1e6, 1e6) : d);
                else if (v is int) f.SetValue(o, Entre((int)v, -1000000, 1000000));
                else if (v is string) { if (((string)v).Length > 5000) f.SetValue(o, ((string)v).Substring(0, 5000)); }
                else if (f.FieldType.IsEnum && !Enum.IsDefined(f.FieldType, v)) f.SetValue(o, d);
            }
        }
        static string Tinta(string c, string senao) { return c != null && tinta.IsMatch(c) ? c : senao; }
        static Dictionary<string, double> Valores(Dictionary<string, double> x) { return x.Where(k => k.Key.Length < 40 && Conta(k.Value)).Take(100).ToDictionary(k => k.Key, k => Entre(k.Value, -100, 100)); }

        /// <summary>Confere um projeto inteiro, campo por campo, antes de ele chegar à tela.</summary>
        public static void Limpar(Project p, string projeto)
        {
            Campos(p); if (p.Id == null || p.Id.Length != 32 || !p.Id.All(Uri.IsHexDigit)) p.Id = Guid.NewGuid().ToString("N"); /* vira nome de pasta */ p.W = Entre(p.W, 16, 8192); p.H = Entre(p.H, 16, 8192); p.Fps = Entre(p.Fps, 1, 240); p.Volume = Entre(p.Volume, 0, 16); p.Back = Tinta(p.Back, "#000000"); p.De = Entre(p.De, 0, 360000); p.Ate = Entre(p.Ate, 0, 360000);
            p.Markers = p.Markers.Where(Conta).Select(m => Entre(m, 0, 360000)).Take(5000).ToList(); p.Media = p.Media.Where(m => m != null).Take(20000).ToList(); foreach (MediaItem m in p.Media) { Campos(m); m.Path = Perto(m.Path, projeto); m.Dur = Math.Max(0, m.Dur); m.W = Entre(m.W, 0, 65536); m.H = Entre(m.H, 0, 65536); m.Rot &= 3; }
            p.Tracks = p.Tracks.Where(t => t != null).Take(200).ToList(); if (!p.Tracks.Any(t => t.Main)) p.Tracks.Insert(0, new Track { Main = true }); Track main = p.Tracks.First(t => t.Main); HashSet<string> ids = new HashSet<string>(); int left = 20000;
            p.CapSize = Entre(p.CapSize, -1, 2); if (p.CapLook != null) { p.CapLook.Kind = MediaKind.Text; p.CapLook.Cap = true; p.CapLook.Path = ""; Track look = new Track(); look.Clips.Add(p.CapLook); p.CapLook = null; List<Track> real = p.Tracks; try { p.Tracks = new List<Track> { look }; Clipes(p, null, projeto, ids, ref left); if (look.Clips.Count == 1) p.CapLook = look.Clips[0]; } finally { p.Tracks = real; } }
            Clipes(p, main, projeto, ids, ref left);
        }
        static void Clipes(Project p, Track main, string projeto, HashSet<string> ids, ref int left)
        {
            foreach (Track t in p.Tracks)
            {
                t.Main = t == main; t.Clips = (t.Clips ?? new List<Clip>()).Where(c => c != null).Take(left).ToList(); left -= t.Clips.Count; foreach (Clip c in t.Clips)
                {
                    Campos(c); if (c.Id == "" || !ids.Add(c.Id)) ids.Add(c.Id = Guid.NewGuid().ToString("N")); if (c.HasFile) c.Path = Perto(c.Path, projeto); else if (c.Forma == null) c.Path = ""; else if (!Formas.Todas.Any(q => q[0] == c.Forma)) c.Path = Formas.Pre + "seta"; if (c.Area != null && (c.Kind != MediaKind.Effect || !Formas.Areas.Any(q => q[0] == c.Area))) c.Area = null; if (c.Area != null || c.Forma != null) { c.LW = Entre(c.LW <= 0 ? .3 : c.LW, .005, 4); c.LH = Entre(c.LH <= 0 ? .3 : c.LH, .005, 4); } c.AudioTrack = Entre(c.AudioTrack, 0, 63); if (c.RevOf != null) { c.RevOf = c.Kind == MediaKind.Video || c.Kind == MediaKind.Audio ? Perto(c.RevOf, projeto) : null; c.RevA = Entre(c.RevA, 0, 360000); c.RevB = Entre(c.RevB, c.RevA + 0.05, 360000); } if (c.Filter == Catalog.Recipe) { if (!Receitas.Has(c.Lut)) { c.Filter = 0; c.Lut = null; } } else if (c.Lut != null) c.Lut = Perto(c.Lut, projeto);
                    c.Speed = Entre(c.Speed, .1, 10); c.Dur = Entre(c.Dur, .02, 360000); c.Start = Entre(c.Start, 0, 360000); c.In = Math.Max(0, c.In); c.SrcDur = Math.Max(0, c.SrcDur); c.SrcW = Entre(c.SrcW, 0, 65536); c.SrcH = Entre(c.SrcH, 0, 65536); c.Rot &= 3; c.Scale = Entre(c.Scale, 0, 100); c.Size = Entre(c.Size, 1, 4000); c.StrokeW = Entre(c.StrokeW, 0, 1000); c.LineGap = Entre(c.LineGap, .1, 10); c.Wrap = Entre(c.Wrap, 0, 4); c.Volume = Entre(c.Volume, 0, 16); c.Denoise = Entre(c.Denoise, 0, 1); c.Duck = Entre(c.Duck, 0, 1); c.Voz = Entre(c.Voz, 0, 2); c.VozForca = Entre(c.VozForca, 0, 1); c.VozEco = Entre(c.VozEco, 0, 1); c.RampA = Entre(c.RampA, 0, 1); c.RampB = Entre(c.RampB, 0, 1);
                    c.CropL = Entre(c.CropL, 0, .99); c.CropR = Entre(c.CropR, 0, .99); c.CropT = Entre(c.CropT, 0, .99); c.CropB = Entre(c.CropB, 0, .99); c.ChromaColor = Tinta(c.ChromaColor, "#00FF00"); c.CutInk = Tinta(c.CutInk, null); c.WordInk = Tinta(c.WordInk, "#FFE14D"); if (c.WordFx < 0 || c.WordFx > 3) c.WordFx = 0; if (c.Words != null) c.Words = c.Words.Where(w => w != null && !string.IsNullOrEmpty(w.W) && w.W.Length < 400 && Conta(w.A) && Conta(w.B)).Take(2000).Select(w => new Dita { W = w.W, A = Entre(w.A, -360000, 360000), B = Entre(w.B, -360000, 360000) }).OrderBy(w => w.A).ToList(); c.Cap &= c.Kind == MediaKind.Text; c.Fill = Tinta(c.Fill, "#FFFFFF"); c.Stroke = Tinta(c.Stroke, "#000000"); c.Box = Tinta(c.Box, "#000000"); c.Color = Valores(c.Color); c.Fx = Valores(c.Fx);
                    c.Keys = c.Keys.Where(k => k.Value != null && Clip.Animatable.Contains(k.Key)).ToDictionary(k => k.Key, k => k.Value.Where(x => x != null && Conta(x.T) && Conta(x.V)).Take(20000).Select(x => new KeyPoint { T = Entre(x.T, -360000, 360000), V = Entre(x.V, -1e6, 1e6) }).OrderBy(x => x.T).ToList());
                }
            }
        }
    }
}
