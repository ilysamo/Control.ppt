using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ControlPpt
{
    /// <summary>Tema claro/escuro escolhido em Configurações > Personalização > Cores ("modo do aplicativo").</summary>
    static class Theme
    {
        public static bool IsDark()
        {
            if (SystemInformation.HighContrast) return false; // alto contraste: cores do sistema
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    object v = k == null ? null : k.GetValue("AppsUseLightTheme");
                    return v is int && (int)v == 0;
                }
            }
            catch { return false; }
        }

        [DllImport("dwmapi.dll")]
        static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        /// <summary>Barra de título escura (Windows 10 20H1+ usa o atributo 20; versões anteriores, o 19).</summary>
        public static void SetDarkTitleBar(IntPtr hwnd, bool dark)
        {
            int v = dark ? 1 : 0;
            try
            {
                if (DwmSetWindowAttribute(hwnd, 20, ref v, 4) != 0)
                    DwmSetWindowAttribute(hwnd, 19, ref v, 4);
            }
            catch { } // Windows sem DWM: ignora
        }
    }
}
