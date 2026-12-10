using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Windows.Automation.Text;
using Autodesk.Revit.DB;
using static ElementGetter.Parameters;
using static ElementGetter.ExtendedCollector;
using ElementGetter;

namespace BoqExport
{
    public abstract partial class RvtObjGroup
    {
        /// <summary>
        /// Class represents groups of Revit objects, grouped by common properties.
        /// As example: grouped by category.
        /// </summary>

        public static Document Doc { get; set; }
        public static string BoqPhase { get; set; }
        /// <summary>
        /// Cable length multiplier from window spare % (e.g. 10% spare → 1.1).
        /// </summary>
        public static double CableSpare { get; set; } = 1.1;
        public string BicString { get; set; }
        public OrderedDictionary ParametersToExport { get; set; } // Excel Name - BIP pair
        public string BicName
        {
            get
            {
                return Doc != null && !string.IsNullOrEmpty(BicString)
                    ? GetCategoryByBicName(Doc, BicString).Name
                    : "Unknown"; // Fallback if Doc or BicString is null
            }
        }

        /// <summary>
        /// Generates the Bill of Quantities (BOQ) for the group as a list of lists.
        /// </summary>
        public abstract List<List<string>> GetBoq();

        /// <summary>
        /// Retrieves parameters of the Revit objects.
        /// </summary>
        public virtual List<List<string>> GetNotSortedParameters()
        {
            var outlist = new List<List<string>>();
            Element[] RevitElements = this._GetRevObjects();
            if (RevitElements == null) return null;
            List<List<string>> RvtParameterValues = this._GetObjectsParameters(RevitElements);
            return RvtParameterValues;
        }
        protected virtual List<List<string>> _GetObjectsParameters(Element[] rvtElementsList)
        {
            OrderedDictionary paramNames = this.ParametersToExport;
            var outlist = new List<List<string>>();
            foreach (Element rvtElement in rvtElementsList)
            {
                var workingElement = rvtElement as Element;

                var objParams = new List<string>();
                foreach (DictionaryEntry paramName in paramNames)
                {
                    string bipName = paramName.Value.ToString();
                    string paramStrValue = string.Empty;

                    // Try to get Element parameters
                    try
                    {
                        paramStrValue = GetParamVal(workingElement, bipName)?.ToString();
                    }
                    catch
                    {
                        paramStrValue = string.Empty;
                    }
                    if (string.IsNullOrEmpty(paramStrValue))
                    {
                        // Try to get parameter from Symbol. Missing parameter stays "".
                        try
                        {
                            ElementId famTypeId = workingElement.GetTypeId();
                            Element famType = RvtObjGroup.Doc.GetElement(famTypeId);
                            paramStrValue = GetParamVal(famType, bipName)?.ToString() ?? "";
                        }
                        catch
                        {
                            paramStrValue = string.Empty;
                        }
                    }

                    // Key is the Excel name. Value is the Revit parameter name.
                    // Throw only for Description; other empty fields stay "".
                    if (string.IsNullOrEmpty(paramStrValue) && paramName.Key?.ToString() == "Description")
                        throw new Exception($"Element has no Description. Check: {workingElement.Id}.");

                    objParams.Add(paramStrValue ?? "");
                }
                outlist.Add(objParams);
            }
            return outlist;
        }

        /// <summary>
        /// Parameter names used to match BOQ phase. Add names here to extend the search.
        /// </summary>
        private static readonly string[] BoqPhaseParamNames =
        {
            "BOQ Phase",
            "TSLA_SCOPE_ID"
        };

        /// <summary>
        /// True if any BOQ-phase parameter on the element equals <see cref="BoqPhase"/>.
        /// </summary>
        protected static bool MatchesBoqPhase(Element element)
        {
            if (element == null) return false;

            foreach (string paramName in BoqPhaseParamNames)
            {
                if (GetParamVal(element, paramName)?.ToString() == BoqPhase)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Collects instances in the given categories whose BOQ-phase parameter
        /// equals <see cref="BoqPhase"/>. Results are unique by element id.
        /// Missing parameters still throw (same as the collector).
        /// </summary>
        protected static Element[] GetElementsByBoqPhase(IEnumerable<string> bicStrings)
        {
            var uniqueById = new Dictionary<ElementId, Element>();

            foreach (string paramName in BoqPhaseParamNames)
            {
                IList<Element> found = ExtendedCollector.InstByMulticategoryParamValue(
                    Doc,
                    bicStrings,
                    paramName,
                    BoqPhase);

                foreach (Element el in found)
                {
                    uniqueById.TryAdd(el.Id, el);
                }
            }

            return uniqueById.Values.ToArray();
        }

        /// <summary>
        /// Retrieves Revit objects for the group.
        /// </summary>
        protected virtual Element[] _GetRevObjects()
        {
            return GetElementsByBoqPhase(new[] { BicString });
        }

        /// <summary>
        /// Groups a list of parameter values and calculates counts based on category and description.
        /// </summary>
        protected abstract List<List<string>> _GetGroupedList(List<List<string>> strings);
    }
}