using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace Cutter.Tests.TestSupport
{
    internal static class TestModuleInit
    {
        /// <summary>Sicherheitsnetz: Die gesamte Testassembly läuft im Testmodus, auch wenn ein Test TestDataDir vergisst.</summary>
#pragma warning disable CA2255
        [ModuleInitializer]
#pragma warning restore CA2255
        internal static void Init()
        {
            string root = Path.Combine(Path.GetTempPath(), "Cutter.Tests", "_fallback_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            Environment.SetEnvironmentVariable("CUTTER_DATA_DIR", root);
        }
    }
}
