using System;
using System.Diagnostics;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

namespace ControlPpt
{
    static class Program
    {
        public const int Port = 8765;
        public const string Version = "1.3.0";
        public const string Author = "Anderson Oliveira";
        public const string AboutText =
            "Feito para as igrejas: passe os slides do PowerPoint pelo celular durante cultos, " +
            "celebrações e eventos, sem depender do teclado, mouse ou controle remoto.";

        public const string LicenseText =
            "Software livre e gratuito, sob a Licença MIT: pode usar, copiar, modificar e " +
            "distribuir à vontade, mantendo o aviso de autoria.";

        /// <summary>Créditos (no "Sobre" do computador; o do celular tem o mesmo texto em web/index.html).</summary>
        public const string CreditsText =
            "Créditos: o Control.ppt não usa bibliotecas de terceiros, só o .NET Framework e o PowerPoint, " +
            "da Microsoft. Instalador feito com o Inno Setup, software livre de Jordan Russell e Martijn Laan. " +
            "QR Code é marca registrada da DENSO WAVE. O logotipo do GitHub é marca da GitHub, Inc.";

        /// <summary>Endereço do código-fonte. Vazio = o link não aparece no "Sobre".</summary>
        public const string RepoUrl = "https://github.com/ilysamo/Control.ppt";

        public static void ShowAbout(IWin32Window owner)
        {
            using (AboutForm f = new AboutForm())
            {
                if (owner == null) f.StartPosition = FormStartPosition.CenterScreen;
                f.ShowDialog(owner);
            }
        }
        static Mutex mutex;

        [STAThread]
        static int Main(string[] args)
        {
            string cmd = args.Length > 0 ? args[0].ToLowerInvariant() : "";

            // Na versão da Microsoft Store quem instala/atualiza/remove é a própria Store.
            if (AppPackage.IsPackaged && (cmd == "--setup" || cmd == "--uninstall")) return 0;
            if (cmd == "--setup" || cmd == "--uninstall")
            {
                if (!IsAdmin()) return RunElevated(string.Join(" ", args));
                if (cmd == "--setup")
                {
                    int parent = 0;
                    if (args.Length > 1) int.TryParse(args[1], out parent);
                    return Setup.Install(parent);
                }
                return Setup.Uninstall();
            }

            bool autostart = cmd == "--autostart" || cmd == "--tray"; // --tray: versões antigas
            if (!autostart && OfferUpdate()) return 0;

            bool created;
            mutex = new Mutex(true, "ControlPpt_SingleInstance_" + Port, out created);
            if (!created)
            {
                // Já está aberto (talvez escondido na bandeja): pede para ele mostrar a janela.
                if (!autostart)
                {
                    // Esta cópia foi aberta pelo usuário, então pode passar a "vez" do primeiro plano para a outra.
                    try { AllowSetForegroundWindow(-1); } catch { }
                    try { EventWaitHandle.OpenExisting(ShowEventName).Set(); }
                    catch
                    {
                        MessageBox.Show("O Control.ppt já está aberto.\nProcure o ícone dele perto do relógio do Windows.",
                            "Control.ppt", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                return 0;
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Settings.Load();
            // "Iniciar oculto": abre sem a janela (pelo Windows ou pelo atalho).
            Application.Run(new MainForm(Settings.ShowTrayIcon && (cmd == "--tray" || Settings.StartHidden)));
            return 0;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int processId);

        /// <summary>Sinal que uma segunda cópia usa para pedir à primeira que mostre a janela.</summary>
        public const string ShowEventName = "ControlPpt_Show_8765";

        /// <summary>
        /// Abriram um ControlPpt.exe diferente do que está instalado (ex.: versão nova no pendrive):
        /// oferece atualizar a instalação. Retorna true se a versão instalada foi aberta no lugar desta.
        /// </summary>
        static bool OfferUpdate()
        {
            if (AppPackage.IsPackaged) return false;
            string me = Application.ExecutablePath, inst = Setup.InstalledExe;
            try
            {
                if (!System.IO.File.Exists(inst) || Setup.SamePath(me, inst) || Setup.SameContent(me, inst)) return false;
            }
            catch { return false; }

            if (MessageBox.Show("O Control.ppt já está instalado neste computador, mas em outra versão.\n\n" +
                                "Atualizar a instalação com esta versão?\n(o Control.ppt aberto será fechado e reaberto)",
                                "Control.ppt", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return false;

            int code = RunElevated("--setup " + Process.GetCurrentProcess().Id);
            if (code != 0) return false;
            try { Process.Start(inst); } catch { }
            return true;
        }

        public static void ReleaseSingleInstance()
        {
            if (mutex == null) return;
            try { mutex.ReleaseMutex(); } catch { }
            mutex.Dispose();
            mutex = null;
        }

        public static bool IsAdmin()
        {
            using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }

        /// <summary>Roda este exe como administrador e espera. Retorna 2 se o usuário cancelar o UAC.</summary>
        public static int RunElevated(string args)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, args);
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit();
                    return p.ExitCode;
                }
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return 2;
            }
        }
    }
}

