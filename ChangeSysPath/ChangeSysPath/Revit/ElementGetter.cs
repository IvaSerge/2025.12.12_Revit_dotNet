using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ElementGetter;
using System.Windows.Controls;

namespace ChangeSysPath.Revit
{
    internal class ElementGetter
    {
        public static List<ElectricalSystem> GetElSysByElemIdStr(string elementIdStr, Document doc)
        {
            var elecSystemsList = new List<ElectricalSystem>();

            // Step 1: Convert string to ElementId
            if (!Int64.TryParse(elementIdStr, out Int64 idValue))
            {
                throw new ArgumentException("ElementId is wrong");
            }

            ElementId elementId = new ElementId(idValue);
            FamilyInstance rvtElement = (FamilyInstance)doc?.GetElement(elementId);

            // Step 2: Check if element exists
            if (rvtElement == null)
            {
                throw new ArgumentException("ElementId is wrong");
            }

            // Step 3: Check if element has BaseEquipment (i.e., is an Electrical Panel)
            bool isPanel = rvtElement.Category?.Id == new ElementId(BuiltInCategory.OST_ElectricalEquipment);
            if (isPanel)
            {
                // If it's a panel, get the main electrical system using GetPanelSystems
                ElectricalSystem mainSystem = Electrical.GetPanelSystems(rvtElement).Item1;
                if (mainSystem != null)
                {
                    elecSystemsList.Add(mainSystem);
                }
                else
                {
                    throw new InvalidOperationException($"No main circuits in panel found. Check object: {elementIdStr}");
                }
            }

            else
            {
                // Step 4: For other elements, get all electrical circuits
                var circuits = new List<ElectricalSystem>();
                circuits = rvtElement.MEPModel?.GetElectricalSystems()?.ToList() ?? new List<ElectricalSystem>();

                // Check if circuits were found
                if (circuits.Count == 0)
                {
                    throw new InvalidOperationException($"No electrical circuits found. Check object: {elementIdStr}");
                }

                // Step 5: Filter circuits based on conditions
                try {
                    elecSystemsList = circuits.Where(x =>
                    x.BaseEquipment != null &&
                    x.CircuitType == CircuitType.Circuit &&
                    x.LookupParameter("Disable_change_ of_ path").AsInteger() != 1
                ).ToList();
                }
                catch
                { 
                    throw new InvalidOperationException($"Parameter \"Disable_change_ of _path\" not found in model.");
                }

            }

            // Step 6: Return the filtered list of electrical systems
            return elecSystemsList;
        }

        public static FilteredElementCollector GetAllTraysCollector(Document doc)
        {
            List<ElementId> catIds = new List<ElementId>();
            ElementId trayCategoryId = ExtendedCollector.GetCategoryByBicName(doc, "OST_CableTray").Id;
            ElementId fittingCategoryId = ExtendedCollector.GetCategoryByBicName(doc, "OST_CableTrayFitting").Id;
            catIds.Add(trayCategoryId);
            catIds.Add(fittingCategoryId);
            ElementMulticategoryFilter multiCatFilter = new ElementMulticategoryFilter(catIds);
            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .WherePasses(multiCatFilter)
                .WhereElementIsNotElementType();
            return collector;
        }

        public static FilteredElementCollector GetAllElSys(Document doc)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .OfCategory(BuiltInCategory.OST_ElectricalCircuit)
                .WhereElementIsNotElementType();
            return collector;
        }
    }
}
