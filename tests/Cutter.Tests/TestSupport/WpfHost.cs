using System;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using SnipSnip;

namespace Cutter.Tests.TestSupport
{
    /// <summary>
    /// Ein STA-Thread mit laufendem Dispatcher und der echten App (Ressourcen aus App.xaml).
    /// WPF erlaubt nur eine Application pro Prozess – deshalb einmalig für alle Tests.
    /// </summary>
    public static class WpfHost
    {
        static readonly Lazy<Dispatcher> dispatcher = new(Start, LazyThreadSafetyMode.ExecutionAndPublication);
        static readonly TimeSpan Timeout = TimeSpan.FromSeconds(30);

        static Dispatcher Start()
        {
            Dispatcher? d = null;
            Exception? error = null;
            using var ready = new ManualResetEventSlim();
            var t = new Thread(() =>
            {
                try
                {
                    SetResourceAssembly(typeof(App).Assembly); // sonst zeigen pack://application-URIs auf den Testhost
                    var app = new App();
                    app.InitializeComponent();
                    d = Dispatcher.CurrentDispatcher;
                }
                catch (Exception ex) { error = ex; }
                ready.Set();
                if (error == null) Dispatcher.Run();
            }) { IsBackground = true, Name = "WPF-Testhost" };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            ready.Wait();
            if (error != null) throw new InvalidOperationException("WPF-Testhost konnte nicht starten.", error);
            return d!;
        }

        static void SetResourceAssembly(Assembly asm)
        {
            if (Application.ResourceAssembly == asm) return;
            try { Application.ResourceAssembly = asm; }
            catch (InvalidOperationException)
            {
                // Schon vom Testhost-Einstiegspunkt belegt (Getter setzt sie implizit) – per Reflection überschreiben.
                typeof(Application).GetField("_resourceAssembly", BindingFlags.NonPublic | BindingFlags.Static)!.SetValue(null, asm);
            }
        }

        public static void Run(Action action) => Run(() => { action(); return 0; });

        public static T Run<T>(Func<T> func)
        {
            var task = dispatcher.Value.InvokeAsync(func).Task;
            if (!((IAsyncResult)task).AsyncWaitHandle.WaitOne(Timeout))
                throw new TimeoutException($"WPF-Aktion hängt (länger als {Timeout.TotalSeconds:0} s).");
            return task.GetAwaiter().GetResult();
        }
    }
}
