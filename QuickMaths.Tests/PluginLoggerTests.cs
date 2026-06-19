using System;
using System.IO;
using System.Reflection;
using System.Threading;
using Community.PowerToys.Run.Plugin.QuickMaths;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace QuickMaths.Tests
{
    // Need to use [DoNotParallelize] or [assembly: Parallelize(Workers = 1)] because static state!
    [TestClass]
    [DoNotParallelize]
    public class PluginLoggerTests
    {
        private string? _tempLogFile;
        private string? _originalLogPath;
        private static readonly Mutex _mutex = new Mutex();

        [TestInitialize]
        public void Setup()
        {
            _mutex.WaitOne();
            _tempLogFile = Path.GetTempFileName();

            var field = typeof(PluginLogger).GetField("_logPath", BindingFlags.NonPublic | BindingFlags.Static);
            _originalLogPath = (string?)field?.GetValue(null);

            field?.SetValue(null, _tempLogFile);
        }

        [TestCleanup]
        public void Cleanup()
        {
            var field = typeof(PluginLogger).GetField("_logPath", BindingFlags.NonPublic | BindingFlags.Static);
            field?.SetValue(null, _originalLogPath);

            if (_tempLogFile != null && File.Exists(_tempLogFile))
            {
                File.Delete(_tempLogFile);
            }
            _mutex.ReleaseMutex();
        }

        [TestMethod]
        public void Initialize_CreatesDirectoryAndSetsLogPath()
        {
            var field = typeof(PluginLogger).GetField("_logPath", BindingFlags.NonPublic | BindingFlags.Static);
            field?.SetValue(null, null);

            PluginLogger.Initialize();

            var logPath = (string?)field?.GetValue(null);
            Assert.IsNotNull(logPath);
            Assert.IsTrue(logPath!.Contains("QuickMaths"));
            Assert.IsTrue(logPath.EndsWith($"{DateTime.Now:yyyy-MM-dd}.txt"));

            var dir = Path.GetDirectoryName(logPath);
            Assert.IsTrue(Directory.Exists(dir));
        }

        [TestMethod]
        public void Info_WritesCorrectFormatAndCaller()
        {
            PluginLogger.Info("Test info message");
            var lines = File.ReadAllLines(_tempLogFile!);
            Assert.AreEqual(1, lines.Length);
            Assert.IsTrue(lines[0].Contains("[INFO ]"));
            Assert.IsTrue(lines[0].Contains("[Info_WritesCorrectFormatAndCaller]"));
            Assert.IsTrue(lines[0].Contains("Test info message"));
        }

        [TestMethod]
        public void Warn_WritesCorrectFormat()
        {
            PluginLogger.Warn("Test warn message");
            var lines = File.ReadAllLines(_tempLogFile!);
            Assert.AreEqual(1, lines.Length);
            Assert.IsTrue(lines[0].Contains("[WARN ]"));
            Assert.IsTrue(lines[0].Contains("Test warn message"));
        }

        [TestMethod]
        public void Error_WithoutException_WritesCorrectFormat()
        {
            PluginLogger.Error("Test error message");
            var lines = File.ReadAllLines(_tempLogFile!);
            Assert.AreEqual(1, lines.Length);
            Assert.IsTrue(lines[0].Contains("[ERROR]"));
            Assert.IsTrue(lines[0].Contains("Test error message"));
        }

        [TestMethod]
        public void Error_WithException_WritesCorrectFormat()
        {
            var ex = new InvalidOperationException("Test exception");
            PluginLogger.Error("Test error message", ex);
            var text = File.ReadAllText(_tempLogFile!);
            Assert.IsTrue(text.Contains("[ERROR]"));
            Assert.IsTrue(text.Contains("Test error message"));
            Assert.IsTrue(text.Contains("System.InvalidOperationException: Test exception"));
        }

        [TestMethod]
        public void Debug_WritesCorrectFormat()
        {
            PluginLogger.Debug("Test debug message");
            var lines = File.ReadAllLines(_tempLogFile!);
            Assert.AreEqual(1, lines.Length);
            Assert.IsTrue(lines[0].Contains("[DEBUG]"));
            Assert.IsTrue(lines[0].Contains("Test debug message"));
        }

        [TestMethod]
        public void Logging_WhenLogPathIsNull_DoesNotThrow()
        {
            var field = typeof(PluginLogger).GetField("_logPath", BindingFlags.NonPublic | BindingFlags.Static);
            field?.SetValue(null, null);

            // Should not throw
            PluginLogger.Info("Ignored message");

            Assert.AreEqual(0, File.ReadAllLines(_tempLogFile!).Length);
        }
    }
}
