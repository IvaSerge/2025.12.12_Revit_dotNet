using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using System.Reflection.Metadata.Ecma335;

namespace ChangeSysPath.CalculationObjects
{
    internal class ElSys
    {
        public ElectricalSystem RvtElSys { get; set; }
        public List<FamilyInstance> SortedCiruitElements { get; set; }
        public FamilyInstance RvtBoard { get; set; }
        public string[] NetNamesList { get; private set; }
        public XYZ[] Path { get; private set; }

        public ElSys(ElectricalSystem rvtElSys)
        {
            // Initialize the instance variable with the provided rvtElSys
            this.RvtElSys = rvtElSys;
            this.RvtBoard = rvtElSys.BaseEquipment;
            this.GetTrayIds();
            this.GetSortedElements();
        }

        /// <summary>
        /// Creates a list of XYZ as path of the net
        /// </summary>
        public void GetPathPoints(TrayNetManager trayNetManager)
        {
            var allSysNets = new List<List<XYZ[]>>();
            XYZ[] startPoint = [this.FindConnectorOrigin(this.SortedCiruitElements.First())];

            var startPointList = new List<XYZ[]> { startPoint };
            List<List<XYZ[]>> netPoints = new List<List<XYZ[]>>();

            var elementPoints = new List<XYZ[]>();
            PathFinder pathFinder = new PathFinder();

            // Add additional element poins sorting
            // I can't find other method to find nearest path but to get pathes for each point separately.
            // When the shortest path found for first point, other points need to be sorted baised on this first point
            if (this.SortedCiruitElements.Count > 2)
            {
                // For each element find path
                // As the first element for sorting get the element with shortest path
                // Update SortedCircuitElements by first element

                FamilyInstance firstInstance = this.SortedCiruitElements[1];
                double minLengthToElement = double.MaxValue;
                foreach (FamilyInstance elem in  this.SortedCiruitElements.Skip(1))
                {
                    XYZ[] tempInsertPoint = [this.FindConnectorOrigin(elem)];
                    List<List<XYZ[]>> tempNetPoints = FindTrayRuns(tempInsertPoint.First(), trayNetManager);
                    var temporaryNets = new List<List<XYZ[]>> { startPointList };
                    temporaryNets.AddRange(tempNetPoints);
                    temporaryNets.Add(new List<XYZ[]> { tempInsertPoint });
                    XYZ[] tempPath = pathFinder.BuildPath(temporaryNets);
                    double lengthToElement = pathFinder.GetPathLengthByPointList(tempPath);
                    if (lengthToElement < minLengthToElement)
                    {
                        minLengthToElement = lengthToElement;
                        firstInstance = elem;
                        netPoints = tempNetPoints;
                    }
                }

                this.GetSortedElementsByFirstPoint(this.FindConnectorOrigin(firstInstance));

            }

            foreach (FamilyInstance elem in this.SortedCiruitElements.Skip(1))
            {
                XYZ[] insertPoint = [this.FindConnectorOrigin(elem)];
                elementPoints.Add(insertPoint);
            }

            allSysNets.Add(startPointList);
            allSysNets.AddRange(netPoints);
            allSysNets.Add(elementPoints);

            this.Path = pathFinder.BuildPath(allSysNets);
        }

        /// <summary>
        /// Search for cable tryas, that cabel pulled through
        /// </summary>
        public List<List<XYZ[]>> FindTrayRuns(XYZ elSysTrayEnd, TrayNetManager trayNetManager)
        {
            XYZ elSysTrayStart = this.FindConnectorOrigin(this.SortedCiruitElements[0]); // Electrical panel as starting point
            string[] routNames = this.NetNamesList;
            var trayRun = new List<XYZ[]>();
            var allRuns = new List<List<XYZ[]>>();
            var testInstancesList = new List<Element>();


            /// Find nets by List of names
            Queue<TrayNet> sysNets = new Queue<TrayNet>();
            foreach (string routName in routNames)
            {
                sysNets.Enqueue(trayNetManager.TrayNets[routName]);
            }

            XYZ startPoint = elSysTrayStart;
            XYZ endPoint = null;
            while (sysNets.Count > 0)
            {
                TrayNet currentNet = sysNets.Dequeue();
                /// Check if there is next object
                if (sysNets.TryPeek(out TrayNet nextNet))
                {
                    /// Find connection point between currentNet and nextNet
                    endPoint = currentNet.FindNearestPointToNextNet(nextNet);
                }

                /// No next trayNet found
                else
                {
                    endPoint = elSysTrayEnd;
                }

                Element startElement = currentNet.GetNearestElementByPoint(startPoint);
                Element endElement = currentNet.GetNearestElementByPoint(endPoint);

                /// It is only one element
                if (startElement == endElement)
                {
                    XYZ[] elemetPoints = TrayNet.GetLocationPoint(startElement);
                    trayRun.Add(elemetPoints);
                    testInstancesList.Add(startElement);
                }

                /// Else - serach path in graph
                else
                {
                    List<string> pathId = currentNet.NetGraph.FindShortestPath(startElement.Id.ToString(), endElement.Id.ToString());
                    List<Element> runAlongCurrentNet = new List<Element>();
                    foreach (string idString in pathId)
                    {
                        Element trayElement = currentNet.rvtInstances[new ElementId(Int64.Parse(idString))].Item1;
                        XYZ[] elemetPoints = TrayNet.GetLocationPoint(trayElement);
                        trayRun.Add(elemetPoints);
                        testInstancesList.Add(trayElement);
                    }
                }

                allRuns.Add(trayRun);
                trayRun = new List<XYZ[]>();
                startPoint = endPoint;
            }

            return allRuns;
        }

