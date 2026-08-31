using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CalculateEstimatedLoad
{
    internal class CableInfo
    {
        // R at conductor operating temperature ~70°C (PVC), not ambient.
        // Base: IEC 60228 max DC R at 20°C × [1 + α·(70−20)]
        // Cu α=0.00393 → ×1.1965; Al α=0.00403 → ×1.2015
        // X ≈ inductive reactance at 50 Hz, multi-core (temperature-independent)
        private static readonly Dictionary<string, List<double>> cabDictCu = new Dictionary<string, List<double>>()
        {
           // cross-section | R Ohm/km @ 70°C | X Ohm/km
           { "1.5", new List<double>{13.384, 0.08} },
           { "2.5", new List<double>{8.855, 0.08} },
           { "4", new List<double> {5.509, 0.08} },
           { "6", new List<double> {3.681, 0.08} },
           { "10", new List<double> {2.187, 0.08} },
           { "16", new List<double> {1.374, 0.08} },
           { "25", new List<double> {0.869, 0.08} },
           { "35", new List<double> {0.626, 0.08} },
           { "50", new List<double> {0.462, 0.08} },
           { "70", new List<double> {0.320, 0.08} },
           { "95", new List<double> {0.231, 0.08} },
           { "120", new List<double> {0.183, 0.08} },
           { "150", new List<double> {0.148, 0.08} },
           { "160", new List<double> {0.042, 0.013} },
           { "3200", new List<double> {0.019, 0.005} }
        };

        private static readonly Dictionary<string, List<double>> cabDictAl = new Dictionary<string, List<double>>()
        {
            // cross-section | R Ohm/km @ 70°C | X Ohm/km
            { "25", new List<double> {1.442, 0.081} },
            { "35", new List<double> {1.043, 0.078} },
            { "50", new List<double> {0.770, 0.078} },
            { "70", new List<double> {0.532, 0.075} },
            { "95", new List<double> {0.384, 0.076} },
            { "120", new List<double> {0.304, 0.074} },
            { "150", new List<double> {0.248, 0.075} },
            { "185", new List<double> {0.197, 0.074} },
        };

        /// <summary>
        /// VDE designation: N+A+... = aluminium (NAYY, NAYCWY, NA2XY).
        /// Copper is N+Y+... (NYY, NYM, NYCWY).
        /// Important: "NAYCWY" does NOT contain substring "NAYY" (NAY-C-WY vs NAY-Y),
        /// so checking only "NAYY" would wrongly classify NAYCWY as copper.
        /// </summary>
        private static bool IsAluminiumCable(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            // Longer names first
            string[] aluCablesList = { "NAYCWY", "NAYY" };
            foreach (string al in aluCablesList)
            {
                if (text.IndexOf(al, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            // Fallback: any token starting with NA (aluminium conductor letter)
            return Regex.IsMatch(text, @"\bNA[A-Z0-9]", RegexOptions.IgnoreCase);
        }

        public static List<double> GetCableInfo(string wireType)
        {
            if (string.IsNullOrWhiteSpace(wireType))
                return new List<double> { 0, 0 };

            // Material from full string (not only first regex group)
            bool isAluminium = IsAluminiumCable(wireType);
            Dictionary<string, List<double>> currentCabDict = isAluminium ? cabDictAl : cabDictCu;

            // Number of parallel runs (default 1)
            int numberOfRuns = 1;
            Match runsMatch = Regex.Match(
                wireType,
                @"(\d+)\s+runs\s+of\s+",
                RegexOptions.IgnoreCase);
            if (runsMatch.Success)
                numberOfRuns = int.Parse(runsMatch.Groups[1].Value);

            // First phase conductor size: N-#size (e.g. 3-#25 from "NAYCWY 3-#25, 1-#25 mm, 1-#16")
            Match sizeMatch = Regex.Match(
                wireType,
                @"(\d+)-#(\d*\.?\d+)",
                RegexOptions.IgnoreCase);
            if (!sizeMatch.Success)
                return new List<double> { 0, 0 };

            string cableSize = sizeMatch.Groups[2].Value;
            if (currentCabDict.TryGetValue(cableSize, out List<double> cableValues))
            {
                double cableR = cableValues[0];
                double cableX = cableValues[1];
                return new List<double> { cableR / numberOfRuns, cableX / numberOfRuns };
            }

            return new List<double> { 0, 0 };
        }
    }
}
