// Ported from BloogBot/BloogBot/UI/App.xaml.cs (.NET Framework 4.8 -> .NET 9, WPF shell). Replica - do not redesign.
using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace BloogBot.UI.Wpf
{
    public partial class App : Application
    {
        // Added by the .NET 9 port. The original was an ApplicationDefinition in a WinExe, so the
        // XAML compiler generated Main for it. BloogBot is a library now - hostfxr loads it and
        // BloogBot/Loader.cs starts this method on an STA thread - so the shell provides its own.
        [STAThread]
        public static void Main()
        {
            // Added by the .NET 9 port. hostfxr loads BloogBot.dll as a component, not as an
            // entry-point application, so Assembly.GetEntryAssembly() is null for the whole life
            // of the process. WPF resolves relative pack URIs against it - App.xaml's own
            // MergedDictionaries Source among them - so without this, resource lookups throw
            // "Assembly.GetEntryAssembly() returns null". Under .NET Framework BloogBot was a
            // WinExe and the question never came up.
            ResourceAssembly = typeof(App).Assembly;

            var app = new App();
            app.InitializeComponent();
            app.Run();
        }

        protected override void OnStartup(StartupEventArgs e)
        {
#if DEBUG
            Debugger.Launch();
#endif

            // Force software rendering so WPF does not create a second in-process Direct3D9 device
            // on its render thread. D3D9 hooks/overlays (such as OBS graphics-hook32.dll) assume a
            // single device per process and can release WoW's single-threaded D3D9 resources from
            // WPF's render thread, deadlocking the graphics driver and freezing WoW.
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

            WardenDisabler.Initialize();

            var mainWindow = new MainWindow();
            Current.MainWindow = mainWindow;
            mainWindow.Closed += (sender, args) => { Environment.Exit(0); };
            mainWindow.Show();

            base.OnStartup(e);
        }
    }
}
