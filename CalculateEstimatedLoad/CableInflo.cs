using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace CalculateEstimatedLoad
{
    internal class CableInfo
    {
        private static readonly Dictionary<string, List<double>> cabDictCu = new Dictionary<string, List<double>>()
        {
           // cross-section | R Om/km | X Om/km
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
            // cross-section | R Ohm/km (max DC at 20°C) | X Ohm/km (approx. inductive reactance at 50 Hz, multi-core)
            { "25", new List<double> {1.20, 0.081} },
            { "35", new List<double> {0.868, 0.078} },
            { "50", new List<double> {0.641, 0.078} },
            { "70", new List<double> {0.443, 0.075} },
            { "95", new List<double> {0.320, 0.076} },
            { "120", new List<double> {0.253, 0.074} },
            { "150", new List<double> {0.206, 0.075} },
            { "185", new List<double> {0.164, 0.074} },
        };

        public static List<double> GetCableInfo(string wireType)
        {
            // Parce wire size string
            // Groups[1] - cable type
            // Groups[2] - numer of runs
            // Groups[3] - number of phase wires
            // Groups[4] - phase wire size
            Regex regex = new Regex(
                @"^(\S+)\s+(?:w/o\s+N\s+)?(?:(\d+)\s+runs\s+of\s+)?(\d+)-#(\d*\.?\d+)",
                RegexOptions.IgnoreCase | RegexOptions.Compiled
            );


            Match match = regex.Match(wireType);

            if (match.Success)
            {
                // Get number of runs
                int numberOfRuns = 1; // Default value
                if (!string.IsNullOrEmpty(match.Groups[2].Value))
                {
                    numberOfRuns = int.Parse(match.Groups[2].Value);
                }

                // Get cable type
                string cableType = match.Groups[1].Value.TrimEnd('.');

                // Get correct cable dictionary
                // Aluminium cable types: NAYCWY, NAYY
                string[] aluCablesList = { "NAYCWY", "NAYY" };
                bool isAluminium = aluCablesList.Any(al =>
                    cableType.IndexOf(al, StringComparison.OrdinalIgnoreCase) >= 0);
                Dictionary<string, List<double>> currentCabDict = isAluminium ? cabDictAl : cabDictCu;

                // Check if cable size is in preset dictionary
                string cableSize = match.Groups[4].Value;
                if (
                    !string.IsNullOrEmpty(cableSize) && currentCabDict.TryGetValue(cableSize, out List<double> cableValues))
                {
                    double cableR = cableValues[0];
                    double cableX = cableValues[1];
                    return new List<double>{cableR / numberOfRuns, cableX / numberOfRuns};
                }
                else
                {
                    return new List<double>{0, 0};
                }
            }
            else
            {
                return new List<double>{0, 0};
            }
        }
    }
}
