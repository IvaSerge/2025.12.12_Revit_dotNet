using Autodesk.Revit.DB; // Ensure this is included for XYZ
using System;
using System.Collections.Generic;
using System.Linq;

namespace ChangeSysPath.CalculationObjects
{
    internal class PathFinder
    {
        private const double MinDistanceThreshold = 0.0033; // Minimum distance for line creation
        private const double PointEqualityThreshold = 0.01; // Threshold for checking point equality
        private const double CollinearityTolerance = 0.01; // Tolerance for checking if a point is on the line

        /// <summary>
        /// Builds a unique path of points through a list of systems, where each system is a list of points or lines.
        /// Connections are created only between systems, not between elements within a system.
        /// </summary>
        /// <param name="systemsList">List of systems, where each system is a List<XYZ[]> (points or lines).</param>
        /// <returns>A unique array of XYZ points representing the path.</returns>
        public XYZ[] BuildPath(List<List<XYZ[]>> systemsList)
        {
            // Existing code for BuildPath...
            // (Omitted for brevity as it remains unchanged)
            // Initialize global list for lines (keep as List<XYZ[]> to preserve line structure)
            List<XYZ[]> globalLinesList = new List<XYZ[]>();
            // Initialize a HashSet for unique points and a List for maintaining order
            HashSet<XYZ> uniquePointsSet = new HashSet<XYZ>(new XYZEqualityComparer());
            List<XYZ> orderedPointsList = new List<XYZ>();

            // Process the first system (assumed to start with a starting point)
            List<XYZ[]> firstSystem = systemsList[0];
            // Do not add firstSystem[0] directly as it's a point; set initial checkPoint to this point
            XYZ checkPoint = firstSystem[0][0]; // Assuming first element is a point with one XYZ

            // Process subsequent systems (starting from index 1)
            for (int i = 1; i < systemsList.Count; i++)
            {
                int currentSystemIndex = systemsList.Count;
                var currentSystem = systemsList[i];
                var nextSystem = new List<XYZ[]>();
                if (i < currentSystemIndex - 1)
                {
                    nextSystem = systemsList[i + 1];
                }
                else { nextSystem = null; }

                // Create connection lines to the current system
                var connectionLines = CreateSystemsConnectionLine(checkPoint, currentSystem, nextSystem);
                if (connectionLines != null && connectionLines.Length > 0)
                {
                    foreach (var line in connectionLines)
                    {
                        globalLinesList.Add(line);
                    }
                    checkPoint = GetLastPointFromLines(globalLinesList);
                }

                // Add the remaining elements of the current system (starting from index 1, since index 0 may have been adjusted in connection)
                for (int j = 1; j < currentSystem.Count; j++)
                {
                    int lastElementIndex = currentSystem.Count - 1;
                    var element = currentSystem[j];
                    var newLines = ProcessElementInsideSystem(checkPoint, element);
                    if (newLines != null && newLines.Length > 0)
                    {
                        foreach (var line in newLines)
                        {
                            if (!globalLinesList.Any(existingLine => LineEndpointsMatch(existingLine, line)))
                            {
                                globalLinesList.Add(line);
                            }
                        }
                        checkPoint = GetLastPointFromLines(globalLinesList);
                    }
                }

                // Adjust last line of the system to be perpendicular to next element
                if (nextSystem != null && globalLinesList.Count > 0)
                {
                    XYZ[] lastLine = globalLinesList.Last();
                    XYZ[] adjustedLine = CheckSystemEndPoint(lastLine, nextSystem);
                    int lastIndex = globalLinesList.Count - 1;
                    globalLinesList[lastIndex] = adjustedLine;
                }
                // Update checkPoint to the last point of the last added line
                checkPoint = GetLastPointFromLines(globalLinesList);
            }

            // Final step: Collect all unique points in order from globalLinesList
            uniquePointsSet.Clear(); // Reset to rebuild with full order
            orderedPointsList.Clear();
            foreach (var line in globalLinesList)
            {
                foreach (var point in line)
                {
                    if (uniquePointsSet.Add(point))
                    {
                        orderedPointsList.Add(point);
                    }
                }
            }

            // Optimize the points list to remove[punctuation, ] remove collinear points
            List<XYZ> pointListSimplified = OptimizePoints(orderedPointsList);
            //List<XYZ> pointListSimplified = orderedPointsList;

            return pointListSimplified.ToArray();
        }

