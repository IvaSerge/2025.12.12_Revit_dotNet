using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text.RegularExpressions; // For Regex
using System.Windows.Controls;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;

namespace BoqExport
{
    public partial class CableTrayFittings : RvtObjGroup
    {
        public CableTrayFittings()
        {
            BicString = "OST_CableTrayFitting";

            // Parameters to export are pre-defined for Electrical object
            // and to be set during initialization
            OrderedDictionary paramNames = new OrderedDictionary
            {
                { "Description", "ALL_MODEL_MODEL" }, // 0
                { "Product reference", "ALL_MODEL_MANUFACTURER" }, // 1
                { "Size", "RBS_CALCULATED_SIZE" } // 2
            };

            ParametersToExport = paramNames;
        }

        /// <summary>
        /// Generates the Bill of Quantities (BOQ) for cable tray fittings.
        /// </summary>
        /// <returns>A list of lists containing the BOQ data.</returns>
        public override List<List<string>> GetBoq()
        {
            List<List<string>> outlist = new List<List<string>>();
            outlist = GetNotSortedParameters();
            if (outlist.Count == 0) return null;
            outlist = _getStandardDescription(outlist);
            outlist = _GetGroupedList(outlist);
            return outlist;
        }

        /// <summary>
        /// Groupping by description and calculate count.
        /// </summary>
        /// <param name="notSortedList">The unsorted list of parameters.</param>
        /// <returns>A grouped list (currently empty).</returns>
        protected override List<List<string>> _GetGroupedList(List<List<string>> notSortedList)
        {
            string changeNumber = RvtObjGroup.BoqPhase;
            string categoryName = BicName;
            List<string> headerCat = new List<string> { categoryName, "", "", "", "" };
            List<string> headerList = new List<string> { "Description", "Count", "Product reference", "Change Number", "Comments" };
            List<string> footer = new List<string> { "", "", "", "", "" };

            var uniqueGroups = notSortedList
                .OrderBy(row => row[3])  // Description updated
                .GroupBy(row => (row[3], row[1]))
                .Select(g => new List<string>
                    {
                        g.Key.Item1,
                        g.Count().ToString(),
                        g.Key.Item2,
                        RvtObjGroup.BoqPhase,
                        ""
                })
                .ToList();

            var outlist = new List<List<string>>
            {
                headerCat,
                headerList
            };
            outlist.AddRange(uniqueGroups);
            outlist.Add(footer);
            return outlist;
        }

        /// <summary>
        /// Processes the not-sorted list to standardize descriptions based on regex patterns.
        /// </summary>
        /// <param name="notSortedList">List of parameter rows from cable tray fittings.</param>
        /// <returns>A new list with standardized descriptions added.</returns>
        /// <exception cref="ArgumentException">Thrown if description doesn't match expected format.</exception>
        private List<List<string>> _getStandardDescription(List<List<string>> notSortedList)
        {
            List<List<string>> outlist = new List<List<string>>();

            foreach (List<string> row in notSortedList)
            {
                string descriptionOld = row[0];
                if (string.IsNullOrEmpty(descriptionOld)) // Skip empty descriptions
                {
                    continue;
                }

                // Check descriptionOld with regex "^(.*\s)H\d*$"
                string descPattern = @"^(.*\s)H\d*$";
                Match descMatch = Regex.Match(descriptionOld, descPattern);
                if (!descMatch.Success)
                {
                    throw new ArgumentException($"Cable tray fitting: {row[0]} description is of wrong format");
                }

                // Extract base description (group 1)
                string newDescription = descMatch.Groups[1].Value.Trim(); // e.g., "CTM", "CTM Reducer"

                // Parse fittingSize (e.g., "300 mmx80 mm-300 mmx80 mm")
                string fittingSize = row[2];
                string sizePattern = @"(\d*)\smmx(\d*)\smm"; // Match "300 mmx80 mm"
                MatchCollection sizeMatches = Regex.Matches(fittingSize, sizePattern);

                if (sizeMatches.Count > 0)
                {
                    // First match: main width and height
                    string widthMain = sizeMatches[0].Groups[1].Value; // e.g., "300"
                    string height = sizeMatches[0].Groups[2].Value;    // e.g., "80"

                    if (newDescription.Contains("Reducer") && sizeMatches.Count > 1)
                    {
                        // Reducer case: use second match for reduced width
                        // e.g., "CTM Reducer 300x200x80"
                        string widthReduced = sizeMatches[1].Groups[1].Value; // e.g., "200"
                        newDescription = $"{newDescription} {widthMain}x{widthReduced}x{height}";
                    }
                    else
                    {
                        // Standard case: just width and height
                        // e.g., "CTM 300x80"
                        newDescription = $"{newDescription} {widthMain}x{height}";
                    }
                }
                else
                {
                    // If size doesn’t match, keep newDescription as is or add a default
                    throw new ArgumentException($"Cable tray size is wrong. Check size {fittingSize}");
                }

                // Add the new description to the row and include in outlist
                row.Add(newDescription);
                outlist.Add(row);
            }
            return outlist;
        }
    }
}