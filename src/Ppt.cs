using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace ControlPpt
{
    /// <summary>
    /// Conversa com o PowerPoint já aberto via automação COM (late binding),
    /// então funciona com qualquer versão do Office instalada (2007 a 365).
    /// Todas as chamadas passam por um único lock: o PowerPoint só atende uma por vez.
    /// </summary>
    static class Ppt
    {
        static readonly object Gate = new object();
        public static readonly string CacheRoot = AppPackage.IsPackaged
            ? Path.Combine(AppPackage.LocalCache, "cache") // o PowerPoint precisa enxergar a mesma pasta
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ControlPpt", "cache");

        static volatile string prefetchKey;
        public static volatile string Status = "Procurando o PowerPoint...";
        public static volatile bool StatusOk;

        const int ppSlideShowRunning = 1, ppSlideShowBlackScreen = 3, ppSlideShowWhiteScreen = 4, ppSlideShowDone = 5;
        const int ImageWidth = 960;

        class Ctx
        {
            public dynamic App;
            public dynamic Pres;
            public dynamic View;
            public bool InShow;
            public bool Protected;
        }

        // ---------- infraestrutura COM ----------

        /// <summary>
        /// Só conta como aberto se o PowerPoint tiver janela visível. Depois que o usuário fecha
        /// o PowerPoint, ele some da tela mas espera as conexões externas soltarem para encerrar:
        /// se continuássemos conectando nele, ele ficaria preso em segundo plano.
        /// </summary>
        static bool PowerPointRunning()
        {
            bool visible = false;
            foreach (Process p in Process.GetProcessesByName("POWERPNT"))
            {
                try { if (p.MainWindowHandle != IntPtr.Zero) visible = true; } catch { }
                p.Dispose();
            }
            return visible;
        }

        static dynamic GetApp()
        {
            if (!PowerPointRunning()) return null;
            try { return Marshal.GetActiveObject("PowerPoint.Application"); } catch { }
            // O PowerPoint é instância única: CreateInstance devolve o que já está aberto.
            try
            {
                Type t = Type.GetTypeFromProgID("PowerPoint.Application");
                if (t == null) return null;
                return Activator.CreateInstance(t);
            }
            catch { return null; }
        }

        static T Com<T>(Func<T> f)
        {
            for (int i = 0; ; i++)
            {
                try { return f(); }
                catch (COMException e)
                {
                    uint hr = (uint)e.ErrorCode;
                    bool busy = hr == 0x80010001 || hr == 0x8001010A; // RPC_E_CALL_REJECTED / SERVERCALL_RETRYLATER
                    if (busy && i < 25) { Thread.Sleep(80); continue; }
                    throw;
                }
            }
        }

        static T Locked<T>(Func<T> f)
        {
            lock (Gate)
            {
                try { return Com(f); }
                finally
                {
                    // Solta as referências COM logo, para não segurar o PowerPoint aberto depois que fecharem.
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                    GC.Collect();
                    GC.WaitForPendingFinalizers();
                }
            }
        }

        static Ctx GetCtx()
        {
            dynamic app = GetApp();
            if (app == null) return null;
            Ctx c = new Ctx();
            c.App = app;
            if ((int)app.SlideShowWindows.Count > 0)
            {
                dynamic w = app.SlideShowWindows.Item(1);
                c.View = w.View;
                c.Pres = w.Presentation;
                c.InShow = true;
            }
            else if ((int)app.Presentations.Count > 0)
            {
                try { c.Pres = app.ActivePresentation; }
                catch { c.Pres = app.Presentations.Item(1); }
            }
            else
            {
                try { c.Protected = (int)app.ProtectedViewWindows.Count > 0; } catch { }
            }
            return c;
        }

        static string Key(dynamic pres)
        {
            string full = (string)pres.FullName;
            long t = 0;
            try { if (File.Exists(full)) t = File.GetLastWriteTimeUtc(full).Ticks; } catch { }
            int count = (int)pres.Slides.Count;
            return Hash(full + "|" + t + "|" + count);
        }

        static string Hash(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (char ch in s) { h ^= ch; h *= 1099511628211UL; }
            return h.ToString("x16");
        }

        static bool IsHidden(dynamic pres, int i)
        {
            try { return (int)pres.Slides.Item(i).SlideShowTransition.Hidden != 0; } catch { return false; }
        }

        static int Neighbor(dynamic pres, int from, int dir, int total)
        {
            for (int i = from + dir; i >= 1 && i <= total; i += dir)
                if (!IsHidden(pres, i)) return i;
            return 0;
        }

        static int SlideId(dynamic pres, int i)
        {
            return i > 0 ? (int)pres.Slides.Item(i).SlideID : 0;
        }

        static int EditCur(Ctx c, int total)
        {
            int cur = 1;
            try { cur = (int)c.App.ActiveWindow.View.Slide.SlideIndex; } catch { }
            return Math.Max(1, Math.Min(total, cur));
        }

        static void EditGoto(Ctx c, int i, int total)
        {
            if (i < 1 || i > total) return;
            try { c.App.ActiveWindow.View.GotoSlide(i); } catch { }
        }

        public static void SetStatus(bool ok, string s) { StatusOk = ok; Status = s; }

        // ---------- API usada pelo servidor ----------

        public static string State()
        {
            return Locked<string>(() =>
            {
                Ctx c = GetCtx();
                if (c == null)
                {
                    SetStatus(false, "PowerPoint não está aberto.");
                    return "{\"ppt\":false}";
                }
                if (c.Pres == null)
                {
                    SetStatus(false, c.Protected
                        ? "Arquivo aberto em Modo de Exibição Protegido: clique em \"Habilitar Edição\"."
                        : "PowerPoint aberto, mas sem apresentação.");
                    return "{\"ppt\":true,\"pres\":false,\"pv\":" + (c.Protected ? "true" : "false") + "}";
                }

                dynamic pres = c.Pres;
                string name = (string)pres.Name;
                int total = (int)pres.Slides.Count;
                string key = Key(pres);

                int cur = total > 0 ? 1 : 0, vstate = 0;
                bool ended = false;
                if (total > 0)
                {
                    if (c.InShow)
                    {
                        vstate = (int)c.View.State;
                        if (vstate == ppSlideShowDone) ended = true;
                        else
                        {
                            try { cur = (int)c.View.Slide.SlideIndex; } catch { ended = true; }
                        }
                        if (ended) cur = total;
                        cur = Math.Max(1, Math.Min(total, cur));
                    }
                    else cur = EditCur(c, total);
                }

                int prev = 0, next = 0;
                if (total > 0)
                {
                    if (ended) prev = cur; // "Voltar" no fim volta para o último slide
                    else
                    {
                        prev = Neighbor(pres, cur, -1, total);
                        next = Neighbor(pres, cur, 1, total);
                    }
                }

                double ratio = 16.0 / 9.0;
                try { ratio = (double)pres.PageSetup.SlideWidth / (double)pres.PageSetup.SlideHeight; } catch { }

                bool black = vstate == ppSlideShowBlackScreen || vstate == ppSlideShowWhiteScreen;

                if (c.InShow)
                    SetStatus(true, ended ? "Fim da apresentação: " + name
                                          : "Apresentando: " + name + " (slide " + cur + " de " + total + ")");
                else
                    SetStatus(true, "Aberto (apresentação não iniciada): " + name);

                if (key != prefetchKey) { prefetchKey = key; StartPrefetch(key, cur); }

                StringBuilder sb = new StringBuilder("{\"ppt\":true,\"pres\":true");
                sb.Append(",\"name\":").Append(Js(name));
                sb.Append(",\"k\":\"").Append(key).Append('"');
                sb.Append(",\"total\":").Append(total);
                sb.Append(",\"cur\":").Append(cur).Append(",\"curId\":").Append(SlideId(pres, cur));
                sb.Append(",\"prev\":").Append(prev).Append(",\"prevId\":").Append(SlideId(pres, prev));
                sb.Append(",\"next\":").Append(next).Append(",\"nextId\":").Append(SlideId(pres, next));
                sb.Append(",\"show\":").Append(c.InShow ? "true" : "false");
                sb.Append(",\"ended\":").Append(ended ? "true" : "false");
                sb.Append(",\"black\":").Append(black ? "true" : "false");
                sb.Append(",\"ratio\":").Append(ratio.ToString("0.####", CultureInfo.InvariantCulture));
                sb.Append('}');
                return sb.ToString();
            });
        }

        public static string Command(string a, int n)
        {
            Locked<bool>(() =>
            {
                Ctx c = GetCtx();
                if (c == null || c.Pres == null) return false;
                dynamic pres = c.Pres;
                int total = (int)pres.Slides.Count;
                if (total == 0) return false;
                n = Math.Max(0, Math.Min(total, n));

                switch (a)
                {
                    case "next":
                        if (c.InShow) { if ((int)c.View.State != ppSlideShowDone) c.View.Next(); }
                        else EditGoto(c, Neighbor(pres, EditCur(c, total), 1, total), total);
                        break;
                    case "prev":
                        if (c.InShow) c.View.Previous();
                        else EditGoto(c, Neighbor(pres, EditCur(c, total), -1, total), total);
                        break;
                    case "goto":
                        if (n >= 1)
                        {
                            if (c.InShow) c.View.GotoSlide(n);
                            else EditGoto(c, n, total);
                        }
                        break;
                    case "start":
                        if (!c.InShow)
                        {
                            dynamic w = pres.SlideShowSettings.Run();
                            if (n > 1)
                            {
                                for (int i = 0; i < 10; i++)
                                {
                                    try { w.View.GotoSlide(n); break; }
                                    catch { Thread.Sleep(150); }
                                }
                            }
                        }
                        break;
                    case "end":
                        if (c.InShow) c.View.Exit();
                        break;
                    case "black":
                        if (c.InShow)
                        {
                            int s = (int)c.View.State;
                            if (s != ppSlideShowDone)
                                c.View.State = (s == ppSlideShowBlackScreen) ? ppSlideShowRunning : ppSlideShowBlackScreen;
                        }
                        break;
                }
                return true;
            });
            return State();
        }

        /// <summary>Retângulo (na tela) onde o slide aparece na apresentação; vazio se não estiver apresentando.</summary>
        public static System.Drawing.Rectangle SlideRect()
        {
            return Locked<System.Drawing.Rectangle>(() =>
            {
                Ctx c = GetCtx();
                if (c == null || !c.InShow) return System.Drawing.Rectangle.Empty;
                IntPtr h = IntPtr.Zero;
                try
                {
                    dynamic w = c.App.SlideShowWindows.Item(1);
                    h = new IntPtr((int)w.HWND);
                }
                catch { } // algumas versões (ex.: Office 365) não expõem HWND pela automação
                if (h == IntPtr.Zero) h = Native.FindSlideShowWindow();
                if (h == IntPtr.Zero) return System.Drawing.Rectangle.Empty;
                System.Drawing.Rectangle r = Native.ClientScreenRect(h);
                if (r.Width <= 0 || r.Height <= 0) return System.Drawing.Rectangle.Empty;

                double ratio = 16.0 / 9.0;
                try { ratio = (double)c.Pres.PageSetup.SlideWidth / (double)c.Pres.PageSetup.SlideHeight; } catch { }
                // O slide fica centralizado; sobram faixas pretas se a proporção da tela for diferente.
                int sw = r.Width, sh = r.Height;
                if ((double)r.Width / r.Height > ratio) sw = (int)Math.Round(r.Height * ratio);
                else sh = (int)Math.Round(r.Width / ratio);
                return new System.Drawing.Rectangle(r.X + (r.Width - sw) / 2, r.Y + (r.Height - sh) / 2, sw, sh);
            });
        }

        public static string Slides()
        {
            return Locked<string>(() =>
            {
                Ctx c = GetCtx();
                if (c == null || c.Pres == null) return "{\"k\":\"\",\"items\":[]}";
                dynamic pres = c.Pres;
                int total = (int)pres.Slides.Count;
                StringBuilder sb = new StringBuilder();
                sb.Append("{\"k\":\"").Append(Key(pres)).Append("\",\"items\":[");
                for (int i = 1; i <= total; i++)
                {
                    dynamic s = pres.Slides.Item(i);
                    if (i > 1) sb.Append(',');
                    sb.Append('[').Append(i).Append(',').Append((int)s.SlideID).Append(',')
                      .Append(IsHidden(pres, i) ? 1 : 0).Append(']');
                }
                sb.Append("]}");
                return sb.ToString();
            });
        }

        /// <summary>Caminho de um JPG do slide (gera e guarda em cache se preciso). Null se não existir mais.</summary>
        public static string GetImage(string key, int id)
        {
            // A chave vira nome de pasta: só aceita o formato gerado por Key() (16 dígitos hexadecimais).
            if (key == null || !System.Text.RegularExpressions.Regex.IsMatch(key, "^[0-9a-f]{16}$")) return null;
            string dir = Path.Combine(CacheRoot, key);
            string file = Path.Combine(dir, id + ".jpg");
            if (File.Exists(file)) return file;

            return Locked<string>(() =>
            {
                if (File.Exists(file)) return file;
                Ctx c = GetCtx();
                if (c == null || c.Pres == null) return null;
                dynamic pres = c.Pres;
                if (Key(pres) != key) return null;

                dynamic slide;
                try { slide = pres.Slides.FindBySlideID(id); } catch { return null; }

                double w = 16, h = 9;
                try { w = (double)pres.PageSetup.SlideWidth; h = (double)pres.PageSetup.SlideHeight; } catch { }
                int height = (int)Math.Round(ImageWidth * h / w);

                Directory.CreateDirectory(dir);
                string tmp = Path.Combine(dir, id + "." + Guid.NewGuid().ToString("N") + ".tmp.jpg");
                slide.Export(tmp, "JPG", ImageWidth, height);
                try { File.Move(tmp, file); } catch { try { File.Delete(tmp); } catch { } }
                return File.Exists(file) ? file : null;
            });
        }

        /// <summary>Gera todas as imagens em segundo plano, uma por vez, sem travar os comandos.</summary>
        static void StartPrefetch(string key, int startAt)
        {
            Thread t = new Thread(() =>
            {
                try
                {
                    List<int> ids = Locked<List<int>>(() =>
                    {
                        List<int> l = new List<int>();
                        Ctx c = GetCtx();
                        if (c == null || c.Pres == null) return l;
                        dynamic pres = c.Pres;
                        int total = (int)pres.Slides.Count;
                        for (int k = 0; k < total; k++)
                        {
                            int i = ((startAt - 1 + k) % total) + 1; // começa pelo slide atual
                            l.Add((int)pres.Slides.Item(i).SlideID);
                        }
                        return l;
                    });
                    foreach (int id in ids)
                    {
                        if (prefetchKey != key) return;
                        if (GetImage(key, id) == null) return;
                        Thread.Sleep(40);
                    }
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
        }

        public static void ClearCache()
        {
            lock (Gate)
            {
                prefetchKey = null;
                try { if (Directory.Exists(CacheRoot)) Directory.Delete(CacheRoot, true); } catch { }
            }
        }

        // ---------- utilidades ----------

        public static string Friendly(Exception e)
        {
            if (e is COMException)
                return "O PowerPoint não respondeu. Feche qualquer caixa de diálogo aberta no PowerPoint e tente de novo.";
            if (e is Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
                return "Esta versão do PowerPoint não aceitou o comando.";
            return e.Message;
        }

        public static string Js(string s)
        {
            if (s == null) return "null";
            StringBuilder sb = new StringBuilder("\"");
            foreach (char ch in s)
            {
                switch (ch)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (ch < 0x20 || ch == '<' || ch == '>') sb.Append("\\u").Append(((int)ch).ToString("x4"));
                        else sb.Append(ch);
                        break;
                }
            }
            return sb.Append('"').ToString();
        }
    }
}
