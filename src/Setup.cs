using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ControlPpt
{
    /// <summary>
    /// Instalação feita pelo próprio exe (roda como administrador uma única vez):
    /// copia para Arquivos de Programas, libera a porta no Windows (urlacl) e no Firewall,
    /// cria atalhos e registra em "Aplicativos instalados" para poder desinstalar.
    /// </summary>
    static class Setup
    {
        public static string InstallDir
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Control.ppt"); }
        }
        public static string InstalledExe { get { return Path.Combine(InstallDir, "ControlPpt.exe"); } }

        const string UninstKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ControlPpt";
        const string InnoKey = UninstKey + "_is1"; // AppId=ControlPpt em installer/ControlPpt.iss
        const string FwRule = "Control.ppt";
        const string ShortcutName = "Control.ppt - Slides pelo celular.lnk";
        static string Url { get { return "http://+:" + Program.Port + "/"; } }

        static string DesktopLink
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory), ShortcutName); }
        }
        static string MenuLink
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), ShortcutName); }
        }

        public static int Install(int parentPid)
        {
            try
            {
                string src = Application.ExecutablePath, dst = InstalledExe;
                if (!SamePath(src, dst))
                {
                    KillOthers(parentPid);
                    Directory.CreateDirectory(InstallDir);
                    File.Copy(src, dst, true);
                }

                string output;
                Netsh("http delete urlacl url=" + Url, out output);
                // D:(A;;GX;;;WD) = "Todos" pela SID, funciona em Windows de qualquer idioma
                if (Netsh("http add urlacl url=" + Url + " sddl=D:(A;;GX;;;WD)", out output) != 0)
                    throw new Exception("Não consegui liberar a porta " + Program.Port + ":\n" + output);

                Netsh("advfirewall firewall delete rule name=\"" + FwRule + "\"", out output);
                string fwOut;
                bool fwOk = Netsh("advfirewall firewall add rule name=\"" + FwRule + "\" dir=in action=allow protocol=TCP localport="
                                  + Program.Port + " profile=any description=\"Control.ppt - controle de slides pelo celular\"", out fwOut) == 0;

                TryShortcut(DesktopLink, dst);
                TryShortcut(MenuLink, dst);

                // Instalado pelo ControlPpt-Setup.exe (Inno Setup)? Ele já aparece em "Aplicativos";
                // aqui só se atualizou o exe, sem criar uma segunda entrada.
                bool viaInstaller;
                using (RegistryKey inno = Registry.LocalMachine.OpenSubKey(InnoKey)) viaInstaller = inno != null;
                if (!viaInstaller)
                using (RegistryKey k = Registry.LocalMachine.CreateSubKey(UninstKey))
                {
                    k.SetValue("DisplayName", "Control.ppt");
                    k.SetValue("DisplayVersion", Program.Version);
                    k.SetValue("Publisher", Program.Author);
                    k.SetValue("DisplayIcon", dst);
                    k.SetValue("InstallLocation", InstallDir);
                    k.SetValue("UninstallString", "\"" + dst + "\" --uninstall");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    k.SetValue("EstimatedSize", (int)(new FileInfo(dst).Length / 1024) + 1, RegistryValueKind.DWord);
                }

                if (!fwOk)
                    MessageBox.Show("Instalado, mas não consegui criar a regra no Firewall do Windows:\n\n" + fwOut +
                                    "\nSe o celular não conectar, libere a porta TCP " + Program.Port + " no firewall/antivírus.",
                                    "Control.ppt", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return 0;
            }
            catch (Exception e)
            {
                MessageBox.Show("Não foi possível instalar o Control.ppt:\n\n" + e.Message,
                    "Control.ppt", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        public static int Uninstall()
        {
            if (MessageBox.Show("Remover o Control.ppt deste computador?", "Control.ppt",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return 1;

            KillOthers(0);
            string output;
            Netsh("http delete urlacl url=" + Url, out output);
            Netsh("advfirewall firewall delete rule name=\"" + FwRule + "\"", out output);
            TryDelete(DesktopLink);
            TryDelete(MenuLink);
            try { Registry.LocalMachine.DeleteSubKeyTree(UninstKey, false); } catch { }
            try { Settings.StartWithWindows = false; } catch { }
            try
            {
                string local = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ControlPpt");
                if (Directory.Exists(local)) Directory.Delete(local, true);
            }
            catch { }

            if (Directory.Exists(InstallDir))
            {
                // A pasta só pode ser apagada depois que este exe fechar.
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                    "/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + InstallDir + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                try { Process.Start(psi); } catch { }
            }

            MessageBox.Show("O Control.ppt foi removido.", "Control.ppt", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }

        public static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }

        public static bool SameContent(string a, string b)
        {
            if (new FileInfo(a).Length != new FileInfo(b).Length) return false;
            using (System.Security.Cryptography.SHA256 sha = System.Security.Cryptography.SHA256.Create())
            {
                byte[] ha, hb;
                using (FileStream fa = File.OpenRead(a)) ha = sha.ComputeHash(fa);
                using (FileStream fb = File.OpenRead(b)) hb = sha.ComputeHash(fb);
                return Convert.ToBase64String(ha) == Convert.ToBase64String(hb);
            }
        }

        static void KillOthers(int keepPid)
        {
            int me = Process.GetCurrentProcess().Id;
            foreach (Process p in Process.GetProcessesByName("ControlPpt"))
            {
                using (p)
                {
                    try
                    {
                        if (p.Id != me && p.Id != keepPid)
                        {
                            p.Kill();
                            p.WaitForExit(5000);
                        }
                    }
                    catch { } // já encerrou ou sem permissão: segue
                }
            }
        }

        static int Netsh(string args, out string output)
        {
            ProcessStartInfo psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "netsh.exe"), args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            try { psi.StandardOutputEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage); } catch { }
            using (Process p = Process.Start(psi))
            {
                output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode;
            }
        }

        static void TryShortcut(string lnkPath, string target)
        {
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                dynamic sh = Activator.CreateInstance(t);
                dynamic lnk = sh.CreateShortcut(lnkPath);
                lnk.TargetPath = target;
                lnk.WorkingDirectory = Path.GetDirectoryName(target);
                lnk.Description = "Controle dos slides do PowerPoint pelo celular";
                lnk.IconLocation = target + ",0";
                lnk.Save();
            }
            catch { }
        }

        static void TryDelete(string f)
        {
            try { if (File.Exists(f)) File.Delete(f); } catch { }
        }
    }
}

