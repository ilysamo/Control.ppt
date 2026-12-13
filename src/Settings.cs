using System;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Win32;

namespace ControlPpt
{
    static class Settings
    {
        public static readonly string Dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ControlPpt");
        static string PinFile { get { return Path.Combine(Dir, "pin.txt"); } }
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        const string RunValue = "ControlPpt";

        public static volatile string Pin = "";

        public static void Load()
        {
            try
            {
                if (File.Exists(PinFile))
                {
                    string p = File.ReadAllText(PinFile).Trim();
                    if (IsPin(p)) { Pin = p; return; }
                }
            }
            catch { }
            NewPin();
        }

        static bool IsPin(string p)
        {
            if (p.Length != 4) return false;
            foreach (char ch in p) if (ch < '0' || ch > '9') return false;
            return true;
        }

        public static void NewPin()
        {
            byte[] b = new byte[4];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(b);
            int n = 1000 + (int)(BitConverter.ToUInt32(b, 0) % 9000);
            Pin = n.ToString();
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllText(PinFile, Pin);
            }
            catch { }
        }

        const string AppKey = @"Software\ControlPpt";

        /// <summary>"Mostrar ícone na bandeja" (padrão: sim).</summary>
        public static bool ShowTrayIcon
        {
            get
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(AppKey))
                        return k == null || Convert.ToInt32(k.GetValue("ShowTray", 1)) == 1;
                }
                catch { return true; }
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AppKey))
                    k.SetValue("ShowTray", value ? 1 : 0, RegistryValueKind.DWord);
            }
        }

        /// <summary>"Iniciar oculto": abre sem mostrar a janela (padrão: não).</summary>
        public static bool StartHidden
        {
            get
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(AppKey))
                        return k != null && Convert.ToInt32(k.GetValue("StartInTray", 0)) == 1;
                }
                catch { return false; }
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(AppKey))
                    k.SetValue("StartInTray", value ? 1 : 0, RegistryValueKind.DWord);
            }
        }

        public static bool StartWithWindows
        {
            get
            {
                try
                {
                    using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey))
                        return k != null && k.GetValue(RunValue) != null;
                }
                catch { return false; }
            }
            set
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value)
                        k.SetValue(RunValue, "\"" + System.Windows.Forms.Application.ExecutablePath + "\" --autostart");
                    else
                        k.DeleteValue(RunValue, false);
                }
            }
        }
    }
}
