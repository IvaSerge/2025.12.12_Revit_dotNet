using System.Collections.Specialized;
using System.Globalization;
using Autodesk.Revit.DB;

namespace BoqExport
{
    public partial class AdditionalElements : RvtObjGroup
    {
        public AdditionalElements()
        {
            BicString = "OST_DetailComponents";
            var paramNames = new OrderedDictionary
            {
                { "Description", "ALL_MODEL_DESCRIPTION" },     // 0
                { "Count", "ALL_MODEL_COUNT" },                 // 1
                { "Product reference", "ALL_MODEL_MANUFACTURER" } // 2
            };
            ParametersToExport = paramNames;
        }

        public override List<List<string>> GetBoq()
        {
            List<List<string>> elementList = GetNotSortedParameters();
            if (elementList == null || elementList.Count == 0)
                return null;

            elementList = _GetGroupedList(elementList);
            return elementList;
        }

        /// <summary>
        /// In this case no sorting needed. Means that count is provided inside the family directly
        /// </summary>
        protected override List<List<string>> _GetGroupedList(List<List<string>> notSortedList)
        {
            var outlist = new List<List<string>>();
            var changeNumber = RvtObjGroup.BoqPhase;
            var categoryName = "Additional parts and works";
            var headerCat = new List<string> { categoryName, "", "", "", "" };
            var headerList = new List<string> { "Description", "Count", "Product reference", "Change Number", "Comments" };
            var footer = new List<string> { "", "", "", "", "" };

            foreach (List<string> row in notSortedList)
                row.AddRange(new[] { changeNumber, "" });

            var sortedList = notSortedList;

            outlist.Add(headerCat);
            outlist.Add(headerList);
            outlist.AddRange(sortedList);
            outlist.Add(footer);

            return outlist;
        }

    }
}
