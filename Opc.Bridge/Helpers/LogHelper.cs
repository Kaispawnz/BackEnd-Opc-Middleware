using System;
using System.Configuration;
using System.IO;
using Serilog;

namespace Opc.Bridge.Helpers
{
    public static class LogHelper
    {
        private static readonly string LogDirectory;

        static LogHelper()
        {
            string env = "DEV";
            string connectionString = "";
            try
            {
                env = IniHelper.GetValue("Environment", "DEV");
                connectionString = IniHelper.GetValue("ConnectionString", "");

                string targetPath = $@"D:\AMR System\Logs\{env}\Opc.Bridge";
                string root = Path.GetPathRoot(targetPath);
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root))
                {
                    LogDirectory = $@"C:\AMR System\Logs\{env}\Opc.Bridge";
                }
                else
                {
                    LogDirectory = targetPath;
                }
            }
            catch
            {
                LogDirectory = @"C:\AMR System\Logs\DEV\Opc.Bridge";
            }

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .Enrich.FromLogContext()
                .Enrich.WithProperty("Application", "Opc.Bridge")
                .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.File(
                    path: Path.Combine(LogDirectory, "bridge-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 7,
                    outputTemplate: "[{Timestamp:yyyy-MM-dd HH:mm:ss.fff}] [{Level:u3}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();
        }

        public static void LogDebug(string message)
        {
            Log.Debug(message);
        }

        public static void LogError(string message)
        {
            Log.Error(message);
        }
    }
}
