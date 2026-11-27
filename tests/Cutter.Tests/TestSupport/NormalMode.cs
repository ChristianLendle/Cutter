using System;
using SnipSnip;

namespace Cutter.Tests.TestSupport
{
    /// <summary>Simuliert den Normalbetrieb – NUR für reine Pfad-/Namensberechnungen, nie für Schreibzugriffe.</summary>
    public sealed class NormalMode : IDisposable
    {
        readonly string? env = Environment.GetEnvironmentVariable(AppInfo.TestDirVariable);
        readonly string? over = AppInfo.TestRootOverride;

        public NormalMode()
        {
            Environment.SetEnvironmentVariable(AppInfo.TestDirVariable, null);
            AppInfo.TestRootOverride = null;
        }

        public void Dispose()
        {
            Environment.SetEnvironmentVariable(AppInfo.TestDirVariable, env);
            AppInfo.TestRootOverride = over;
        }
    }
}
