using ChangeSysPath;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using ElementGetter;

namespace ChangeSysPath.CalculationObjects
{
    /// <summary>
    /// Class <c>TrazNet</c> represents Net of connected trays in Revit
    /// Each Net must have it's own ID
    /// For fast access without reading Revit, all nets will be saved at class variable
    /// </summary>
    internal class TrayNet
    {
        /// <summary>
        /// Role of a category inside a net.
        /// CurveBasedObjects are linear MEP curves (two connector origins).
        /// Fittings are point objects (LocationPoint).
        /// </summary>
        internal enum NetObjectKind
        {
            CurveBasedObjects,
            Fittings
        }

        /// <summary>
        /// Categories that belong to a net.
        /// To support pipes, ducts or their fittings, add the BuiltInCategory to the matching list.
        /// Search, point extraction and link filtering read this dictionary and do not name categories themselves.
        /// </summary>
        internal static readonly Dictionary<NetObjectKind, List<BuiltInCategory>> NetCategories =
            new Dictionary<NetObjectKind, List<BuiltInCategory>>
            {
                {
                    NetObjectKind.CurveBasedObjects, new List<BuiltInCategory>
                    {
                        BuiltInCategory.OST_CableTray,
                        BuiltInCategory.OST_Conduit,
                    }
                },
                {
                    NetObjectKind.Fittings, new List<BuiltInCategory>
                    {
                        BuiltInCategory.OST_CableTrayFitting,
                        BuiltInCategory.OST_ConduitFitting,
                    }
                },
            };

        private Document doc { get; }
        private ElementId traysCategory { get; }
        private ElementId fittingCategory { get; }
        public Graph NetGraph { get; private set; }
        public string NetName { get; }
        public Dictionary<ElementId, Tuple<Element, XYZ[]>> rvtInstances { get; set; } = new Dictionary<ElementId, Tuple<Element, XYZ[]>>();
        public XYZ[] pointsOfNet { get; private set; }

        // Simplified constructor
        public TrayNet(string netName)
        {
            this.NetName = netName;
        }

        public TrayNet(string netName, TrayNetManager trayNetManager)
        {
            this.doc = trayNetManager.Doc;
            this.NetName = netName;
            this.traysCategory = trayNetManager.TraysCategoryId;
            this.fittingCategory = trayNetManager.FittingCategoryId;
            this.GetTrayRelations();
            this.GetAllPointsOfNet();
        }

        /// <summary>
        /// Finds the nearest tray or fitting element to the specified start point.
        /// </summary>
        /// <param name="startPoint">The nearest start point for tray run.</param>
        public Element GetNearestElementByPoint(XYZ startPoint)
        {
            Tuple<Element, XYZ[]>[] elemPointList = this.rvtInstances.Values.ToArray();
            double minDistance = double.MaxValue;

            Element nearestElement = null;

            foreach (Tuple<Element, XYZ[]> tpl in elemPointList)
            {
                XYZ[] locationPoints = tpl.Item2;
                /// Get distance by location points. If there are several location points - get minimal
                foreach (XYZ locationPnt in locationPoints)
                {

                    double currentDistance = startPoint.DistanceTo(locationPnt);
                    if (currentDistance == 0)
                    {
                        return nearestElement = tpl.Item1;
                    }
                    else if (currentDistance < minDistance)
                    {
                        minDistance = currentDistance;
                        nearestElement = tpl.Item1;
                    }
                }
            }

            return nearestElement;

        }

        /// <summary>
        /// Finds the nearest point and associated element in the next network from any point of any element in the current network.
        /// </summary>
        /// <param name="nextNet">The next TrayNet to search for the nearest point.</param>
        /// <returns>A tuple containing the XYZ location of the nearest point in nextNet and the associated Element, or (null, null) if no valid points are found.</returns>
        public XYZ FindNearestPointToNextNet(TrayNet nextNet)
        {
            XYZ nearestPoint = null;
            double minDistance = double.MaxValue;

            // Extract precomputed locations for current and next networks
            var currentPoints = this.pointsOfNet;
            var nextPoints = nextNet.pointsOfNet;

            foreach (XYZ currentPoint in currentPoints)
            {

                foreach (XYZ nextPoint in nextPoints)
                {
                    double currentDistance = nextPoint.DistanceTo(currentPoint);
                    if (currentDistance < minDistance)
                    {
                        minDistance = currentDistance;
                        nearestPoint = nextPoint;
                    }
                }
            }
            return (nearestPoint);
        }

