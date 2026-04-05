using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text.RegularExpressions; // For Regex
using System.Windows.Controls;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;

namespace BoqExport
{
    public partial class DuctFittings : RvtObjGroup
    {
        public DuctFittings()
        {
            BicString = "OST_DuctFitting";

            // Parameters to export are pre-defined for Electrical object
            // and to be set during initialization
            OrderedDictionary paramNames = new OrderedDictionary
            {
                { "Description", "ALL_MODEL_DESCRIPTION" }, // 0
                { "Product reference", "ALL_MODEL_MANUFACTURER" }, // 1
                { "Size", "RBS_CALCULATED_SIZE" }, // 2
                {"Sub-category", "ALL_MODEL_TYPE_COMMENTS"}  // 5
            };

            ParametersToExport = paramNames;
        }

        /// <summary>
        /// Generates the Bill of Quantities (BOQ)
        /// </summary>
        /// <returns>A list of lists containing the BOQ data.</returns>
        public override List<List<string>> GetBoq()
        {
            List<List<string>> ElementList = new List<List<string>>();
            ElementList = GetNotSortedParameters();
            if (ElementList.Count == 0) return null;
            ElementList = _getStandardDescription(ElementList);

            // sort by subCategory
            var categorizedLists = ElementList
                .GroupBy(innerList =>
                {
                    string subCategory = innerList[3].Trim(); // Assuming subcategory is the last element
                    return string.IsNullOrEmpty(subCategory) ? "Other" : subCategory;
                })
                .ToDictionary(
                    group => group.Key,
                    group => group.ToList()
                );

            // Check if categorizedLists is empty (no keys, no values)
            if (categorizedLists == null || categorizedLists.Count == 0)
            {
                // Handle the case when categorizedLists is empty
                return null;
            }

            List<List<string>> resultList = new List<List<string>>();
            var sortedKeys = categorizedLists.Keys
                .Where(key => key != "Other")
                .OrderBy(key => key)
                .Concat(categorizedLists.Keys.Where(key => key == "Other"));

            foreach (var key in sortedKeys)
            {
                string subcategoryName = key;
                List<List<string>> sortedSubCategoryList = _GetGroupedList(categorizedLists[key]);
                resultList.AddRange(sortedSubCategoryList); // Extend resultList with the sorted subcategory list
            }

            return resultList;
        }

        /// <summary>
        /// Groupping by description and calculate count.
        /// </summary>
        /// <param name="notSortedList">The unsorted list of parameters.</param>
        /// <returns>A grouped list (currently empty).</returns>
        protected override List<List<string>> _GetGroupedList(List<List<string>> notSortedList)
        {
            string subCategory = notSortedList[0][3];
            if (string.IsNullOrEmpty(subCategory)) { subCategory = "Other"; }

            string changeNumber = RvtObjGroup.BoqPhase;
            List<string> headerCat = new List<string> { subCategory, "", "", "", "" };
            List<string> headerList = new List<string> { "Description", "Count", "Product reference", "Change Number", "Comments" };
            List<string> footer = new List<string> { "", "", "", "", "" };

            var uniqueGroups = notSortedList
                .GroupBy(row => (row[4], row[1]))
                .Select(g => new List<string>
                {
                        g.Key.Item1,
                        g.Count().ToString(),
                        g.Key.Item2,
                        RvtObjGroup.BoqPhase,
                        ""
                })
                .OrderBy(row => row[0])  // Description updated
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
        /// <param name="notSortedList">List of parameter rows.</param>
        /// <returns>A new list with standardized descriptions added.</returns>
        /// <exception cref="ArgumentException">Thrown if description doesn't match expected format.</exception>
        private List<List<string>> _getStandardDescription(List<List<string>> notSortedList)
        {
            List<List<string>> outlist = new List<List<string>>();

            foreach (List<string> row in notSortedList)
            {
                string description = row[0];
                if (string.IsNullOrEmpty(description)) // Skip empty descriptions
                {
                    continue;
                }

                // Parse fittingSize (e.g., "300 mmx80 mm-300 mmx80 mm")
                string fittingSize = row[2];
                string sizePattern = @"(\d*)x(\d*)"; // Match "300 mmx80 mm"
                MatchCollection sizeMatches = Regex.Matches(fittingSize, sizePattern);

                if (sizeMatches.Count > 0)
                {
                    // First match: main width and height sorted as max value is width, min value is height
                    string val1 = sizeMatches[0].Groups[1].Value;
                    string val2 = sizeMatches[0].Groups[2].Value;
                    int num1 = int.Parse(val1);
                    int num2 = int.Parse(val2);
                    int max = Math.Max(num1, num2);
                    int min = Math.Min(num1, num2);
                    string widthMain = max.ToString();
                    string height = min.ToString();

                    if (description.Contains("Reducer") && sizeMatches.Count > 1)
                    {
                        // Reducer case: use second match for reduced width
                        // e.g., "CTM Reducer 300x200x80"
                        string widthReduced = sizeMatches[1].Groups[1].Value; // e.g., "200"
                        description = $"{description} {widthMain}x{widthReduced}x{height}";
                    }
                    else
                    {
                        // Standard case: just width and height
                        // e.g., "CTM 300x80"
                        description = $"{description} {widthMain}x{height}";
                    }
                }
                else
                {
                    // If size doesn’t match, keep newDescription as is or add a default
                    throw new ArgumentException($"Duct fitting is wrong. Check size {fittingSize}");
                }

                // Add the new description to the row and include in outlist
                row.Add(description);
                outlist.Add(row);
            }
            return outlist;
        }
    }
}