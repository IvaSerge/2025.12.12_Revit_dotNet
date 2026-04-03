using System.Collections.Specialized;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using static ElementGetter.Parameters;
using static ElementGetter.ExtendedCollector;

namespace BoqExport
{
    public class ElectricalObjects : RvtObjGroup
    {
        /// <summary>
        /// Class creates and works with elements sorted by category.
        /// </summary>

        public ElectricalObjects(string bicString)
        {
            BicString = bicString;

            // parameters to export are pre defined for Electrical object
            // and to be set during initialisation
            var paramNames = new OrderedDictionary
            {
                { "Description", "ALL_MODEL_DESCRIPTION" },
                { "Product reference", "ALL_MODEL_MANUFACTURER" }
            };

            ParametersToExport = paramNames;
        }

        public override List<List<string>> GetBoq()
        {
            var outlist = new List<List<string>>();
            outlist = GetNotSortedParameters();
            if (outlist.Count == 0) return null;

            //Add additional elements if BicString is "OST_DataDevices"
            if (BicString == "OST_DataDevices")
                {
                    outlist = AddAdditionalDataDevices(outlist);
                }

            outlist = _GetGroupedList(outlist);

            return outlist;
        }

        private List<List<string>> AddAdditionalDataDevices(List<List<string>> rvtParameterValues)
        {
            var additionalElems = new List<List<string>>();
            // Get data circuits with BOQ Phase matching BoqPhase
            Element[] allCircuits = InstByMulticategoryParamValue(
                RvtObjGroup.Doc,
                new[] { "OST_ElectricalCircuit" },
                "BOQ Phase",
                RvtObjGroup.BoqPhase
                ).ToArray();

            if (allCircuits != null)
            {
                var dataCircuits = allCircuits
                    .Where(c => c is ElectricalSystem es && es.SystemType == ElectricalSystemType.Data)
                    .ToList();
                int circuitsCount = dataCircuits.Count;

                // Add 2 jacks per data circuit
                if (circuitsCount > 0)
                {
                    var jackEntry = new List<string>
                    {
                        "Jack Category 6A shielded",    // Description
                        "Tesla product standard B.4.1", // Reference
                    };
                    for (int i = 0; i < 2 * circuitsCount; i++)
                    {
                        additionalElems.Add(jackEntry);
                    }
                }
            }


            // Add patch cables for each "access point" in existing parameters
            if (rvtParameterValues != null)
            {
                int wifiCount = rvtParameterValues.Count(row => row[0].ToLower().Contains("access point"));
                if (wifiCount > 0)
                {
                    var patchEntry = new List<string>
                    {
                        "Patch cable category 6A shielded", // Description
                        "Not product specific",         // Reference
                    };
                    for (int i = 0; i < wifiCount; i++)
                    {
                        additionalElems.Add(patchEntry);
                    }
                }
            }

            // Combine original parameters with additional elements
            additionalElems.AddRange(rvtParameterValues);

            return additionalElems;
        }

        protected override Element[] _GetRevObjects()
        {
            Element[] elementsList = base._GetRevObjects();

            // Extend hard wired connection with as much points, as electrical cricuits found
            if (elementsList != null)
            {
                var expandedList = new List<Element>();
                foreach (Element elem in elementsList)
                {
                    expandedList.Add(elem);

                    FamilyInstance fi = elem as FamilyInstance;
                    if (fi != null)
                    {
                        string elemTypeName = GetParamVal(fi.Symbol, "ALL_MODEL_DESCRIPTION")?.ToString() ?? "";
                        if (string.IsNullOrEmpty(elemTypeName))
                        {
                            string typeName = fi.Symbol.Name;
                            string elemInstanceId = fi.Id.ToString();
                            throw new ArgumentException($"Description for family type \"{typeName}\" is emty. Check instance: \"{elemInstanceId}\"");
                        }
                        if (elemTypeName.ToLower().Contains("hard wired connection"))
                        {
                            try
                            {
                                ISet<ElectricalSystem> circuits = fi.MEPModel.GetElectricalSystems();
                                if (circuits != null)
                                {
                                    var filteredCircuits = circuits
                                        .Where(c => GetParamVal(c, "BOQ Phase")?.ToString() == RvtObjGroup.BoqPhase)
                                        .ToList();
                                    int circuitsCount = filteredCircuits.Count;
                                    int multiplyCount = circuitsCount - 1;

                                    if (multiplyCount > 0)
                                    {
                                        for (int i = 0; i < multiplyCount; i++)
                                        {
                                            expandedList.Add(elem);
                                        }
                                    }
                                }
                            }
                            catch
                            {
                                continue;
                            }
                        }
                    }
                }
                return expandedList.ToArray();
            }

            return null;
        }

        protected override List<List<string>> _GetGroupedList(List<List<string>> notSortedList)
        {
            var outlist = new List<List<string>>();
            var changeNumber = RvtObjGroup.BoqPhase;
            var categoryName = BicName;
            var headerCat = new List<string> { categoryName, "", "", "", "" };
            var headerList = new List<string> { "Description", "Count", "Product reference", "Change Number", "Comments" };
            var footer = new List<string> { "", "", "", "", "" };

            var sortedList = notSortedList
                .OrderBy(row => row[0]) // By cicruit type
                .GroupBy(row => (row[0], row[1]))
                .Select
                (
                    g => new List<string> 
                    {
                        g.Key.Item1,  // Description
                        g.Count().ToString(),
                        g.Key.Item2,  // Product reference
                        changeNumber,
                        ""
                     }
                ).ToList();

            outlist.Add(headerCat);
            outlist.Add(headerList);
            outlist.AddRange(sortedList);
            outlist.Add(footer);

            return outlist;
        }
    }
}