        /// <summary>
        /// Calculates the total length of a path defined by an array of XYZ points.
        /// Iterates through the points and sums the distances between consecutive points.
        /// </summary>
        /// <param name="pathToCheck">Array of XYZ points representing the path.</param>
        /// <returns>The total distance of the path. Returns 0 if the path is null or has less than 2 points.</returns>
        public double GetPathLengthByPointList(XYZ[] pathToCheck)
        {
            if (pathToCheck == null || pathToCheck.Length < 2)
            {
                return 0.0;
            }

            double distance = 0.0;
            for (int i = 0; i < pathToCheck.Length - 1; i++)
            {
                distance += pathToCheck[i].DistanceTo(pathToCheck[i + 1]);
            }
            return distance;
        }

        /// <summary>
        /// Optimizes a list of points by removing intermediate points that lie on the straight line between their neighbors.
        /// Repeats the process until no more points can be removed.
        /// </summary>
        /// <param name="points">List of XYZ points to optimize.</param>
        /// <returns>Optimized list of XYZ points.</returns>
        private static List<XYZ> OptimizePoints(List<XYZ> points)
        {
            // Existing code for OptimizePoints...
            // (Omitted for brevity as it remains unchanged)
            if (points == null || points.Count < 3)
            {
                return new List<XYZ>(points ?? new List<XYZ>());
            }

            List<XYZ> currentList = new List<XYZ>(points); // Start with a copy of the input list

            bool pointsRemoved;
            do
            {
                pointsRemoved = false;
                bool[] keepPoint = new bool[currentList.Count];
                for (int i = 0; i < currentList.Count; i++)
                {
                    keepPoint[i] = true; // Initially assume all points are kept
                }

                // Check points for collinearity in the current list
                for (int i = 0; i < currentList.Count - 2; i++)
                {
                    XYZ startPoint = currentList[i];
                    XYZ checkPoint = currentList[i + 1];
                    XYZ endPoint = currentList[i + 2];

                    // Create a Vector from start to end
                    Vector lineVector = new Vector(startPoint, endPoint);

                    // First check if start and end points are on the same Z
                    bool onSamePlane = startPoint.Z == endPoint.Z;
                    double angleTo = lineVector.Direction;

                    double targetAngle = Math.PI / 2; // 90 degrees in radians (1.5707963267948966)
                    double tolerance = 0.0001;
                    bool isAbove = Math.Abs(angleTo - targetAngle) < tolerance;

                    if (onSamePlane || isAbove)
                    {
                        // Project checkPoint onto the line segment
                        XYZ footPoint = lineVector.AltitudeFoot(checkPoint);

                        // Check if footPoint exists and if checkPoint is close to footPoint (on the line)
                        if (footPoint != null && checkPoint.DistanceTo(footPoint) < CollinearityTolerance)
                        {
                            // Middle point is on the line segment, mark it for removal
                            keepPoint[i + 1] = false;
                            pointsRemoved = true; // Flag that at least one point was marked for removal
                        }
                    }
                }

                // Build a new optimized list if any points were removed
                if (pointsRemoved)
                {
                    List<XYZ> optimizedList = new List<XYZ>();
                    for (int i = 0; i < currentList.Count; i++)
                    {
                        if (keepPoint[i])
                        {
                            optimizedList.Add(currentList[i]);
                        }
                    }
                    currentList = optimizedList; // Update currentList to the new optimized version for the next pass
                }
            } while (pointsRemoved && currentList.Count >= 3); // Repeat until no points are removed or list is too short

            return currentList;
        }

        // Rest of the existing methods...
        // (Omitted for brevity as they remain unchanged)

