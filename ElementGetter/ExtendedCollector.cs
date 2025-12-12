using Autodesk.Revit.DB;
using System;
using System.Collections.Generic;

namespace ElementGetter
{
    public class ExtendedCollector
    {
        public static Category GetCategoryByBicName(Document doc, string bicString)
        {
            BuiltInCategory bicValue = (BuiltInCategory)Enum.Parse(typeof(BuiltInCategory), bicString);
            return Category.GetCategory(doc, bicValue);
        }

        public static IList<Element> GetInstByCatStrParamValue(Document doc, BuiltInCategory bic, BuiltInParameter bip, string val, bool isType)
        {
            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .OfCategory(bic);

            if (isType)
                collector.WhereElementIsElementType();
            else
                collector.WhereElementIsNotElementType();

            FilterStringContains fnrvStr = new FilterStringContains();
            ParameterValueProvider pvp = new ParameterValueProvider(new ElementId((long)bip));
            FilterStringRule frule = new FilterStringRule(pvp, fnrvStr, val);
            ElementParameterFilter filter = new ElementParameterFilter(frule);

            collector.WherePasses(filter);

            return collector.ToElements();
        }

        public static FamilySymbol GetTypeByBicFamType(Document doc, BuiltInCategory bic, string fNam, string tNam)
        {
            FilterStringEquals fnrvStr = new FilterStringEquals();

            ParameterValueProvider pvpType = new ParameterValueProvider(new ElementId((long)BuiltInParameter.SYMBOL_NAME_PARAM));
            ParameterValueProvider pvpFam = new ParameterValueProvider(new ElementId((long)BuiltInParameter.ALL_MODEL_FAMILY_NAME));

            FilterStringRule fruleF = new FilterStringRule(pvpFam, fnrvStr, fNam);
            ElementParameterFilter filterF = new ElementParameterFilter(fruleF);

            FilterStringRule fruleT = new FilterStringRule(pvpType, fnrvStr, tNam);
            ElementParameterFilter filterT = new ElementParameterFilter(fruleT);

            LogicalAndFilter filter = new LogicalAndFilter(filterT, filterF);

            FilteredElementCollector collector = new FilteredElementCollector(doc)
                .OfCategory(bic)
                .WhereElementIsElementType()
                .WherePasses(filter);

            return collector.FirstElement() as FamilySymbol;
        }

        public static IList<Element> InstByMulticategoryParamValue
            (
                Document doc,
                IEnumerable<string> bicStringsList,
                string paramName,
                string paramValue
            )
        {
            // Find the parameter ID by name
            FilteredElementCollector paramCollector = new FilteredElementCollector(doc).OfClass(typeof(ParameterElement));
            var parameterElements = paramCollector.ToElements();
            ElementId parameterId = null;
            foreach (ParameterElement pe in parameterElements)
            {
                if (pe.Name == paramName)
                {
                    parameterId = pe.Id;
                    break;
                }
            }
            if (parameterId == null)
            {
                throw new Exception("Parameter not found");
            }

            // Parameter filter
            ParameterValueProvider pvp = new ParameterValueProvider(parameterId);
            FilterStringRule rule = new FilterStringRule(pvp, new FilterStringEquals(), paramValue);
            ElementParameterFilter paramFilter = new ElementParameterFilter(rule);

            // Category filter
            List<ElementId> catIds = new List<ElementId>();
            foreach (string bicStr in bicStringsList)
            {
                Category cat = GetCategoryByBicName(doc, bicStr);
                if (cat != null)
                {
                    catIds.Add(cat.Id);
                }
            }
            ElementMulticategoryFilter multiCatFilter = new ElementMulticategoryFilter(catIds);

            // Combine filters
            LogicalAndFilter mainFilter = new LogicalAndFilter(multiCatFilter, paramFilter);

            // Collect elements
            FilteredElementCollector collector = new FilteredElementCollector(doc).WherePasses(mainFilter);
            return collector.ToElements();
        }
    }
}