        /// <summary>
        /// Extracts the location points of an element based on its role in <see cref="NetCategories"/>.
        /// Curve-based objects return connector origins. Fittings return the insertion point.
        /// </summary>
        /// <param name="elem">The element to get the location point for.</param>
        /// <returns>The XYZ location points, or null if the category is not in the dictionary.</returns>
        public static XYZ[] GetLocationPoint(Element elem)
        {
            if (IsKind(elem, NetObjectKind.CurveBasedObjects))
            {
                // CableTray, Conduit, Pipe and Duct all inherit MEPCurve, which owns ConnectorManager.
                if (elem is MEPCurve mepCurve)
                {
                    var locationOrigins = new List<XYZ>();
                    foreach (Connector connector in mepCurve.ConnectorManager.Connectors)
                    {
                        locationOrigins.Add(connector.Origin);
                    }

                    return locationOrigins.ToArray();
                }

                return null;
            }

            if (IsKind(elem, NetObjectKind.Fittings) && elem.Location is LocationPoint locPoint)
            {
                return new XYZ[] { locPoint.Point };
            }

            return null;
        }

        /// <summary>
        /// BIC names of every category in <see cref="NetCategories"/>, for the multicategory collector.
        /// </summary>
        private static List<string> GetNetCategoryNames()
        {
            return NetCategories.Values
                .SelectMany(categories => categories)
                .Select(bic => bic.ToString())
                .ToList();
        }

