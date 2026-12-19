using ChangeSysPath;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ChangeSysPath.CalculationObjects;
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
                string disableName = ParameterSettings.Name(ParameterSettings.DisablePathChange);
                try {
                    elecSystemsList = circuits.Where(x =>
                    x.BaseEquipment != null &&
                    x.CircuitType == CircuitType.Circuit &&
                    x.LookupParameter(disableName).AsInteger() != 1
                ).ToList();
                }
                catch
                { 
                    throw new InvalidOperationException($"Parameter \"{disableName}\" not found in model.");
                }

            }

            // Step 6: Return the filtered list of electrical systems
            return elecSystemsList;
        }

        public static FilteredElementCollector GetAllTraysCollector(Document doc)
        {
            // Same dictionary as TrayNet. Add a category there; this collector picks it up.
            List<ElementId> catIds = new List<ElementId>();
            foreach (List<BuiltInCategory> categories in TrayNet.NetCategories.Values)
            {
                foreach (BuiltInCategory bic in categories)
                {
                    Category category = ExtendedCollector.GetCategoryByBicName(doc, bic.ToString());
                    if (category == null)
                    {
                        throw new UnsupportedCategoryException(
                            $"Category \"{bic}\" is missing in the document. Category is not supported.");
                    }
                    catIds.Add(category.Id);
                }
            }

            ElementMulticategoryFilter multiCatFilter = new ElementMulticategoryFilter(catIds);
            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .WherePasses(multiCatFilter)
                .WhereElementIsNotElementType();

            // The filter should already exclude other categories. If one still gets in, stop.
            foreach (Element elem in collector)
            {
                TrayNet.EnsureSupportedCategory(elem);
            }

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
