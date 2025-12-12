using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using Microsoft.Office.Interop.Excel;
using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using static ElementGetter.Parameters;

namespace BoqExport
{
    public partial class Ducts : LengthBasedObject
    {
        public Ducts()
        {
            this.BicString = "OST_DuctCurves";

            // parameters to export are pre defined for Length based object
            // and to be set during initialisation
            var paramNames = new OrderedDictionary();
            paramNames.Add("Description", "ALL_MODEL_DESCRIPTION");       // 0
            paramNames.Add("Width", "RBS_CURVE_WIDTH_PARAM");   // 1
            paramNames.Add("Height", "RBS_CURVE_HEIGHT_PARAM"); // 2
            paramNames.Add("Product reference", "ALL_MODEL_MANUFACTURER");  // 3
            paramNames.Add("Lngth,m", "CURVE_ELEM_LENGTH");         // 4
            paramNames.Add("Sub-category", "ALL_MODEL_TYPE_COMMENTS");  // 5

            this.ParametersToExport = paramNames;
        }
        public override List<List<string>> GetBoq()
        {
            // Duts are specific, as lot of different systems may be presented as duct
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
                .Select(row =>
                {
                    // Parse Width (row[2]) and Height (row[3])
                    double width = double.Parse(row[1]);
                    double height = double.Parse(row[2]);

                    // Normalize dimensions: maxDim first, minDim second
                    double maxDim = Math.Max(width, height);
                    double minDim = Math.Min(width, height);

                    // Create normalized description for grouping
                    string normalizedDesc = $"{row[0]} {Math.Ceiling(GetMmByFt(maxDim))}x{Math.Ceiling(GetMmByFt(minDim))}";

                return new
                    {
                        NormalizedDescription = normalizedDesc,
                        Length = row[4], // For summing
                        ProductReference = row[3], // For grouping
                    };
                })
               .GroupBy(item => (item.NormalizedDescription, item.ProductReference))
                .Select(g => new List<string>
                {
                    g.Key.NormalizedDescription, // Normalized description (e.g., "duct 300x200")
                    Math.Ceiling(GetMmByFt(g.Sum(item => double.Parse(item.Length))) / 1000).ToString(), // Length
                    g.Key.ProductReference, // Product reference
                    RvtObjGroup.BoqPhase,
                    "" // Comments
                })
                .OrderBy(row => row[0]) // Sort by Description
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

