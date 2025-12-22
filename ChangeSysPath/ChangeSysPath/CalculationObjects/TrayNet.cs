using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Architecture;
using ElementGetter;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace ChangeSysPath.CalculationObjects
{
    /// <summary>
    /// Class <c>TrazNet</c> represents Net of connected trays in Revit
    /// Each Net must have it's own ID
    /// For fast access without reading Revit, all nets will be saved at class variable
    /// </summary>
    internal class TrayNet
    {
        public static Dictionary<string, TrayNet> TrayNets { get; set; } = new Dictionary<string, TrayNet>();
        public static Document doc;

        public string NetName;
        public Dictionary<string, Autodesk.Revit.DB.Element> rvtInstances { get; set; } = new Dictionary<string, Element>();

        public TrayNet(string netName)
        {
            this.NetName = netName;
        }

        /// <summary>
        /// Get relations between cable trays and fittings
        /// Relations are represented as pairs of neighbors.
        /// It is possible more than 1 neighbor.
        /// <example>
        /// Example: A-B, A-C means that object A is connected to B and C`
        /// </example>
        /// all conections are bi-directional.A-B and B-A would be created
        /// <returns>
        /// relation_list: list of pairs
        /// </returns>
        /// </summary>

        public void GetTrayRelations()
        {
            /// Get all elements that contain NetName
            /// Checking if all elements != elements checked
 
            string netName = this.NetName;
            Document doc = TrayNet.doc;
            List<string> categoriesToSearch = new List<string> { "OST_CableTray", "OST_CableTrayFitting" };

            List<Element> traysByName = new List<Element>();
            List<List<Element>> fittingsByName = new List<List<Element>>();

            traysByName = ElementGetter.ExtendedCollector.InstByMulticategoryParamValue(
                doc, categoriesToSearch, 
                "Cable Tray ID", netName)
                .ToList();

            if (traysByName.Count == 0 )
            {
                
                throw new NullReferenceException($"Net has no instances: {netName}");
            }

            /// create dictionary key = ID and Element
            foreach (Element rvtElement in traysByName)
            {
                string rvtElementIdStr = rvtElement.Id.ToString();
                this.rvtInstances.Add(rvtElementIdStr, rvtElement);
            };

            List<string> checkedIds = new List<string>();
            Element anyElement = traysByName.First();
            Queue<Element> elementsToCheck = new Queue<Element>();

            elementsToCheck.Enqueue(anyElement);
            while (elementsToCheck.Count > 0)
            {
                Element checkingNow = elementsToCheck.Dequeue();
                string checkingId = checkingNow.Id.ToString();

                /// No need to check element if it is already checked
                if (checkedIds?.Contains(checkingId) ?? false)
                {
                    continue;
                }

                checkedIds.Add(checkingId);
                List<Element>rvtTrayLinkedTo = new List<Element>();
                rvtTrayLinkedTo = getTrayLinks(checkingNow);

                /// TODO raise exception if checkedIds.Count != this.rvtInstances
                /// Because number of trays and fittings in description parameter not equal to actuall found net.
            }
        }

        /// <summary>
        /// Retrieves a list of elements (cable trays or fittings) connected to the given element via connectors.
        /// Supports elements in categories OST_CableTray and OST_CableTrayFitting.
        /// </summary>
        /// <param name="rvtElement">The Revit Element (cable tray or fitting) to find connected elements for.</param>
        /// <returns>A List<Element> containing all elements connected to the input element. Returns an empty list if no connections are found or if the element is of an unsupported category.</returns>
        /// <exception cref="ArgumentException">Thrown when the element is of an unsupported category.</exception>
        private static List<Element> getTrayLinks(Element rvtElement)
        {
            List<Element> allTrayLinks = new List<Element>();

            ConnectorManager connectorManager;
            /// Getting connection manager based on element category
            if (rvtElement is FamilyInstance fi)
            {
                connectorManager = fi.MEPModel.ConnectorManager;
            }
            else if(rvtElement is Autodesk.Revit.DB.Electrical.CableTray tr)
            {
                connectorManager = tr.ConnectorManager;
            }
            else
            {
                throw new NullReferenceException($"Element is of wrong category. Check: {rvtElement.Id.ToString()}");
            }

            foreach ( Connector con in connectorManager.Connectors)
            {
                ConnectorSet neibhourConnectors = con.AllRefs;
                if (neibhourConnectors.IsEmpty) { continue; }

                foreach ( Connector neibhourConnector in neibhourConnectors)
                {
                    allTrayLinks.Add(neibhourConnector.Owner);
                }
            }

            if (allTrayLinks.Count == 0) { return null; }
            else { return allTrayLinks; }
        }
    }
}
