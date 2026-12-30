#nullable enable
using System;
using System.Globalization;
using System.IO;

namespace NavisBridge.Plugin
{
    /// <summary>Best-effort diagnostics log at <c>%AppData%\NavisBridge\logs\plugin.log</c>.</summary>
    internal static class BridgeLog
    {
        private static readonly object Sync = new object();

        public static string LogFilePath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "NavisBridge",
                    "logs",
                    "plugin.log");
            }
        }

        public static void Error(string context, Exception exception)
        {
            Write("ERROR " + context + ": " + exception.GetType().Name + ": " + exception.Message + Environment.NewLine + exception.StackTrace);
        }

        public static void Info(string message)
        {
            Write("INFO " + message);
        }

        private static void Write(string text)
        {
            try
            {
                lock (Sync)
                {
                    string path = LogFilePath;
                    Directory.CreateDirectory(Path.GetDirectoryName(path));
                    string line = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture) + " " + text + Environment.NewLine;
                    File.AppendAllText(path, line);
                }
            }
            catch (Exception)
            {
                // Logging must never break the bridge.
            }
        }
    }
}
