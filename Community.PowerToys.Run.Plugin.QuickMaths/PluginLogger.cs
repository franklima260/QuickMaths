using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Collections.Concurrent;
using System.Threading;

namespace Community.PowerToys.Run.Plugin.QuickMaths
{
    /// <summary>
    /// Minimal file-based logger. Zero external dependencies — immune to ManagedCommon version mismatches.
    /// Writes to %LocalAppData%\Microsoft\PowerToys\PowerToys Run\Logs\QuickMaths\YYYY-MM-DD.txt
    /// </summary>
    internal static class PluginLogger
    {
        private static string? _logPath;
        private static BlockingCollection<string>? _logQueue;
        private static Thread? _loggingThread;

        public static void Initialize()
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Microsoft", "PowerToys", "PowerToys Run", "Logs", "QuickMaths");
            Directory.CreateDirectory(dir);
            _logPath = Path.Combine(dir, $"{DateTime.Now:yyyy-MM-dd}.txt");

            _logQueue = new BlockingCollection<string>(new ConcurrentQueue<string>());
            _loggingThread = new Thread(ProcessLogQueue)
            {
                IsBackground = true,
                Name = "QuickMathsLogger"
            };
            _loggingThread.Start();

            Info("Logger initialized.");
        }

        private static void ProcessLogQueue()
        {
            if (_logQueue == null) return;

            foreach (var line in _logQueue.GetConsumingEnumerable())
            {
                if (_logPath == null) continue;

                try
                {
                    File.AppendAllText(_logPath, line + Environment.NewLine);
                }
                catch { /* never crash the plugin due to logging */ }
            }
        }

        public static void Info(string message, [CallerMemberName] string caller = "") =>
            Write("INFO ", caller, message);

        public static void Warn(string message, [CallerMemberName] string caller = "") =>
            Write("WARN ", caller, message);

        public static void Error(string message, Exception? ex = null, [CallerMemberName] string caller = "") =>
            Write("ERROR", caller, ex == null ? message : $"{message}\n{ex}");

        public static void Debug(string message, [CallerMemberName] string caller = "") =>
            Write("DEBUG", caller, message);

        private static void Write(string level, string caller, string message)
        {
            if (_logPath == null || _logQueue == null || _logQueue.IsAddingCompleted) return;
            var line = $"[{DateTime.Now:HH:mm:ss.fff}] [{level}] [{caller}] {message}";
            try
            {
                _logQueue.Add(line);
            }
            catch { /* never crash the plugin due to logging */ }
        }
    }
}
