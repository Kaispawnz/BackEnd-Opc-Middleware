using System;
using System.Collections.Generic;
using System.IO;

namespace Opc.Bridge.Helpers
{
    public static class IniHelper
    {
        private static readonly Dictionary<string, string> Settings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly string IniPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.ini");

        static IniHelper()
        {
            try
            {
                if (File.Exists(IniPath))
                {
                    var lines = File.ReadAllLines(IniPath);
                    foreach (var line in lines)
                    {
                        var trimmed = line.Trim();
                        if (string.IsNullOrEmpty(trimmed) || trimmed.StartsWith(";") || trimmed.StartsWith("#") || trimmed.StartsWith("["))
                            continue; // Skip comments, sections, and empty lines

                        int eqIndex = trimmed.IndexOf('=');
                        if (eqIndex > 0)
                        {
                            string key = trimmed.Substring(0, eqIndex).Trim();
                            string val = trimmed.Substring(eqIndex + 1).Trim();
                            Settings[key] = val;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[IniHelper] Error loading config.ini: {ex.Message}");
            }
        }

        public static string GetValue(string key, string defaultValue = "")
        {
            if (Settings.TryGetValue(key, out string value))
            {
                return value;
            }
            return defaultValue;
        }
    }
}
