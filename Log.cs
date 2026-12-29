using System;
using System.Diagnostics;
using System.IO;

namespace ThearPPG
{
    internal static class Log
    {
        public static string GameDir { get; private set; }
        private static string file;
        public static readonly System.Collections.Generic.List<string> History = new System.Collections.Generic.List<string>();

        public static void Init()
        {
            string exe = Environment.GetEnvironmentVariable("DOORSTOP_PROCESS_PATH")
                         ?? Process.GetCurrentProcess().MainModule.FileName;
            GameDir = Path.GetDirectoryName(exe);
            file = Path.Combine(GameDir, "ThearPPG.log");
            File.WriteAllText(file, "");
            Directory.CreateDirectory(Path.Combine(GameDir, "mods"));
            Write("ThearPPG 0.1.0 запущен");
        }

        public static void Remember(string line)
        {
            History.Add(line);
            if (History.Count > 200) History.RemoveAt(0);
        }

        public static void Write(string message)
        {
            Remember(message);
            try { File.AppendAllText(file, $"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}"); }
            catch { /* лог не должен ронять игру */ }
        }
    }
}
