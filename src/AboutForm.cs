using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ControlPpt
{
    /// <summary>Janela "Sobre": ícone, versão, texto, autor, licença e link para o código-fonte.</summary>
    class AboutForm : Form
    {
        readonly bool dark = Theme.IsDark();

        public AboutForm()
        {
            Text = "Sobre o Control.ppt";
            Font = new Font("Segoe UI", 10F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            Color back = dark ? Color.FromArgb(32, 32, 32) : Color.White;
            Color text = dark ? Color.FromArgb(240, 240, 245) : Color.FromArgb(20, 20, 25);
            Color muted = dark ? Color.FromArgb(165, 170, 180) : Color.FromArgb(100, 100, 110);
            Color link = dark ? Color.FromArgb(96, 165, 250) : Color.FromArgb(29, 78, 216);
            BackColor = back;

            TableLayoutPanel t = new TableLayoutPanel();
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            t.ColumnCount = 2;
            t.Padding = new Padding(22, 20, 24, 18);
            Controls.Add(t);

            PictureBox pic = new PictureBox();
            pic.Size = new Size(72, 72);
            pic.Image = DrawLogo(72);
            pic.Margin = new Padding(0, 4, 18, 0);
            t.Controls.Add(pic, 0, 0);
            t.SetRowSpan(pic, 8);

            int row = 0;
            t.Controls.Add(L("Control.ppt", 18F, FontStyle.Bold, text, new Padding(0)), 1, row++);
            t.Controls.Add(L("versão " + Program.Version, 9.5F, FontStyle.Regular, muted, new Padding(1, 0, 0, 10)), 1, row++);
            t.Controls.Add(L(Program.AboutText, 10F, FontStyle.Regular, text, new Padding(1, 0, 0, 8)), 1, row++);
            t.Controls.Add(L("Criado por " + Program.Author + ".", 10F, FontStyle.Bold, text, new Padding(1, 0, 0, 8)), 1, row++);
            t.Controls.Add(L(Program.LicenseText, 9F, FontStyle.Regular, muted, new Padding(1, 0, 0, 8)), 1, row++);
            t.Controls.Add(L(Program.CreditsText, 8.5F, FontStyle.Regular, muted, new Padding(1, 0, 0, 8)), 1, row++);

            if (Program.RepoUrl.Length > 0)
            {
                FlowLayoutPanel repoRow = new FlowLayoutPanel();
                repoRow.AutoSize = true;
                repoRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
                repoRow.WrapContents = false;
                repoRow.Margin = new Padding(1, 0, 0, 10);

                Bitmap gh = GitHubMark(20, link);
                if (gh != null)
                {
                    PictureBox ghPic = new PictureBox();
                    ghPic.Size = new Size(20, 20);
                    ghPic.Image = gh;
                    ghPic.Cursor = Cursors.Hand;
                    ghPic.Margin = new Padding(0, 1, 6, 0);
                    ghPic.Click += (s, e) => OpenRepo();
                    repoRow.Controls.Add(ghPic);
                }
                LinkLabel repo = new LinkLabel();
                repo.Text = "Código-fonte no GitHub";
                repo.AutoSize = true;
                repo.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                repo.LinkColor = repo.ActiveLinkColor = repo.VisitedLinkColor = link;
                repo.Margin = new Padding(0, 1, 0, 0);
                repo.LinkClicked += (s, e) => OpenRepo();
                repoRow.Controls.Add(repo);
                t.Controls.Add(repoRow, 1, row++);
            }

            Button ok = new Button();
            ok.Text = "OK";
            ok.Size = new Size(96, 32);
            ok.Anchor = AnchorStyles.Right;
            ok.DialogResult = DialogResult.OK;
            ok.Margin = new Padding(0, 4, 0, 0);
            if (dark)
            {
                ok.FlatStyle = FlatStyle.Flat;
                ok.BackColor = Color.FromArgb(52, 52, 52);
                ok.ForeColor = text;
                ok.FlatAppearance.BorderColor = Color.FromArgb(85, 85, 85);
                ok.FlatAppearance.MouseOverBackColor = Color.FromArgb(68, 68, 68);
            }
            t.Controls.Add(ok, 1, row);
            AcceptButton = ok;
            CancelButton = ok;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Theme.SetDarkTitleBar(Handle, dark);
        }

        void OpenRepo()
        {
            try { Process.Start(Program.RepoUrl); }
            catch (Exception ex) { MessageBox.Show(this, "Não consegui abrir o navegador: " + ex.Message, "Control.ppt"); }
        }

        /// <summary>Ícone do GitHub (PNG embutido, preto com transparência) na cor pedida e no tamanho pedido.</summary>
        static Bitmap GitHubMark(int size, Color color)
        {
            try
            {
                using (System.IO.Stream st = typeof(AboutForm).Assembly.GetManifestResourceStream("ControlPpt.github.png"))
                {
                    if (st == null) return null;
                    using (Bitmap src = new Bitmap(st))
                    using (Bitmap tinted = new Bitmap(src.Width, src.Height))
                    {
                        for (int y = 0; y < src.Height; y++)
                            for (int x = 0; x < src.Width; x++)
                                tinted.SetPixel(x, y, Color.FromArgb(src.GetPixel(x, y).A, color));
                        Bitmap outBmp = new Bitmap(size, size);
                        using (Graphics g = Graphics.FromImage(outBmp))
                        {
                            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                            g.DrawImage(tinted, 0, 0, size, size);
                        }
                        return outBmp;
                    }
                }
            }
            catch { return null; }
        }

        static Label L(string s, float size, FontStyle style, Color color, Padding margin)
        {
            Label l = new Label();
            l.Text = s;
            l.AutoSize = true;
            l.MaximumSize = new Size(380, 0);
            l.Font = new Font("Segoe UI", size, style);
            l.ForeColor = color;
            l.Margin = margin;
            return l;
        }

        /// <summary>Mesmo desenho do ícone do programa (círculo azul com "play"), nítido em qualquer tamanho.</summary>
        static Bitmap DrawLogo(int s)
        {
            Bitmap bmp = new Bitmap(s, s);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (SolidBrush b = new SolidBrush(Color.FromArgb(29, 78, 216))) g.FillEllipse(b, 1, 1, s - 2, s - 2);
                g.FillPolygon(Brushes.White, new PointF[] {
                    new PointF(s * 0.38f, s * 0.27f), new PointF(s * 0.76f, s * 0.50f), new PointF(s * 0.38f, s * 0.73f) });
            }
            return bmp;
        }
    }
}
