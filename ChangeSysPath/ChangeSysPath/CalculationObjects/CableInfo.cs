using System.IO;
using System.Text.Json;

namespace ChangeSysPath.CalculationObjects
{
    internal class CableInfo
    {
        public double Diameter_mm { get; set; }
        public double Weight_kg_m { get; set; }
        public double Width_mm { get; set; }

        /// <summary>
        /// Loads the cable catalogue from a JSON file and returns a dictionary of CableInfo objects.
        /// Key: Cable size string (e.g., "1-#1.5, 1-#1.5, 1-#1.5")
        /// Value: CableInfo object with Diameter_mm and Weight_kg_m
        /// </summary>
        /// <param name="jsonPath">Full path to the JSON file (e.g., "cables.json")</param>
        /// <returns>Dictionary<string, CableInfo> containing the catalogue data</returns>
        public static Dictionary<string, CableInfo> GetCableCatalogue(string jsonPath)
        {
            if (string.IsNullOrWhiteSpace(jsonPath) || !File.Exists(jsonPath))
            {
                throw new FileNotFoundException($"JSON file not found at: {jsonPath}");
            }

            string jsonString = File.ReadAllText(jsonPath);
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true  // Handles variations in casing if needed
            };

            var cableDict = JsonSerializer.Deserialize<Dictionary<string, CableInfo>>(jsonString, options);
            if (cableDict == null)
            {
                throw new JsonException("Failed to deserialize JSON into Dictionary<string, CableInfo>. Check the JSON format.");
            }

            return cableDict;
        }
    }
}
