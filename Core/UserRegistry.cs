using Microsoft.Win32;

namespace SnipSnip
{
    /// <summary>HKCU-Zugriff für eigene Werte. Im Testmodus landet alles unter Software\Cutter.Test\&lt;Testlauf&gt;.</summary>
    internal static class UserRegistry
    {
        public const string TestBase = @"Software\Cutter.Test";

        public static string MapPath(string subKey) =>
            AppInfo.IsTestMode ? $@"{TestBase}\{AppInfo.InstanceTag}\{subKey}" : subKey;

        public static RegistryKey? Open(string subKey, bool writable = false) =>
            Registry.CurrentUser.OpenSubKey(MapPath(subKey), writable);

        public static RegistryKey Create(string subKey) =>
            Registry.CurrentUser.CreateSubKey(MapPath(subKey));

        /// <summary>Nur Testmodus: entfernt alle Registry-Werte dieses Testlaufs.</summary>
        public static void DeleteTestTree()
        {
            if (!AppInfo.IsTestMode) return;
            Registry.CurrentUser.DeleteSubKeyTree($@"{TestBase}\{AppInfo.InstanceTag}", false);
        }
    }
}