        /// <summary>
        /// Processes an element (point or line) inside a system to create valid connection lines from the current checkPoint.
        /// </summary>
        /// <param name="checkPoint">The current reference point to connect from.</param>
        /// <param name="element">The element to process (point or line).</param>
        /// <returns>Array of valid lines created from the element, or empty array if none.</returns>
        private XYZ[][] ProcessElementInsideSystem(XYZ checkPoint, XYZ[] element)
        {
            if (element == null || element.Length < 1 || checkPoint == null)
            {
                return new XYZ[0][];
            }

            List<XYZ[]> lines = new List<XYZ[]>();
            if (element.Length == 1)
            {
                // Element is a point: Create a line from checkPoint to this point with Z handling
                var segments = CreateLineByPoints(checkPoint, element[0]);
                if (segments != null)
                {
                    lines.AddRange(segments);
                }
            }
            else // element.Length > 1
            {
                // line points need to be sorted first.
                XYZ[] sortedLine = SortLineByStartPoint(checkPoint, element);

                // Element is a line: Create connection from checkPoint to first point, and the original line
                var connectionSegments = CreateLineByPoints(checkPoint, sortedLine[0]);
                XYZ updatedStartPoint = new XYZ();

                if (connectionSegments != null)
                {
                    updatedStartPoint = connectionSegments.Last()[1];
                    lines.AddRange(connectionSegments);
                    // during connection creation it is possible than next point will be changed from sortedLine[0]
                    // Main reason - Z changed or line is too short by Z axis
                    // That means, that next connection point need to be taken from connectionSegments list
                    // and that means that line need to be replaced by segments as well
                    updatedStartPoint = GetLastPointFromLines(connectionSegments.ToList());
                }
                else { updatedStartPoint = checkPoint; }
                ;

                var lineSegments = CreateLineByPoints(updatedStartPoint, sortedLine[1]);
                if (lineSegments != null)
                {
                    lines.AddRange(lineSegments);
                }
            }

            return lines.ToArray();
        }

        /// <summary>
        /// Gets the last point from the last line in a list of lines.
        /// </summary>
        private XYZ GetLastPointFromLines(List<XYZ[]> lines)
        {
            if (lines == null || lines.Count == 0)
            {
                return null;
            }
            var lastLine = lines.Last();
            return lastLine != null && lastLine.Length > 0 ? lastLine.Last() : null;
        }

        /// <summary>
        /// Gets the first point from the first line in a list of lines.
        /// </summary>
        private static XYZ GetFirstPointOfLines(List<XYZ[]> lines, XYZ lastSystemEndPoint)
        {
            if (lines == null || lines.Count == 0)
            {
                return null;
            }
            var firstLine = lines.First();
            // if it is a point
            if (firstLine.Length == 1)
            {
                return firstLine.First();
            }

            // if it is line with 2 points
            firstLine = SortLineByStartPoint(lastSystemEndPoint, firstLine);
            return firstLine.First();
        }

        /// <summary>
        /// Checks if two lines have matching endpoints (considering equality threshold).
        /// </summary>
        private bool LineEndpointsMatch(XYZ[] line1, XYZ[] line2)
        {
            if (line1.Length != line2.Length || line1.Length < 2)
            {
                return false;
            }
            var comparer = new XYZEqualityComparer();
            return comparer.Equals(line1[0], line2[0]) && comparer.Equals(line1[1], line2[1]) ||
                   comparer.Equals(line1[0], line2[1]) && comparer.Equals(line1[1], line2[0]);
        }