        /// <summary>
        /// Retrieves a list of individual tray IDs from the "Cable Tray ID" parameter of the associated ElectricalSystem.
        /// The parameter value is expected to be a string of tray IDs separated by '-' (e.g., "tray1-tray2-tray3").
        /// </summary>
        /// <returns>A List<string> containing the individual tray IDs. Returns an empty list if the parameter is null or empty.</returns>
        private void GetTrayIds()
        {
            List<string> splitedTrayIds = new List<string>();
            ElectricalSystem elSys = this.RvtElSys;
            string trayIdsString = ElementGetter.Parameters.GetParamVal(elSys, "Cable Tray ID");

            if (!string.IsNullOrEmpty(trayIdsString))
            {
                splitedTrayIds = trayIdsString.Split('-').ToList();
                splitedTrayIds = splitedTrayIds.Select(id => id.Trim()).Where(id => !string.IsNullOrEmpty(id)).ToList();

                this.NetNamesList = splitedTrayIds.ToArray();

                return;
            }

        }

        /// <summary>
        /// Sorts the elements of the electrical system by nearest distance starting from the base equipment.
        /// Pre-calculates connector origins for performance optimization.
        /// </summary>
        /// <returns>A sorted List<Element> starting with the base equipment.</returns>
        private void GetSortedElements()
        {
            // Initialize list of unsorted elements
            List<FamilyInstance> unsortedMembers = this.RvtElSys.Elements.OfType<FamilyInstance>().ToList();

            // If only one element and board, no sorting needed.
            if (unsortedMembers.Count == 1)
            {
                List<FamilyInstance> smallList = [this.RvtBoard];
                smallList.Add(unsortedMembers[0]);
                this.SortedCiruitElements = smallList;
                return;
            }

            // Pre-calculate connector origins for all elements including board
            var connectorOrigins = new Dictionary<Element, XYZ>();
            if (this.RvtBoard != null)
            {
                connectorOrigins[this.RvtBoard] = FindConnectorOrigin(this.RvtBoard);
            }
            foreach (var elem in unsortedMembers)
            {
                connectorOrigins[elem] = FindConnectorOrigin(elem);
            }

            /// Initialise SortedList. First element is Board
            List<FamilyInstance> sortedList = [this.RvtBoard];

            // Process unsorted elements to build sorted list by nearest neighbor
            var remaining = new HashSet<Element>(unsortedMembers);
            while (remaining.Count > 0)
            {
                FamilyInstance lastSorted = sortedList[sortedList.Count - 1];
                FamilyInstance nearest = null;
                double minDistance = double.MaxValue;

                // Find the nearest element to the last sorted element using pre-calculated origins
                foreach (FamilyInstance candidate in remaining)
                {
                    double dist = GetDistance(lastSorted, candidate, connectorOrigins);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        nearest = candidate;
                    }
                }

                if (nearest != null)
                {
                    sortedList.Add(nearest);
                    remaining.Remove(nearest);
                }
                else
                {
                    // If no nearest found (unlikely), break to avoid infinite loop
                    break;
                }
            }

            this.SortedCiruitElements = sortedList;
            return;
        }

