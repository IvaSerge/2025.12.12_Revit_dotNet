using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ElementGetter;
using System.Net;


namespace ChangeSysPath.CalculationObjects
{
    /// <summary>
    /// Class <c>TrazNet</c> represents Net of connected trays in Revit
    /// Each Net must have it's own ID
    /// For fast access without reading Revit, all nets will be saved at class variable
    /// </summary>
    internal class TrayNet
    {
        public static Document doc;

        public Graph NetGraph;

        public string NetName;
        public Dictionary<ElementId, Element> rvtInstances { get; set; } = new Dictionary<ElementId, Element>();
        public static Dictionary<string, TrayNet> TrayNets { get; set; } = new Dictionary<string, TrayNet>();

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
            List<Tuple<string, string>> netLinks = new List<Tuple<string, string>> ();


            /// Get Revit objects
            List<Element> traysFittingsByName = new List<Element>();
            List<string> categoriesToSearch = new List<string> { "OST_CableTray", "OST_CableTrayFitting" };
            traysFittingsByName = ElementGetter.ExtendedCollector.InstByMulticategoryParamValue(
                doc, categoriesToSearch, 
                "Cable Tray ID", netName)
                .ToList();

            if (traysFittingsByName.Count == 0 )
            {
                
                throw new NullReferenceException($"Net has no instances: {netName}");
            }

            /// create dictionary key = ID and Element
            foreach (Element rvtElement in traysFittingsByName)
            {
                ElementId rvtElementId = rvtElement.Id;
                this.rvtInstances.Add(rvtElementId, rvtElement);
            };

            List<ElementId> checkedIds = new List<ElementId>();
            Element anyElement = traysFittingsByName.First();
            Queue<Element> elementsToCheck = new Queue<Element>();
            elementsToCheck.Enqueue(anyElement);

            while (elementsToCheck.Count > 0)
            {
                Element checkingNow = elementsToCheck.Dequeue();
                ElementId checkingId = checkingNow.Id;

                /// No need to check element if it is already checked
                if (checkedIds?.Contains(checkingId) ?? false)
                {
                    continue;
                }

                checkedIds.Add(checkingId);
                List<Element>rvtTrayLinkedTo = new List<Element>();
                rvtTrayLinkedTo = getTrayLinks(checkingNow);

                /// Check if found elements are not in checkedIds
                /// Add new elements in que to be checked
                if (rvtTrayLinkedTo != null)
                {
                    foreach (Element rvtTrayLink in rvtTrayLinkedTo)
                    {
                        /// filter out self references
                        if ( rvtTrayLink.Id == checkingId ) { continue; }

                        /// Check if rvtTrayLink has correct "Cable ray Id" parameter value
                        if (Parameters.GetParamVal(rvtTrayLink,"Cable Tray ID").ToString() != netName)
                        {
                            throw new Exception(
                                $"Element do not has correct \"Cable Tray ID\". Check: {netName}, ElemetId: {rvtTrayLink.Id.ToString()}");
                        }

                        elementsToCheck.Enqueue ( rvtTrayLink );
                        netLinks.Add(new Tuple<string, string>(checkingId.ToString(), rvtTrayLink.Id.ToString()));
                    }
                }
            }

            /// Raise exception if checkedIds.Count != this.rvtInstances
            /// Because number of trays and fittings in description parameter not equal to actuall found net.
            if (checkedIds.Count != this.rvtInstances.Count)
            {
                throw new Exception($"Not all elements have correct \"Cable Tray ID\". Check: {netName}");
            }

            /// Create Graph based by relations
            this.NetGraph = new Graph(netLinks);

        }

        /// <summary>
        /// Finds the nearest tray or fitting elements to the specified start and end points.
        /// </summary>
        /// <param name="startPoint">The nearest start point for tray run.</param>
        /// <param name="endPoint">The nearest end point for tray run.</param>
        /// <returns>An array of two Elements representing the nearest tray elements to the start and end points.</returns>
        public Element[] GetInOutElements(XYZ startPoint, XYZ endPoint)
        {
            List<Element> elements = this.rvtInstances.Values.ToList();
            var nearestElements = new List<Element>(new Element[2]); // Pre-allocate for start and end
            var traysCategory = new ElementId(BuiltInCategory.OST_CableTray);
            var fittingCategory = new ElementId(BuiltInCategory.OST_CableTrayFitting);
            XYZ[] points = { startPoint, endPoint };

            for (int i = 0; i < points.Length; i++)
            {
                XYZ point = points[i];
                Element nearestElement = null;
                double minDistance = double.MaxValue;

                foreach (Element elem in elements)
                {

                    // Determine location point based on category
                    XYZ locationPoint = null;
                    if (elem.Category.Id == traysCategory && 
                        elem.Location is LocationCurve locCurve &&
                        locCurve.Curve is Line line)

                    {
                        locationPoint = line.Origin;
                    }

                    else if (elem.Category.Id == fittingCategory && elem.Location is LocationPoint locPoint)
                    {
                        locationPoint = locPoint.Point;
                    }

                    // Calculate distance
                    double distance = point.DistanceTo(locationPoint);
                    if (distance < minDistance)
                    {
                        minDistance = distance;
                        nearestElement = elem;
                    }
                }

                // Assign the nearest element for this point (start or end)
                nearestElements[i] = nearestElement;
            }

            return nearestElements.ToArray();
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
            /// TODO add Category check for fitting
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