        private static bool IsKind(Element elem, NetObjectKind kind)
        {
            if (elem?.Category == null || !NetCategories.ContainsKey(kind))
            {
                return false;
            }

            ElementId categoryId = elem.Category.Id;
            foreach (BuiltInCategory bic in NetCategories[kind])
            {
                if (categoryId == new ElementId(bic))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsKnownNetCategory(Element elem)
        {
            return IsKind(elem, NetObjectKind.CurveBasedObjects) || IsKind(elem, NetObjectKind.Fittings);
        }

        /// <summary>
        /// Stops the script when an element outside <see cref="NetCategories"/> is found.
        /// </summary>
        internal static void EnsureSupportedCategory(Element elem, Element connectedTo = null)
        {
            if (IsKnownNetCategory(elem))
            {
                return;
            }

            string name = elem?.Name ?? "(no name)";
            string id = elem?.Id?.ToString() ?? "(no Id)";
            string categoryName = elem?.Category?.Name ?? "(no category)";
            string connected = connectedTo == null
                ? ""
                : $" Connected to element \"{connectedTo.Name}\" (Id {connectedTo.Id}).";

            throw new UnsupportedCategoryException(
                $"Element \"{name}\" (Id {id}). Category \"{categoryName}\" is not supported.{connected}");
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
        private void GetTrayRelations()
        {
            /// Get all elements that contain NetName
            /// Checking if all elements != elements checked
            string netName = this.NetName;
            List<Tuple<string, string>> netLinks = new List<Tuple<string, string>>();

            /// Get Revit objects. Categories come from NetCategories, not from a hardcoded list.
            List<Element> traysFittingsByName = new List<Element>();
            List<string> categoriesToSearch = GetNetCategoryNames();
            traysFittingsByName = ElementGetter.ExtendedCollector.InstByMulticategoryParamValue(
                doc, categoriesToSearch,
                ParameterSettings.Name(ParameterSettings.NetId), netName)
                .ToList();

            if (traysFittingsByName.Count == 0)
            {

                throw new NullReferenceException($"Net has no instances: {netName}");
            }

            /// create dictionary key = ID and Element
            foreach (Element rvtElement in traysFittingsByName)
            {
                ElementId rvtElementId = rvtElement.Id;
                XYZ[] rvtElemLocation = GetLocationPoint(rvtElement);
                this.rvtInstances.Add(rvtElementId, new Tuple<Element, XYZ[]>(rvtElement, rvtElemLocation));
            }
            ;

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
                List<Element> rvtTrayLinkedTo = new List<Element>();
                rvtTrayLinkedTo = getTrayLinks(checkingNow);

                /// Check if found elements are not in checkedIds
                /// Add new elements in que to be checked
                if (rvtTrayLinkedTo != null)
                {
                    foreach (Element rvtTrayLink in rvtTrayLinkedTo)
                    {
                        /// filter out self references
                        if (rvtTrayLink.Id == checkingId) { continue; }

                        /// Check if rvtTrayLink has correct "Cable ray Id" parameter value
                        string netIdName = ParameterSettings.Name(ParameterSettings.NetId);
                        string trayNameParam = Parameters.GetParamVal(rvtTrayLink, netIdName);
                        if (trayNameParam == null || trayNameParam != netName)
                        {
                            throw new Exception(
                                $"Element do not has correct \"{netIdName}\". Check: {netName}, ElemetId: {rvtTrayLink.Id.ToString()}");
                        }

                        elementsToCheck.Enqueue(rvtTrayLink);
                        netLinks.Add(new Tuple<string, string>(checkingId.ToString(), rvtTrayLink.Id.ToString()));
                    }
                }
            }

            /// Raise exception if checkedIds.Count != this.rvtInstances
            /// Because number of trays and fittings in description parameter not equal to actuall found net.
            if (checkedIds.Count != this.rvtInstances.Count)
            {
                string idsString = checkedIds.Any()
                        ? string.Join(",", checkedIds.Select(id => id.Value.ToString()))
                        : "No IDs";
                throw new Exception($"Duplicates of sytem found. Check: {netName}, IDs to check: {idsString}");
            }

            /// Create Graph based by relations
            this.NetGraph = new Graph(netLinks);
        }
        private void GetAllPointsOfNet()
        {
            this.pointsOfNet = this.rvtInstances.Values
                .Select(tuple => tuple.Item2) // Extract XYZ[] from each tuple
                .SelectMany(points => points) // Flatten the arrays into a single sequence
                .ToArray(); // Convert to XYZ[] array
        }

        /// <summary>
        /// Retrieves a list of elements (cable trays or fittings) connected to the given element via connectors.
        /// Follows connectors of categories listed in NetCategories. An unknown neighbor stops the script.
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
            else if (rvtElement is MEPCurve mepCurve)
            {
                // Covers both CableTray and Conduit. Conduit is not a CableTray.
                connectorManager = mepCurve.ConnectorManager;
            }
            else
            {
                throw new NullReferenceException($"Element is of wrong category. Check: {rvtElement.Id.ToString()}");
            }

            foreach (Connector con in connectorManager.Connectors)
            {
                ConnectorSet neibhourConnectors = con.AllRefs;
                if (neibhourConnectors.IsEmpty) { continue; }

                foreach (Connector neibhourConnector in neibhourConnectors)
                {
                    Element owner = neibhourConnector.Owner;
                    // A neighbor outside the dictionary is a wrong element hanging on the net. Stop.
                    EnsureSupportedCategory(owner, rvtElement);
                    allTrayLinks.Add(owner);
                }
            }

            if (allTrayLinks.Count == 0) { return null; }
            else { return allTrayLinks; }
        }
    }

    /// <summary>
    /// An element or category outside <see cref="TrayNet.NetCategories"/> was found.
    /// Callers must not swallow this: the script has to stop and show the message.
    /// </summary>
    internal class UnsupportedCategoryException : InvalidOperationException
    {
        public UnsupportedCategoryException(string message) : base(message)
        {
        }
    }
}
