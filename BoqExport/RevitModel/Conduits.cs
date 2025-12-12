using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using System.Windows.Controls;
using static ElementGetter.Parameters;

namespace BoqExport
{
    public partial class Conduits : LengthBasedObject
    {
        public Conduits()
        {
            this.BicString = "OST_Conduit";

            // parameters to export are pre defined for Length based object
            // and to be set during initialisation
            var paramNames = new OrderedDictionary();
            paramNames.Add("Description", "ALL_MODEL_DESCRIPTION");       // 0
            paramNames.Add("Diameter", "RBS_CONDUIT_DIAMETER_PARAM");   // 1
            paramNames.Add("Product reference", "ALL_MODEL_MANUFACTURER");  // 2
            paramNames.Add("Lngth,m", "CURVE_ELEM_LENGTH");         // 3
            paramNames.Add("Sub-category", "ALL_MODEL_TYPE_COMMENTS");  // 4

            this.ParametersToExport = paramNames;
        }
        public override List<List<string>> GetBoq()
        {
            // Conduits are specific, as lot of different systems may be presented as duct
            // Example: busbar, trunk, ark flash duct
            // To implement this "Type Comments" parameter to be used for sub-categories
            List<List<string>> ElementsList = base.GetBoq();  // Get not sorted list
            if (ElementsList.Count == 0) return null;

            var categorizedLists = ElementsList
                .GroupBy(innerList =>
                {
                    string subCategory = innerList.Last().Trim(); // Assuming subcategory is the last element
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
                List<List<string>> sortedSubCategoryList = _GetGroupedList(categorizedLists[key], subcategoryName);

                // Remove dimentions for virtual categories
                if (subcategoryName == "Electrical grounding")
                {
                    // Iterate through each row in sortedSubCategoryList (skip header rows if necessary)
                    for (int i = 2; i < sortedSubCategoryList.Count - 1; i++) // Skip headerCat (index 0), headerList (index 1), and footer (last index)
                    {
                        var row = sortedSubCategoryList[i];
                        string description = row[0];
                        // Check if the description matches the pattern "\sD=\d+mm$" (space, D=, digits, mm at end)
                        if (Regex.IsMatch(description, @"\sD=\d+mm$"))
                        {
                            // Remove the matched pattern from the description
                            string updatedDescription = Regex.Replace(description, @"\sD=\d+mm$", "");
                            // Update the row with the new description
                            row[0] = updatedDescription;
                        }
                        // No need to do anything if pattern doesn't match; row remains unchanged
                    }
                }

                resultList.AddRange(sortedSubCategoryList); // Extend resultList with the sorted subcategory list

            }

            return resultList;
        }

        protected List<List<string>> _GetGroupedList(List<List<string>> notSortedList, string subCategory)
        {
            Document doc = RvtObjGroup.Doc;
            var headerCat = new List<string> { subCategory, "", "", "", "" };
            var headerList = new List<string> { "Description", "Lngth,m", "Product reference", "Change Number", "Comments" };
            var footer = new List<string> { "", "", "", "", "" };

            var uniqueGroups = notSortedList
                .GroupBy(row => (
                Description: $"{row[0]} D={Math.Ceiling(GetMmByFt(double.Parse(row[1])))}mm",
                ProductReference: row[2]))
                .Select(g => new List<string>
                {
                    g.Key.Description, // The modified description used as the grouping key
                    Math.Ceiling(GetMmByFt(g.Sum(row => double.Parse(row[3]))) / 1000).ToString(), // Sum of lengths in meters
                    g.Key.ProductReference,
                    RvtObjGroup.BoqPhase,
                    ""
                })
                .OrderBy(row => row[0])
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
    }
}

