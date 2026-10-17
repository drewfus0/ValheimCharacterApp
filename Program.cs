using Avalonia;
using System;
using System.Threading.Tasks;

namespace ValheimCharacterApp;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (s, e) =>
        {
            var msg = "AppDomain UnhandledException:\n" + e.ExceptionObject?.ToString();
            try { System.IO.File.WriteAllText("crash.log", msg); } catch { }
            Console.Error.WriteLine(msg);
        };
        TaskScheduler.UnobservedTaskException += (s, e) =>
        {
            var msg = "TaskScheduler UnobservedTaskException:\n" + e.Exception?.ToString();
            try { System.IO.File.WriteAllText("crash.log", msg); } catch { }
            Console.Error.WriteLine(msg);
        };

        try
        {
            BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
        }
        catch (Exception ex)
        {
            var msg = "Main Exception:\n" + ex.ToString();
            try { System.IO.File.WriteAllText("crash.log", msg); } catch { }
            Console.Error.WriteLine(msg);
            throw;
        }
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}

