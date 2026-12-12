using System;
using System.IO;

namespace GFDStudio.IO
{
    /// <summary>Small crash and operation log that remains available after the UI process exits.</summary>
    internal static class AppDiagnostics
    {
        private static readonly object sLock = new object();
        private static string sCurrentStage = "Application startup";

        public static string LogPath { get; } = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GFDStudio", "Logs", "GFDStudio.log");

        public static void SetStage(string stage)
        {
            sCurrentStage = stage ?? "Unknown stage";
            Write("STAGE", sCurrentStage);
        }

        public static void Write(string category, string message, Exception exception = null)
        {
            try
            {
                lock (sLock)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
                    string line = $"{DateTimeOffset.Now:O} [{category}] {message}" +
                                  (exception == null ? string.Empty : Environment.NewLine + exception) + Environment.NewLine;
                    File.AppendAllText(LogPath, line);
                }
            }
            catch
            {
                // Diagnostics must never be the cause of an application failure.
            }
        }

        public static void LogUnhandled(string source, Exception exception)
        {
            Write("UNHANDLED", $"Source: {source}; last stage: {sCurrentStage}", exception);
        }
    }
}