        /// <summary>
        /// Sorts the circuit elements by nearest distance, starting with the base equipment as the first element.
        /// The second element is the one nearest to the provided firstPoint, and subsequent elements are sorted by nearest distance to the previous one.
        /// Pre-calculates connector origins for performance optimization.
        /// </summary>
        /// <param name="firstPoint">The reference point used to determine the first circuit element after the base equipment.</param>
        private void GetSortedElementsByFirstPoint(XYZ firstPoint)
        {
            // Initialize list of unsorted elements
            List<FamilyInstance> unsortedMembers = this.RvtElSys.Elements.OfType<FamilyInstance>().ToList();

            // Handle edge cases
            if (unsortedMembers.Count == 0)
            {
                this.SortedCiruitElements = new List<FamilyInstance> { this.RvtBoard };
                return;
            }

            if (unsortedMembers.Count == 1)
            {
                this.SortedCiruitElements = new List<FamilyInstance> { this.RvtBoard, unsortedMembers[0] };
                return;
            }

            // Pre-calculate connector origins for all elements including board
            var connectorOrigins = new Dictionary<Element, XYZ>();
            if (this.RvtBoard != null)
            {
                connectorOrigins[this.RvtBoard] = FindConnectorOrigin(this.RvtBoard);
            }
            foreach (var elem in unsortedMembers)
            {
                connectorOrigins[elem] = FindConnectorOrigin(elem);
            }

            // Initialize sorted list with board
            List<FamilyInstance> sortedList = new List<FamilyInstance> { this.RvtBoard };

            // Process unsorted elements
            var remaining = new HashSet<FamilyInstance>(unsortedMembers);

            // Find the first member after board: nearest to firstPoint
            FamilyInstance nearest = null;
            double minDistance = double.MaxValue;
            foreach (FamilyInstance candidate in remaining)
            {
                XYZ candidatePoint = connectorOrigins[candidate];
                if (candidatePoint == null) continue;
                double dist = firstPoint.DistanceTo(candidatePoint);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    nearest = candidate;
                }
            }

            if (nearest != null)
            {
                sortedList.Add(nearest);
                remaining.Remove(nearest);
            }

            // Now continue sorting the remaining by nearest to the last sorted
            while (remaining.Count > 0)
            {
                FamilyInstance lastSorted = sortedList[sortedList.Count - 1];
                nearest = null;
                minDistance = double.MaxValue;

                // Find the nearest element to the last sorted element
                foreach (FamilyInstance candidate in remaining)
                {
                    double dist = GetDistance(lastSorted, candidate, connectorOrigins);
                    if (dist < minDistance)
                    {
                        minDistance = dist;
                        nearest = candidate;
                    }
                }

                if (nearest != null)
                {
                    sortedList.Add(nearest);
                    remaining.Remove(nearest);
                }
                else
                {
                    // If no nearest found (unlikely), break to avoid infinite loop
                    break;
                }
            }

            this.SortedCiruitElements = sortedList;
        }

        /// <summary>
        /// Calculates the distance between two elements using pre-calculated connector origins.
        /// </summary>
        /// <param name="startInst">The starting element.</param>
        /// <param name="checkInst">The element to check distance to.</param>
        /// <param name="connectorOrigins">Dictionary of pre-calculated connector origins.</param>
        /// <returns>The distance between connector origins, or double.MaxValue if connectors are not found.</returns>
        private double GetDistance(Element startInst, Element checkInst, Dictionary<Element, XYZ> connectorOrigins)
        {
            XYZ startPoint = connectorOrigins.ContainsKey(startInst) ? connectorOrigins[startInst] : null;
            XYZ nextPoint = connectorOrigins.ContainsKey(checkInst) ? connectorOrigins[checkInst] : null;
            if (startPoint != null && nextPoint != null)
            {
                return startPoint.DistanceTo(nextPoint);
            }
            return double.MaxValue; // Return a large value if connectors aren't found
        }

        /// <summary>
        /// Finds the origin point of the relevant electrical connector for an element.
        /// </summary>
        /// <param name="inst">The element to find the connector for.</param>
        /// <returns>The XYZ origin of the connector, or null if not found.</returns>
        private XYZ FindConnectorOrigin(FamilyInstance inst)
        {

            // Handle Electrical Equipment separately
            if (inst.Category.Id == new ElementId(BuiltInCategory.OST_ElectricalEquipment))
            {
                foreach (Connector con in inst.MEPModel.ConnectorManager.Connectors)
                {
                    if (con.Domain == Domain.DomainElectrical)
                    {
                        return con.Origin;
                    }
                }
            }

            // Handle other elements
            ElementId circuitCategoryId = new ElementId(BuiltInCategory.OST_ElectricalCircuit);
            foreach (Connector connector in inst.MEPModel.ConnectorManager.Connectors)
            {
                if (connector.ConnectorType != ConnectorType.Logical)
                {
                    ConnectorSet refConnectors = connector.AllRefs;
                    if (refConnectors != null && refConnectors.Size > 0)
                    {
                        var owners = new List<ElementId>();
                        foreach (Connector refCon in refConnectors)
                        {
                            if (refCon.Owner.Category.Id == circuitCategoryId) // OST_ElectricalCircuit
                            {
                                owners.Add(refCon.Owner.Id);
                            }
                        }
                        if (owners.Contains(this.RvtElSys.Id))
                        {
                            return connector.Origin;
                        }
                    }
                }
            }
            return null;
        }
    }
}