        /// <summary>
        /// Creates connection lines from a start point to the first element of a system.
        /// If the first element is a line, uses altitude foot projection to adjust it.
        /// </summary>
        /// <param name="startPoint">The starting point for the connection (last point of previous system).</param>
        /// <param name="currentSystem">The current system (List<XYZ[]>).</param>
        /// <returns>An array of connection lines, including any adjusted first line.</returns>
        private XYZ[][] CreateSystemsConnectionLine(XYZ startPoint, List<XYZ[]> currentSystem, List<XYZ[]> nextSystem)
        {
            if (currentSystem == null || currentSystem.Count == 0 || startPoint == null)
            {
                return new XYZ[0][];
            }

            XYZ[] firstElement = currentSystem[0];

            if (firstElement.Length == 1)
            {
                // Single point: Create connection segments to this point
                var segments = CreateLineByPoints(startPoint, firstElement[0]);
                return segments ?? new XYZ[0][];
            }
            else if (firstElement.Length > 1)
            {
                // Line: Compute foot point (altitude) from startPoint to the line
                Vector lineVector = new Vector(firstElement[0], firstElement[1]);
                XYZ footPoint = lineVector.AltitudeFoot(startPoint);

                // If footPoint is null (e.g., degenerate line), fall back to no adjustment
                // Sorting may be wrong based on start point. The sorting need to be done by next point of the system

                if (footPoint == null)
                {
                    var fallbackSortedLine = SortLineByStartPoint(startPoint, firstElement);
                    if (fallbackSortedLine != null)
                    {
                        return GetConnectionLines(startPoint, fallbackSortedLine[0], fallbackSortedLine[1]);
                    }
                    return new XYZ[0][];
                }

                // Getting end point of the connection. If it is not the only one element
                XYZ nextPoint = new XYZ();
                if (currentSystem.Count > 1)
                {
                    XYZ[] nextElement = currentSystem[1];
                    // if it is point
                    if (nextElement.Length == 1)
                    {
                        nextPoint = nextElement.First();
                    }
                    // it is line
                    nextPoint = SortLineByStartPoint(footPoint, nextElement)[0];
                }

                // There is only one element in the system - get point from next system then
                else
                {
                    nextPoint = GetFirstPointOfLines(nextSystem, footPoint);
                }

                // Sort points by proximity to startPoint
                XYZ[] sortedLine = SortLineByStartPoint(nextPoint, firstElement);

                // Create newLine by replacing the first point (closer one) with footPoint
                XYZ[] newLine = new XYZ[] { footPoint, sortedLine[0] };

                // Check if newLine is valid (points not too close)
                if (newLine[0].DistanceTo(newLine[1]) < MinDistanceThreshold)
                {
                    return new XYZ[0][];
                }

                // Create a new list for "sorting based on listOfPoints by principle" (interpreted as a list containing the adjusted line)
                List<XYZ[]> sortedLines = new List<XYZ[]> { newLine };

                // Replace the first line at index 0 with newLine (literal match to description; redundant here but included)
                sortedLines[0] = newLine;

                // For the first obtained ordered line, run GetConnectionLines
                if (sortedLines.Count > 0)
                {
                    XYZ[] firstOrderedLine = sortedLines[0];
                    return GetConnectionLines(startPoint, firstOrderedLine[0], firstOrderedLine[1]);
                }
            }

            return new XYZ[0][];
        }

        /// <summary>
        /// Creates line segments (as XYZ[][]) between two points, handling Z differences by creating intermediate segments.
        /// Incorporates logic from Python test_points to avoid diagonals and ensure proper risers.
        /// </summary>
        private XYZ[][] CreateLineByPoints(XYZ startPoint, XYZ endPoint)
        {
            if (startPoint == null || endPoint == null)
            {
                return null;
            }

            double distance = startPoint.DistanceTo(endPoint);

            // Parameters to check (from test_points)
            bool distanceIsOk = distance > 0.01;
            bool levelIsChanged = startPoint.Z != endPoint.Z;
            bool isAbove = Math.Abs(startPoint.X - endPoint.X) < PointEqualityThreshold &&
                           Math.Abs(startPoint.Y - endPoint.Y) < PointEqualityThreshold;

            // Situation 1: On the same level, distance OK
            if (distanceIsOk && !levelIsChanged)
            {
                return new XYZ[][] { new XYZ[] { startPoint, endPoint } };
            }

            // Situation 2: On the same level, distance wrong
            if (!distanceIsOk && !levelIsChanged)
            {
                return null;
            }

            // Situation 3: Directly above/below, distance OK
            if (levelIsChanged && isAbove && distanceIsOk)
            {
                return new XYZ[][] { new XYZ[] { startPoint, endPoint } };
            }

            // Situation 4: Directly above/below, distance wrong
            if (levelIsChanged && isAbove && !distanceIsOk)
            {
                return null;
            }

            // Situation 5: Diagonal, distance wrong
            if (levelIsChanged && !isAbove && !distanceIsOk)
            {
                return null;
            }

            // Situation 6: Diagonal, distance OK
            if (levelIsChanged && !isAbove && distanceIsOk)
            {
                XYZ newPoint = new XYZ(endPoint.X, endPoint.Y, startPoint.Z);
                double distStartToNew = startPoint.DistanceTo(newPoint);
                double distNewToEnd = newPoint.DistanceTo(endPoint);

                if (distStartToNew > 0.01 && distNewToEnd > 0.01)
                {
                    return new XYZ[][] { new XYZ[] { startPoint, newPoint }, new XYZ[] { newPoint, endPoint } };
                }
                else if (distStartToNew < 0.01 && distNewToEnd < 0.01)
                {
                    return null;
                }
                else if (distStartToNew > 0.01 && distNewToEnd < 0.01)
                {
                    return new XYZ[][] { new XYZ[] { startPoint, newPoint } };
                }
                else if (distStartToNew < 0.01 && distNewToEnd > 0.01)
                {
                    XYZ underPoint = new XYZ(startPoint.X, startPoint.Y, endPoint.Z);
                    return new XYZ[][] { new XYZ[] { startPoint, underPoint } };
                }
            }

            return null;
        }

