using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ControlPpt
{
    /// <summary>
    /// Diz se o programa está rodando como pacote MSIX (versão da Microsoft Store).
    /// No pacote não existe a instalação própria do exe (--setup), a porta é aberta sem netsh
    /// (servidor TcpHttp) e o Firewall é liberado pelo próprio pacote (AppxManifest.xml).
    /// </summary>
    static class AppPackage
    {
        const int APPMODEL_ERROR_NO_PACKAGE = 15700;
        const int ERROR_INSUFFICIENT_BUFFER = 122;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern int GetCurrentPackageFamilyName(ref int length, StringBuilder name);

        static bool checkedOnce;
        static string family;

        /// <summary>Nome da família do pacote, ou null fora do pacote.</summary>
        public static string FamilyName
        {
            get
            {
                if (checkedOnce) return family;
                checkedOnce = true;
                try
                {
                    int len = 0;
                    if (GetCurrentPackageFamilyName(ref len, null) != ERROR_INSUFFICIENT_BUFFER) return null;
                    StringBuilder sb = new StringBuilder(len);
                    if (GetCurrentPackageFamilyName(ref len, sb) == 0) family = sb.ToString();
                }
                catch (EntryPointNotFoundException) { } // Windows 7: não existe pacote
                return family;
            }
        }

        public static bool IsPackaged { get { return FamilyName != null; } }

        /// <summary>
        /// Pasta real do pacote para arquivos temporários. Necessária para o cache das imagens:
        /// quem grava os JPG é o PowerPoint (fora do pacote), e o AppData do pacote é redirecionado,
        /// então os dois só enxergam a mesma pasta se ela estiver fora do redirecionamento.
        /// </summary>
        public static string LocalCache
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "Packages", FamilyName, "LocalCache");
            }
        }
    }
}
