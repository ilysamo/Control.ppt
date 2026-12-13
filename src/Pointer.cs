using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ControlPpt
{
    /// <summary>
    /// Ponteiro laser: recebe coordenadas do celular (0..1 dentro do slide) e move um ponto
    /// vermelho por cima da apresentação. O ponto é uma janelinha transparente que não pega
    /// cliques nem foco, então não atrapalha quem está operando OBS/Holyrics no mesmo PC.
    /// </summary>
    static class Pointer
    {
        static Control host;
        static Dot dot;
        static Rectangle area = Rectangle.Empty;
        static int lastTick;

        public static void Init(Control uiHost)
        {
            host = uiHost;
            dot = new Dot();
            System.Windows.Forms.Timer watchdog = new System.Windows.Forms.Timer();
            watchdog.Interval = 500;
            // Se a conexão cair com o dedo na tela, o ponto não fica preso no telão.
            watchdog.Tick += (s, e) =>
            {
                if (dot.IsOn && unchecked(Environment.TickCount - lastTick) > 2500) dot.HideDot();
            };
            watchdog.Start();
        }

        /// <summary>Mensagens: "d x y" (encostou), "m x y" (moveu), "u" (soltou). x,y de 0 a 1.</summary>
        public static void Handle(string msg)
        {
            string[] p = msg.Trim().Split(' ');
            if (p.Length == 0) return;
            if (p[0] == "u") { Up(); return; }
            if ((p[0] != "d" && p[0] != "m") || p.Length < 3) return;

            double x, y;
            if (!double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x) ||
                !double.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) return;

            Msgs++;
            if (p[0] == "d" || area.IsEmpty)
            {
                try
                {
                    area = Ppt.SlideRect();
                    Info = area.IsEmpty ? "a apresentação não está em andamento"
                                        : "slide na tela em " + area.X + "," + area.Y + " (" + area.Width + "x" + area.Height + ")";
                }
                catch (Exception ex)
                {
                    area = Rectangle.Empty;
                    Info = "erro ao localizar o slide: " + ex.Message;
                }
            }
            Rectangle a = area;
            if (a.IsEmpty) return;

            x = Math.Max(0, Math.Min(1, x));
            y = Math.Max(0, Math.Min(1, y));
            Point pt = new Point(a.X + (int)Math.Round(x * a.Width), a.Y + (int)Math.Round(y * a.Height));
            int diameter = Math.Max(22, a.Height / 34); // ~32 px num telão 1080p, ~42 px em 1440p
            lastTick = Environment.TickCount;
            Ui(() => dot.MoveTo(pt, diameter));
        }

        public static volatile int Msgs;
        public static int Connections; // celulares com a tela do ponteiro aberta agora
        public static volatile string Info = "";

        /// <summary>Diagnóstico: mostra o ponto num ponto da tela por ~2,5 s, sem PowerPoint.</summary>
        public static void TestAt(Point screenPt)
        {
            lastTick = Environment.TickCount;
            Ui(() => dot.MoveTo(screenPt, 40));
        }

        public static bool DotVisible { get { return dot != null && dot.IsOn; } }

        public static void Up()
        {
            Ui(() => dot.HideDot());
        }

        static void Ui(Action a)
        {
            try { if (host != null && host.IsHandleCreated) host.BeginInvoke(a); } catch { }
        }
    }

    /// <summary>
    /// O ponto: janela redonda (recortada em círculo), levemente translúcida, sempre na frente,
    /// que deixa os cliques passarem e nunca pega o foco.
    /// </summary>
    class Dot : Form
    {
        int d = 0;        // diâmetro atual, em pixels reais do monitor
        public bool IsOn;

        public Dot()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            BackColor = Color.FromArgb(150, 0, 0);
            Opacity = 0.9; // deixa a janela "layered", necessário para os cliques atravessarem
            Bounds = new Rectangle(-300, -300, 30, 30);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            // Janela criada em modo "per-monitor DPI": trabalha em pixels reais em qualquer monitor/escala.
            IntPtr old = Native.PerMonitorDpi();
            try { IntPtr h = Handle; SetDiameter(30); }
            finally { Native.RestoreDpi(old); }
        }

        void SetDiameter(int nd)
        {
            if (nd == d) return;
            d = nd;
            Native.SetWindowRgn(Handle, Native.CreateEllipticRgn(0, 0, d + 1, d + 1), true);
            Invalidate();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                // TRANSPARENT (cliques passam) | TOOLWINDOW (fora do Alt+Tab) | NOACTIVATE
                cp.ExStyle |= 0x20 | 0x80 | 0x08000000;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(150, 0, 0));
            float ring = Math.Max(2f, d * 0.12f), hot = Math.Max(5f, d * 0.3f);
            using (SolidBrush core = new SolidBrush(Color.FromArgb(255, 30, 30)))
                g.FillEllipse(core, ring, ring, d - 2 * ring, d - 2 * ring);
            using (SolidBrush h = new SolidBrush(Color.FromArgb(255, 215, 215)))
                g.FillEllipse(h, (d - hot) / 2f, (d - hot) / 2f, hot, hot);
        }

        /// <summary>Centro e diâmetro em pixels reais da tela.</summary>
        public void MoveTo(Point center, int diameter)
        {
            IntPtr old = Native.PerMonitorDpi();
            try
            {
                SetDiameter(diameter);
                Native.SetWindowPos(Handle, Native.HWND_TOPMOST, center.X - d / 2, center.Y - d / 2, d, d, Native.SWP_NOACTIVATE);
                if (!IsOn)
                {
                    Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE);
                    IsOn = true;
                }
            }
            finally { Native.RestoreDpi(old); }
        }

        public void HideDot()
        {
            if (!IsOn) return;
            Native.ShowWindow(Handle, Native.SW_HIDE);
            IsOn = false;
        }

    }

    static class Native
    {
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOSIZE = 0x1, SWP_NOACTIVATE = 0x10;
        public const int SW_HIDE = 0, SW_SHOWNOACTIVATE = 4;

        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int x, y; }
        [StructLayout(LayoutKind.Sequential)] public struct SIZE { public int cx, cy; }
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int left, top, right, bottom; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION { public byte BlendOp, BlendFlags, SourceConstantAlpha, AlphaFormat; }

        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("user32.dll")]
        public static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref POINT pDst, ref SIZE size, IntPtr src, ref POINT pSrc, int key, ref BLENDFUNCTION blend, int flags);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr obj);

        [DllImport("user32.dll")] public static extern int SetWindowRgn(IntPtr h, IntPtr rgn, bool redraw);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateEllipticRgn(int l, int t, int r, int b);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr ctx);

        /// <summary>
        /// Coloca a thread em modo "per-monitor DPI" (Windows 10 1607+): coordenadas em pixels reais,
        /// iguais em todos os monitores, mesmo com escalas diferentes (ex.: notebook 150% + telão 100%).
        /// </summary>
        public static IntPtr PerMonitorDpi()
        {
            try { return SetThreadDpiAwarenessContext(new IntPtr(-4)); } // PER_MONITOR_AWARE_V2
            catch { return IntPtr.Zero; }                                 // Windows antigo: segue sem
        }

        public static void RestoreDpi(IntPtr old)
        {
            if (old == IntPtr.Zero) return;
            try { SetThreadDpiAwarenessContext(old); } catch { }
        }

        [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);

        delegate bool EnumProc(IntPtr h, IntPtr l);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, System.Text.StringBuilder s, int n);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);

        /// <summary>
        /// Acha a janela da apresentação (classe "screenClass") entre as janelas do PowerPoint.
        /// A do Modo do Apresentador tem outra classe, então fica de fora. Se houver mais de uma, pega a maior.
        /// </summary>
        public static IntPtr FindSlideShowWindow()
        {
            HashSet<uint> pids = new HashSet<uint>();
            foreach (System.Diagnostics.Process p in System.Diagnostics.Process.GetProcessesByName("POWERPNT"))
            {
                pids.Add((uint)p.Id);
                p.Dispose();
            }
            if (pids.Count == 0) return IntPtr.Zero;

            IntPtr best = IntPtr.Zero;
            long bestArea = 0;
            System.Text.StringBuilder cls = new System.Text.StringBuilder(64);
            EnumWindows((h, l) =>
            {
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                if (!pids.Contains(pid) || !IsWindowVisible(h)) return true;
                cls.Length = 0;
                GetClassName(h, cls, cls.Capacity);
                if (cls.ToString() != "screenClass") return true;
                Rectangle r = ClientScreenRect(h);
                long area = (long)r.Width * r.Height;
                if (area > bestArea) { bestArea = area; best = h; }
                return true;
            }, IntPtr.Zero);
            return best;
        }

        public static Size PrimaryScreenPixels()
        {
            IntPtr old = PerMonitorDpi();
            try { return new Size(GetSystemMetrics(0), GetSystemMetrics(1)); }
            finally { RestoreDpi(old); }
        }

        /// <summary>Área interna de uma janela, em pixels reais da tela.</summary>
        public static Rectangle ClientScreenRect(IntPtr h)
        {
            IntPtr old = PerMonitorDpi();
            try
            {
                RECT r;
                if (!GetClientRect(h, out r)) return Rectangle.Empty;
                POINT p = new POINT { x = 0, y = 0 };
                if (!ClientToScreen(h, ref p)) return Rectangle.Empty;
                return new Rectangle(p.x, p.y, r.right - r.left, r.bottom - r.top);
            }
            finally { RestoreDpi(old); }
        }
    }
}

