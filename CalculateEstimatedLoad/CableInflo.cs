using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CalculateEstimatedLoad
{
    internal class CableInfo
    {
        private static readonly Dictionary<string, List<double>> cabDict = new Dictionary<string, List<double>>()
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
        public static List<double> GetCableInfo(string wireType)
        {
            Regex regex = new Regex(@"^(?:(\d*) runs of )?\d-#(\d*\.?\d),");
            Match match = regex.Match(wireType);

            if (match.Success)
            {
                // Get number of runs
                int numberOfRuns = 1; // Default value
                if (!string.IsNullOrEmpty(match.Groups[1].Value))
                {
                    numberOfRuns = int.Parse(match.Groups[1].Value);
                }

                // Check if cable size is in preset dictionary
                string cableSize = match.Groups[2].Value;
                if (
                    !string.IsNullOrEmpty(cableSize) && cabDict.TryGetValue(cableSize, out List<double> cableValues))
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
