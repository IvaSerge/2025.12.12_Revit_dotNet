using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace ChangeSysPath
{
    /// <summary>
    /// Revit names of user parameters. Built-in section parameters stay in code.
    /// Logical keys are stable. The Revit name is edited in ParametersToSet.json.
    /// </summary>
    internal static class ParameterSettings
    {
        public const string NetId = "net id";
        public const string CableDescription = "cable description";
        public const string DisablePathChange = "disable path change";

        public const string CableTrayFill = "cable tray fill";
        public const string CableTrayWeight = "cable tray weight";
        public const string WireSize = "wire size";
        public const string WireInfo = "wire info";

        private static Dictionary<string, string> _settings;

        public static void Load()
        {
            if (_settings != null)
            {
                return;
            }

            string folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string path = Path.Combine(folder, "ParametersToSet.json");
            if (!File.Exists(path))
            {
                throw new IOException($"Error: File '{path}' not found.");
            }

            string json = File.ReadAllText(path);
            Dictionary<string, string> loaded = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (loaded == null || loaded.Count == 0)
            {
                throw new IOException("ParametersToSet.json is empty or invalid.");
            }

            _settings = loaded;
        }

        public static string Name(string key)
        {
            if (_settings == null)
            {
                throw new IOException("ParametersToSet.json was not loaded.");
            }

            if (_settings.TryGetValue(key, out string revitName) && !string.IsNullOrWhiteSpace(revitName))
            {
                return revitName;
            }

            throw new IOException($"ParametersToSet.json is missing \"{key}\".");
        }
    }
}
