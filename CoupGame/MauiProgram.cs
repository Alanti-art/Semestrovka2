using Microsoft.Extensions.Logging;
using System.Text;

namespace CoupGame
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            AppDomain.CurrentDomain.UnhandledException += (_, e) => LogCrash(e.ExceptionObject as Exception, "AppDomain");
            TaskScheduler.UnobservedTaskException += (_, e) => LogCrash(e.Exception, "Task");

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
                });


    		builder.Logging.AddDebug();


            return builder.Build();
        }

        private static void LogCrash(Exception? exception, string source)
        {
            try
            {
                string path = Path.Combine(Path.GetTempPath(), "coup-crash.log");
                var text = new StringBuilder();
                text.AppendLine($"[{DateTime.Now:HH:mm:ss}] {source}");
                text.AppendLine(exception?.ToString() ?? "exception object is not an Exception");
                text.AppendLine(new string('-', 60));
                File.AppendAllText(path, text.ToString());
            }
            catch
            {
            }
        }
    }
}
