using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ControlPpt
{
    class MainForm : Form
    {
        readonly WebServer server = new WebServer();
        readonly NotifyIcon tray;
        readonly Label lblUrl, lblOther, lblPin, lblStatus, lblNet, lblPtr;
        readonly Button btnInstall;
        readonly CheckBox chkStartup;
        readonly System.Windows.Forms.Timer timer;
        readonly PictureBox picQr;
        readonly ToolTip tips = new ToolTip();
        string qrText = "";
        bool startHidden, exiting, balloonShown;
        int polling;

        // Cores atuais (trocam conforme o tema claro/escuro do Windows: ver SetPalette).
        static Color Back, Text1, Blue, Gray, Faint, Green, Orange, BtnBack, BtnLine, BtnHover;
        bool dark;
        readonly ContextMenuStrip menu;

        public MainForm(bool hidden)
        {
            startHidden = hidden;
            dark = Theme.IsDark();
            SetPalette(dark);
            Text = "Control.ppt";
            Font = new Font("Segoe UI", 10F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = Back;
            Icon appIcon = AppIcon();
            Icon = appIcon;

            FlowLayoutPanel outer = Row();
            outer.Padding = new Padding(20, 16, 20, 16);
            Controls.Add(outer);
            FlowLayoutPanel flow = Column();
            flow.Margin = new Padding(0, 0, 24, 0);
            outer.Controls.Add(flow);

            FlowLayoutPanel qrCol = Column();
            qrCol.Margin = new Padding(0, 10, 0, 0);
            picQr = new PictureBox();
            picQr.Size = new Size(220, 220);
            picQr.SizeMode = PictureBoxSizeMode.Zoom;
            picQr.BorderStyle = BorderStyle.FixedSingle;
            picQr.Cursor = Cursors.Hand;
            picQr.Click += (s, e) => OpenQrPage();
            qrCol.Controls.Add(picQr);
            Label qrCap = MakeLabel("Ou aponte a câmera do celular\npara este QR Code (já entra com o PIN)", 9F, FontStyle.Regular, Gray);
            qrCap.MaximumSize = new Size(220, 0);
            qrCap.TextAlign = ContentAlignment.MiddleCenter;
            qrCol.Controls.Add(qrCap);
            Button btnQr = new Button();
            btnQr.Text = "Abrir QR Code em tela grande";
            btnQr.AutoSize = true;
            btnQr.Click += (s, e) => OpenQrPage();
            qrCol.Controls.Add(btnQr);
            outer.Controls.Add(qrCol);

            flow.Controls.Add(MakeLabel("Control.ppt", 18F, FontStyle.Bold, Text1));
            flow.Controls.Add(MakeLabel("Passe os slides do PowerPoint pelo celular", 10F, FontStyle.Regular, Gray));
            flow.Controls.Add(Spacer(10));

            flow.Controls.Add(MakeLabel("1.  Conecte o celular no mesmo Wi-Fi deste computador.", 10.5F, FontStyle.Regular, Text1));
            flow.Controls.Add(MakeLabel("2.  No navegador do celular, digite:", 10.5F, FontStyle.Regular, Text1));
            lblUrl = MakeLabel("...", 22F, FontStyle.Bold, Blue);
            lblUrl.Margin = new Padding(18, 2, 0, 0);
            flow.Controls.Add(lblUrl);
            lblOther = MakeLabel("", 9F, FontStyle.Regular, Gray);
            lblOther.Margin = new Padding(20, 0, 0, 4);
            flow.Controls.Add(lblOther);

            FlowLayoutPanel pinRow = Row();
            pinRow.Controls.Add(MakeLabel("3.  Digite o PIN:", 10.5F, FontStyle.Regular, Text1));
            lblPin = MakeLabel(Settings.Pin, 22F, FontStyle.Bold, Blue);
            lblPin.Margin = new Padding(8, 0, 12, 0);
            pinRow.Controls.Add(lblPin);
            Button btnPin = new Button();
            btnPin.Text = "Trocar PIN";
            btnPin.AutoSize = true;
            btnPin.Margin = new Padding(0, 8, 0, 0);
            btnPin.Click += (s, e) =>
            {
                if (MessageBox.Show("Gerar um PIN novo? Os celulares conectados vão precisar digitar o novo PIN.",
                        "Control.ppt", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    Settings.NewPin();
                    lblPin.Text = Settings.Pin;
                }
            };
            pinRow.Controls.Add(btnPin);
            flow.Controls.Add(pinRow);
            flow.Controls.Add(Spacer(6));

            lblStatus = MakeLabel(Ppt.Status, 10F, FontStyle.Bold, Gray);
            flow.Controls.Add(lblStatus);
            lblPtr = MakeLabel("Ponteiro: desativado", 10F, FontStyle.Bold, Gray);
            flow.Controls.Add(lblPtr);

            lblNet = MakeLabel("", 10F, FontStyle.Regular, Orange);
            flow.Controls.Add(lblNet);
            btnInstall = new Button();
            btnInstall.Text = "Instalar e liberar para o celular (pede permissão de administrador)";
            btnInstall.AutoSize = true;
            btnInstall.Padding = new Padding(6, 3, 6, 3);
            btnInstall.Click += (s, e) => InstallNow();
            flow.Controls.Add(btnInstall);

            flow.Controls.Add(Spacer(6));
            // Opções: cada mudança é gravada na hora (registro do usuário no Windows).
            CheckBox chkHidden = new CheckBox();
            chkHidden.Text = "Iniciar Oculto";
            flow.Controls.Add(OptionRow(chkHidden,
                "Iniciar na bandeja do sistema sem abrir a janela."));

            chkStartup = new CheckBox();
            chkStartup.Text = "Iniciar na Inicialização";
            if (AppPackage.IsPackaged)
            {
                // Versão da Store: o Windows controla a inicialização (Configurações > Aplicativos > Inicialização).
                LinkLabel startLink = new LinkLabel();
                startLink.Text = "Iniciar na Inicialização: ligar em Configurações > Aplicativos > Inicialização";
                startLink.AutoSize = true;
                startLink.Margin = new Padding(0, 4, 0, 4);
                startLink.LinkClicked += (s, e) => { try { Process.Start("ms-settings:startupapps"); } catch { } };
                tips.SetToolTip(startLink, "Ative o Control.ppt na lista para ele abrir sozinho quando você fizer login no computador.");
                flow.Controls.Add(startLink);
            }
            else
            {
                chkStartup.Checked = Settings.StartWithWindows;
                flow.Controls.Add(OptionRow(chkStartup,
                    "Iniciar automaticamente o Control.ppt quando você fizer login no seu computador."));
            }

            CheckBox chkTrayIcon = new CheckBox();
            chkTrayIcon.Text = "Mostrar ícone na bandeja";
            flow.Controls.Add(OptionRow(chkTrayIcon,
                "Exibir o ícone do Control.ppt na bandeja do sistema (no lugar do botão na barra de tarefas)."));

            // "Iniciar Oculto" depende do ícone na bandeja (senão o programa ficaria invisível).
            bool trayIcon = Settings.ShowTrayIcon;
            chkTrayIcon.Checked = trayIcon;
            chkHidden.Checked = trayIcon && Settings.StartHidden;

            chkHidden.CheckedChanged += (s, e) =>
            {
                Save(() => Settings.StartHidden = chkHidden.Checked);
                if (chkHidden.Checked && !chkTrayIcon.Checked) chkTrayIcon.Checked = true;
            };
            chkStartup.CheckedChanged += (s, e) => Save(() => Settings.StartWithWindows = chkStartup.Checked);
            chkTrayIcon.CheckedChanged += (s, e) =>
            {
                Save(() => Settings.ShowTrayIcon = chkTrayIcon.Checked);
                tray.Visible = chkTrayIcon.Checked;
                ShowInTaskbar = !chkTrayIcon.Checked; // mora na bandeja OU na barra de tarefas, não nos dois
                if (!chkTrayIcon.Checked && chkHidden.Checked) chkHidden.Checked = false;
            };

            FlowLayoutPanel btnRow = Row();
            btnRow.Margin = new Padding(0, 8, 0, 0);
            Button btnTest = new Button();
            btnTest.Text = "Testar neste computador";
            btnTest.AutoSize = true;
            btnTest.Click += (s, e) =>
            {
                try { Process.Start("http://localhost:" + Program.Port + "/#pin=" + Settings.Pin); } catch { }
            };
            Button btnHide = new Button();
            btnHide.Text = "Esconder (continua ligado)";
            btnHide.AutoSize = true;
            btnHide.Click += (s, e) => HideWindow();
            Button btnExit = new Button();
            btnExit.Text = "Sair";
            btnExit.AutoSize = true;
            btnExit.Click += (s, e) => ConfirmExit();
            btnRow.Controls.Add(btnTest);
            btnRow.Controls.Add(btnHide);
            btnRow.Controls.Add(btnExit);
            flow.Controls.Add(btnRow);

            FlowLayoutPanel footRow = Row();
            footRow.Margin = new Padding(0, 10, 0, 0);
            Label ver = MakeLabel("versão " + Program.Version + "  •  porta " + Program.Port + "  •  por " + Program.Author + "  •",
                                  8.5F, FontStyle.Regular, Faint);
            footRow.Controls.Add(ver);
            LinkLabel about = new LinkLabel();
            about.Text = "Sobre";
            about.AutoSize = true;
            about.Font = new Font("Segoe UI", 8.5F);
            about.Margin = new Padding(0, 2, 0, 2);
            about.LinkClicked += (s, e) => Program.ShowAbout(this);
            footRow.Controls.Add(about);
            flow.Controls.Add(footRow);

            tray = new NotifyIcon();
            tray.Icon = appIcon;
            tray.Text = "Control.ppt";
            menu = new ContextMenuStrip();
            ToolStripItem open = menu.Items.Add("Abrir Control.ppt", null, (s, e) => ShowMain());
            open.Font = new Font(open.Font, FontStyle.Bold);
            menu.Items.Add("Mostrar QR Code para o celular", null, (s, e) => OpenQrPage());
            menu.Items.Add("Sobre o Control.ppt", null, (s, e) => Program.ShowAbout(Visible ? this : null));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Finalizar (desliga o controle pelo celular)", null, (s, e) => ExitApp());
            tray.ContextMenuStrip = menu;
            tray.DoubleClick += (s, e) => ShowMain();
            tray.Visible = Settings.ShowTrayIcon;
            ShowInTaskbar = !tray.Visible; // com ícone na bandeja, sem botão na barra de tarefas

            ApplyTheme();
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;

            Ppt.ClearCache();
            Pointer.Init(this);
            server.Start();
            RefreshInfo();

            if (!IsHandleCreated) CreateHandle(); // garante o handle mesmo começando escondido
            ListenForShowRequests();
            if (startHidden && TrayOn)
            {
                balloonShown = true;
                tray.ShowBalloonTip(4000, "Control.ppt ligado",
                    "Está aqui na bandeja. Clique no ícone para abrir ou mostrar o QR Code.", ToolTipIcon.Info);
            }
            timer = new System.Windows.Forms.Timer();
            timer.Interval = 2000;
            timer.Tick += (s, e) => Poll();
            timer.Start();
            Poll();
        }

        // "Iniciar oculto": a janela não aparece na abertura
        protected override void SetVisibleCore(bool value)
        {
            if (startHidden)
            {
                startHidden = false;
                value = false;
            }
            base.SetVisibleCore(value);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!exiting && e.CloseReason == CloseReason.UserClosing)
            {
                if (TrayOn)
                {
                    e.Cancel = true;
                    HideToTray();
                    return;
                }
                if (!AskExit()) { e.Cancel = true; return; }
                exiting = true;
            }
            timer.Stop();
            tray.Visible = false;
            server.Stop();
            base.OnFormClosing(e);
        }

        bool TrayOn { get { return tray != null && tray.Visible; } }

        // Com ícone na bandeja: minimizar = esconder ali. Sem ícone: minimiza normal na barra de tarefas.
        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized && Visible && TrayOn) HideToTray();
        }

        void HideWindow()
        {
            if (TrayOn) HideToTray();
            else WindowState = FormWindowState.Minimized;
        }

        void HideToTray()
        {
            Hide();
            if (!balloonShown)
            {
                balloonShown = true;
                tray.ShowBalloonTip(5000, "O Control.ppt continua ligado",
                    "O controle pelo celular continua funcionando. Clique com o botão direito neste ícone para abrir, mostrar o QR Code ou finalizar.",
                    ToolTipIcon.Info);
            }
        }

        void ShowMain()
        {
            Show();
            BringToFrontNow();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            BringToFrontNow();
        }

        /// <summary>
        /// Traz a janela para a frente de verdade. Sem isso, o Windows pode abri-la atrás das outras
        /// (só piscando na barra de tarefas) se o usuário clicou em outra coisa enquanto o programa carregava.
        /// </summary>
        void BringToFrontNow()
        {
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            TopMost = true;   // sobe acima de tudo por um instante...
            TopMost = false;  // ...e volta ao normal, já na frente
            Activate();
        }

        void OpenQrPage()
        {
            try { Process.Start("http://localhost:" + Program.Port + "/qr"); }
            catch (Exception ex) { MessageBox.Show("Não consegui abrir o navegador: " + ex.Message, "Control.ppt"); }
        }

        /// <summary>Quando alguém abre o atalho de novo, a cópia nova sinaliza e esta mostra a janela.</summary>
        void ListenForShowRequests()
        {
            EventWaitHandle ev;
            try { ev = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowEventName); }
            catch { return; }
            Thread t = new Thread(() =>
            {
                while (true)
                {
                    ev.WaitOne();
                    try { BeginInvoke((Action)ShowMain); } catch { return; }
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        bool AskExit()
        {
            return MessageBox.Show(this, "Fechar o Control.ppt?\n\nO controle pelo celular vai parar de funcionar até abrir de novo.",
                    "Control.ppt", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        void ConfirmExit()
        {
            if (AskExit()) ExitApp();
        }

        static void Save(Action a)
        {
            try { a(); }
            catch (Exception ex) { MessageBox.Show("Não consegui gravar a opção: " + ex.Message, "Control.ppt"); }
        }

        /// <summary>Caixa de seleção + ⓘ com explicação ao parar o mouse.</summary>
        Control OptionRow(CheckBox cb, string help)
        {
            FlowLayoutPanel r = Row();
            cb.AutoSize = true;
            cb.Margin = new Padding(0, 2, 4, 2);
            Label info = new Label();
            info.Text = "ⓘ";
            info.AutoSize = true;
            info.Font = new Font("Segoe UI", 10.5F);
            info.ForeColor = Gray;
            info.Cursor = Cursors.Help;
            info.Margin = new Padding(0, 1, 0, 0);
            tips.SetToolTip(info, help);
            tips.SetToolTip(cb, help);
            r.Controls.Add(cb);
            r.Controls.Add(info);
            return r;
        }

        void ExitApp()
        {
            exiting = true;
            Application.Exit();
        }

        void Poll()
        {
            if (Interlocked.Exchange(ref polling, 1) == 1) return;
            ThreadPool.QueueUserWorkItem(o =>
            {
                try { Ppt.State(); }
                catch (Exception ex) { Ppt.SetStatus(false, Ppt.Friendly(ex)); }
                finally { Interlocked.Exchange(ref polling, 0); }
                try { BeginInvoke((Action)RefreshInfo); } catch { }
            });
        }

        void RefreshInfo()
        {
            List<string> addrs = WebServer.Addresses();
            string url = addrs.Count > 0 ? "http://" + addrs[0] + ":" + Program.Port : "(sem rede)";
            SetText(lblUrl, url);
            string other = "";
            if (addrs.Count > 1)
            {
                List<string> rest = new List<string>();
                for (int i = 1; i < addrs.Count; i++) rest.Add(addrs[i] + ":" + Program.Port);
                other = "Se não abrir, tente: " + string.Join("   ", rest.ToArray());
            }
            SetText(lblOther, other);
            lblOther.Visible = other.Length > 0;

            string net;
            if (!server.Running)
                net = "Não foi possível ligar o servidor na porta " + Program.Port + ": " + server.Error;
            else if (!server.Lan)
                net = "Falta um passo: o celular ainda não consegue acessar este computador.\nClique no botão abaixo (só precisa fazer uma vez neste computador).";
            else
                net = "";
            SetText(lblNet, net);
            lblNet.Visible = net.Length > 0;
            btnInstall.Visible = server.Running && !server.Lan;

            SetText(lblStatus, "PowerPoint: " + Ppt.Status);
            bool ptrOn = Volatile.Read(ref Pointer.Connections) > 0;
            SetText(lblPtr, ptrOn ? "Ponteiro: ativado" : "Ponteiro: desativado");
            lblPtr.ForeColor = ptrOn ? Green : Gray;
            string ptrTip = Pointer.Msgs == 0 ? "Nenhum toque recebido ainda."
                                              : Pointer.Msgs + " movimentos recebidos • " + Pointer.Info;
            if (tips.GetToolTip(lblPtr) != ptrTip) tips.SetToolTip(lblPtr, ptrTip);
            lblStatus.ForeColor = Ppt.StatusOk ? Green : Gray;
            if (lblPin.Text != Settings.Pin) lblPin.Text = Settings.Pin;

            string want = addrs.Count > 0 && server.Running ? WebServer.PhoneUrl(addrs[0]) : "";
            if (want != qrText)
            {
                qrText = want;
                Image old = picQr.Image;
                picQr.Image = want.Length > 0 ? QrCode.ToBitmap(want, 6) : null;
                if (old != null) old.Dispose();
            }
        }

        void InstallNow()
        {
            int code = Program.RunElevated("--setup " + Process.GetCurrentProcess().Id);
            if (code != 0) return; // cancelado (2) ou erro já mostrado pelo instalador (1)

            exiting = true;
            timer.Stop();
            server.Stop();
            tray.Visible = false;
            Program.ReleaseSingleInstance();
            try { Process.Start(Setup.InstalledExe); } catch { }
            Application.Exit();
        }

        // ---------- tema claro/escuro (segue o Windows) ----------

        static void SetPalette(bool dark)
        {
            if (dark)
            {
                Back = Color.FromArgb(32, 32, 32);
                Text1 = Color.FromArgb(240, 240, 245);
                Blue = Color.FromArgb(96, 165, 250);
                Gray = Color.FromArgb(165, 170, 180);
                Faint = Color.FromArgb(115, 115, 125);
                Green = Color.FromArgb(74, 222, 128);
                Orange = Color.FromArgb(251, 146, 60);
                BtnBack = Color.FromArgb(52, 52, 52);
                BtnLine = Color.FromArgb(85, 85, 85);
                BtnHover = Color.FromArgb(68, 68, 68);
            }
            else
            {
                Back = Color.White;
                Text1 = Color.FromArgb(20, 20, 25);
                Blue = Color.FromArgb(29, 78, 216);
                Gray = Color.FromArgb(100, 100, 110);
                Faint = Color.FromArgb(170, 170, 178);
                Green = Color.FromArgb(21, 128, 61);
                Orange = Color.FromArgb(180, 83, 9);
                BtnBack = SystemColors.Control;
                BtnLine = SystemColors.ControlDark;
                BtnHover = SystemColors.ControlLight;
            }
        }

        static Color[] Palette() { return new Color[] { Text1, Blue, Gray, Faint, Green, Orange }; }

        /// <summary>Aplica as cores atuais; "old" é a paleta anterior, para trocar cada texto pela cor equivalente.</summary>
        void ApplyTheme(Color[] old = null)
        {
            BackColor = Back;
            Recolor(this, old ?? Palette(), Palette());

            if (dark)
            {
                menu.Renderer = new ToolStripProfessionalRenderer(new DarkMenuColors());
                foreach (ToolStripItem it in menu.Items) it.ForeColor = Text1;
            }
            else
            {
                menu.RenderMode = ToolStripRenderMode.ManagerRenderMode;
                foreach (ToolStripItem it in menu.Items) it.ForeColor = SystemColors.ControlText;
            }
            if (IsHandleCreated) Theme.SetDarkTitleBar(Handle, dark);
        }

        void Recolor(Control parent, Color[] old, Color[] now)
        {
            foreach (Control c in parent.Controls)
            {
                Button b = c as Button;
                LinkLabel link = c as LinkLabel;
                if (b != null)
                {
                    if (dark)
                    {
                        b.FlatStyle = FlatStyle.Flat;
                        b.BackColor = BtnBack;
                        b.ForeColor = Text1;
                        b.FlatAppearance.BorderColor = BtnLine;
                        b.FlatAppearance.MouseOverBackColor = BtnHover;
                        b.FlatAppearance.MouseDownBackColor = BtnLine;
                    }
                    else
                    {
                        b.FlatStyle = FlatStyle.Standard;
                        b.BackColor = SystemColors.Control;
                        b.UseVisualStyleBackColor = true;
                        b.ForeColor = SystemColors.ControlText;
                    }
                }
                else if (link != null)
                {
                    link.LinkColor = link.ActiveLinkColor = link.VisitedLinkColor = Blue;
                }
                else if (c is CheckBox)
                {
                    c.ForeColor = Text1;
                }
                else if (c is Label)
                {
                    int argb = c.ForeColor.ToArgb();
                    for (int i = 0; i < old.Length; i++)
                        if (old[i].ToArgb() == argb) { c.ForeColor = now[i]; break; }
                }
                Recolor(c, old, now);
            }
        }

        void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            bool d = Theme.IsDark();
            if (d == dark || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(() =>
                {
                    Color[] old = Palette();
                    dark = d;
                    SetPalette(d);
                    ApplyTheme(old);
                    Invalidate(true);
                }));
            }
            catch { }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.SetDarkTitleBar(Handle, dark);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
            base.OnFormClosed(e);
        }

        class DarkMenuColors : ProfessionalColorTable
        {
            static readonly Color Bg = Color.FromArgb(43, 43, 43), Sel = Color.FromArgb(65, 65, 65), Line = Color.FromArgb(70, 70, 70);
            public override Color ToolStripDropDownBackground { get { return Bg; } }
            public override Color ImageMarginGradientBegin { get { return Bg; } }
            public override Color ImageMarginGradientMiddle { get { return Bg; } }
            public override Color ImageMarginGradientEnd { get { return Bg; } }
            public override Color MenuBorder { get { return Line; } }
            public override Color MenuItemBorder { get { return Sel; } }
            public override Color MenuItemSelected { get { return Sel; } }
            public override Color SeparatorDark { get { return Line; } }
            public override Color SeparatorLight { get { return Bg; } }
        }

        // ---------- helpers de layout ----------

        static void SetText(Label l, string t)
        {
            if (l.Text != t) l.Text = t;
        }

        static Label MakeLabel(string text, float size, FontStyle style, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.MaximumSize = new Size(520, 0);
            l.Font = new Font("Segoe UI", size, style);
            l.ForeColor = color;
            l.Margin = new Padding(0, 2, 0, 2);
            return l;
        }

        static Control Spacer(int h)
        {
            Panel p = new Panel();
            p.Size = new Size(1, h);
            p.Margin = Padding.Empty;
            return p;
        }

        static FlowLayoutPanel Column()
        {
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.FlowDirection = FlowDirection.TopDown;
            f.WrapContents = false;
            f.AutoSize = true;
            f.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            return f;
        }

        static FlowLayoutPanel Row()
        {
            FlowLayoutPanel f = new FlowLayoutPanel();
            f.FlowDirection = FlowDirection.LeftToRight;
            f.WrapContents = false;
            f.AutoSize = true;
            f.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            f.Margin = new Padding(0);
            return f;
        }

        static Icon AppIcon()
        {
            try
            {
                Icon ic = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (ic != null) return ic;
            }
            catch { }
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Color.FromArgb(29, 78, 216))) g.FillEllipse(b, 1, 1, 30, 30);
                g.FillPolygon(Brushes.White, new Point[] { new Point(12, 9), new Point(24, 16), new Point(12, 23) });
            }
            return Icon.FromHandle(bmp.GetHicon());
        }
    }
}
