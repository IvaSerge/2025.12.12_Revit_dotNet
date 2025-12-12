using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Runtime.CompilerServices;
using System.Windows.Controls;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using static ElementGetter.Parameters;

namespace BoqExport
{
    public partial class CableTrays : LengthBasedObject
    {
        public CableTrays()
        {
            this.BicString = "OST_CableTray";

            // parameters to export are pre defined for Length based object
            // and to be set during initialisation
            var paramNames = new OrderedDictionary();
            paramNames.Add("Description", "ALL_MODEL_MODEL");       // 0
            paramNames.Add("Width", "RBS_CABLETRAY_WIDTH_PARAM");   // 1
            paramNames.Add("Height", "RBS_CABLETRAY_HEIGHT_PARAM"); // 2
            paramNames.Add("Product reference", "ALL_MODEL_MANUFACTURER");  // 3
            paramNames.Add("Lngth,m", "CURVE_ELEM_LENGTH");         // 4
            this.ParametersToExport = paramNames;
        }
        public override List<List<string>> GetBoq()
        {
            List<List<string>> outlist = base.GetBoq();  // Get not sorted list
            if (outlist.Count == 0) return null;
            outlist = _GetGroupedList(outlist);
            return outlist;

        }
        protected override List<List<string>> _GetGroupedList(List<List<string>> notSortedList)
        {
            Document doc = RvtObjGroup.Doc;
            var headerCat = new List<string> { "Cable trays", "", "", "", "" };
            var headerList = new List<string> { "Description", "Lngth,m", "Product reference", "Change Number", "Comments" };
            var footer = new List<string> { "", "", "", "", "" };
            var uniqueGroups = notSortedList
                .OrderBy(row => row[0])  // Tray Type
                .ThenBy(row => row[1])
                .ThenBy(row => row[2])
                .GroupBy(row => (row[0], row[1], row[2], row[3]))
                .Select(g => new List<string>
                    {
                        $"{g.Key.Item1} " +
                            $"{Math.Ceiling(GetMmByFt(double.Parse(g.Key.Item2))).ToString()}" +
                            $"x" +
                            $"{Math.Ceiling(GetMmByFt(double.Parse(g.Key.Item3))).ToString()}",

                        Math.Ceiling
                        (
                            GetMmByFt
                            (
                                g.Sum ( row => double.Parse(row[4]) )
                             ) / 1000
                         ).ToString(),

                        g.Key.Item4,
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
    }
}