        /// <summary>
        /// Sorts a line's points based on proximity to a start point.
        /// </summary>
        private static XYZ[] SortLineByStartPoint(XYZ startPoint, XYZ[] linePoints)
        {
            if (linePoints == null || linePoints.Length < 1 || startPoint == null)
            {
                return null;
            }

            // Sort the array of points based on distance to startPoint
            return linePoints.OrderBy(point => point.DistanceTo(startPoint)).ToArray();
        }

        /// <summary>
        /// Creates connection lines from a start point to a line's start and end points.
        /// </summary>
        private XYZ[][] GetConnectionLines(XYZ startPoint, XYZ lineStart, XYZ lineEnd)
        {
            List<XYZ[]> connectionLines = new List<XYZ[]>();
            var firstConnectionSegments = CreateLineByPoints(startPoint, lineStart);
            if (firstConnectionSegments != null && firstConnectionSegments.Length > 0)
            {
                connectionLines.AddRange(firstConnectionSegments);
            }

            // TODO: In script logic there is possible, that connection line may be too short and return null
            // Connection lines need to be checked here

            // if firstConnectionSegment is null (too short)
            // coordinates of LineStart and LineEnd need to be adjusted according with start point
            // The most critical - if LineEnd is almost above startPoint
            bool isVertical = startPoint.Z != lineEnd.Z;
            if (firstConnectionSegments == null && isVertical)
            {
                // return adjusted line with coordinates that exactly above start point
                var returnList = new List<XYZ[]>();
                XYZ[] newVerticalLine = new XYZ[] { startPoint, new XYZ(startPoint.X, startPoint.Y, lineEnd.Z) };
                returnList.Add(newVerticalLine);
                return returnList.ToArray();
            }


            // The line itself (already sorted/adjusted) - wrap in CreateLineByPoints for consistency (e.g., Z adjustments)
            var targetLineSegments = CreateLineByPoints(lineStart, lineEnd);
            if (targetLineSegments != null && targetLineSegments.Length > 0)
            {
                connectionLines.AddRange(targetLineSegments);
            }

            return connectionLines.ToArray();
        }

        /// <summary>
        /// Creates the last line of the system
        /// The last point in the last line must start a perpendicular from the point of the next system to this line
        /// </summary> 
        /// <param name="lastLine">The last line of the current system.</param>
        /// <param name="nextSystem">Next system (List<XYZ[]>).</param>
        /// <returns> Fixed line to replace lastLine.</returns>
        private XYZ[] CheckSystemEndPoint(XYZ[] lastLine, List<XYZ[]> nextSystem)
        {
            XYZ lastPoint = lastLine.Last();
            XYZ firstPointOfLines = GetFirstPointOfLines(nextSystem, lastPoint);

            // Line: Compute foot point (altitude) from firstPointOfLines to the lastLine
            Vector lineVector = new Vector(lastLine[0], lastLine[1]);
            XYZ footPoint = lineVector.AltitudeFoot(firstPointOfLines);

            if (footPoint != null)
            {
                return new XYZ[] { lastLine[0], footPoint };
            }

            return lastLine;
        }

        /// <summary>
        /// Custom equality comparer for XYZ points based on a distance threshold.
        /// </summary>
        private class XYZEqualityComparer : IEqualityComparer<XYZ>
        {
            private const double PointEqualityThreshold = 0.01;

            public bool Equals(XYZ x, XYZ y)
            {
                if (x == null || y == null) return false;
                return x.DistanceTo(y) < PointEqualityThreshold;
            }

            public int GetHashCode(XYZ obj)
            {
                if (obj == null) return 0;
                // Hash based on rounded coordinates for approximate grouping
                int xHash = (int)(obj.X / PointEqualityThreshold);
                int yHash = (int)(obj.Y / PointEqualityThreshold);
                int zHash = (int)(obj.Z / PointEqualityThreshold);
                return xHash.GetHashCode() ^ yHash.GetHashCode() ^ zHash.GetHashCode();
            }
        }
    }
}
