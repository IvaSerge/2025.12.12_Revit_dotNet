using Autodesk.Revit.DB; // Ensure this is included for XYZ

namespace ChangeSysPath.CalculationObjects
{
    internal class PathFinder
    {
        private const double MinDistanceThreshold = 0.0033; // Minimum distance for line creation
        private const double PointEqualityThreshold = 0.01; // Threshold for checking point equality

        /// <summary>
        /// Builds a unique path of points through a list of systems, where each system is a list of points or lines.
        /// Connections are created only between systems, not between elements within a system.
        /// </summary>
        /// <param name="systemsList">List of systems, where each system is a List<XYZ[]> (points or lines).</param>
        /// <returns>A unique array of XYZ points representing the path.</returns>
        public XYZ[] BuildPath(List<List<XYZ[]>> systemsList)
        {

            // Initialize global list for lines (keep as List<XYZ[]> to preserve line structure)
            List<XYZ[]> globalLinesList = new List<XYZ[]>();
            // Initialize a HashSet for unique points and a List for maintaining order
            HashSet<XYZ> uniquePointsSet = new HashSet<XYZ>(new XYZEqualityComparer());
            List<XYZ> orderedPointsList = new List<XYZ>();

            // Process the first system (assumed to start with a starting point)
            List<XYZ[]> firstSystem = systemsList[0];
            if (firstSystem == null || firstSystem.Count == 0 || firstSystem[0] == null || firstSystem[0].Length == 0)
            {
                return new XYZ[0]; // Invalid first system
            }

            // Add lines from the first system
            foreach (var element in firstSystem)
            {
                if (element != null && element.Length >= 1 && element.Length <= 2)
                {
                    globalLinesList.Add(element);
                }
            }

            // Set initial checkPoint to the last point of the last line in the first system
            XYZ checkPoint = GetLastPointFromLines(globalLinesList);

            // Add initial points to orderedPointsList (will be deduped later)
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

            // Process subsequent systems (starting from index 1)
            for (int i = 1; i < systemsList.Count; i++)
            {
                var currentSystem = systemsList[i];
                if (currentSystem == null || currentSystem.Count == 0)
                {
                    continue; // Skip empty systems
                }

                // Create connection lines to the current system
                var connectionLines = CreateSystemsConnectionLine(checkPoint, currentSystem);
                if (connectionLines != null && connectionLines.Length > 0)
                {
                    foreach (var line in connectionLines)
                    {
                        // Avoid adding duplicate lines by checking endpoints against existing lines
                        if (!globalLinesList.Any(existingLine => LineEndpointsMatch(existingLine, line)))
                        {
                            globalLinesList.Add(line);
                        }
                    }
                }

                // Add the remaining elements of the current system (starting from index 1, since index 0 may have been adjusted in connection)
                for (int j = 1; j < currentSystem.Count; j++)
                {
                    var element = currentSystem[j];
                    if (element != null && element.Length >= 1 && element.Length <= 2 &&
                        !globalLinesList.Any(existingLine => LineEndpointsMatch(existingLine, element)))
                    {
                        globalLinesList.Add(element);
                    }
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

            return orderedPointsList.ToArray();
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
        private XYZ[][] CreateSystemsConnectionLine(XYZ startPoint, List<XYZ[]> currentSystem)
        {
            if (currentSystem == null || currentSystem.Count == 0 || startPoint == null)
            {
                return new XYZ[0][];
            }

            XYZ[] firstElement = currentSystem[0];
            if (firstElement == null || firstElement.Length == 0)
            {
                return new XYZ[0][];
            }

            if (firstElement.Length == 1)
            {
                // Single point: Create connection segments to this point
                var segments = CreateLineByPoints(startPoint, firstElement[0]);
                return segments ?? new XYZ[0][];
            }
            else if (firstElement.Length == 2)
            {
                // Line: Compute foot point (altitude) from startPoint to the line
                Vector lineVector = new Vector(firstElement[0], firstElement[1]);
                XYZ footPoint = lineVector.AltitudeFoot(startPoint);

                // If footPoint is null (e.g., degenerate line), fall back to no adjustment
                if (footPoint == null)
                {
                    var fallbackSortedLine = SortLineByStartPoint(startPoint, firstElement);
                    if (fallbackSortedLine != null)
                    {
                        return GetConnectionLines(startPoint, fallbackSortedLine[0], fallbackSortedLine[1]);
                    }
                    return new XYZ[0][];
                }

                // Sort points by proximity to startPoint
                XYZ[] sortedLine = SortLineByStartPoint(startPoint, firstElement);

                // Create newLine by replacing the first point (closer one) with footPoint
                XYZ[] newLine = new XYZ[] { footPoint, sortedLine[1] };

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
        /// </summary>
        private XYZ[][] CreateLineByPoints(XYZ startPoint, XYZ endPoint)
        {
            if (startPoint == null || endPoint == null)
            {
                return null;
            }

            // Check if points are too close
            if (startPoint.DistanceTo(endPoint) < MinDistanceThreshold)
            {
                return null; // Points are too close, no line created
            }

            // Check Z-coordinate for plane differences
            if (Math.Abs(startPoint.Z - endPoint.Z) < MinDistanceThreshold)
            {
                // Points in the same plane
                return new XYZ[][] { new XYZ[] { startPoint, endPoint } };
            }
            else if (Math.Abs(startPoint.X - endPoint.X) < MinDistanceThreshold &&
                     Math.Abs(startPoint.Y - endPoint.Y) < MinDistanceThreshold)
            {
                // Points are directly above/below each other
                return new XYZ[][] { new XYZ[] { startPoint, endPoint } };
            }
            else
            {
                // Points in different planes, create intermediate point(s)
                List<XYZ[]> segments = new List<XYZ[]>();
                if (Math.Abs(startPoint.Z - endPoint.Z) >= MinDistanceThreshold)
                {
                    // Significant Z difference: create intermediate point at start X,Y but end Z
                    XYZ intermediatePoint = new XYZ(startPoint.X, startPoint.Y, endPoint.Z);
                    XYZ[] firstLine = new XYZ[] { startPoint, intermediatePoint };
                    XYZ[] secondLine = new XYZ[] { intermediatePoint, endPoint };

                    if (startPoint.DistanceTo(intermediatePoint) >= MinDistanceThreshold)
                    {
                        segments.Add(firstLine);
                    }
                    if (intermediatePoint.DistanceTo(endPoint) >= MinDistanceThreshold)
                    {
                        segments.Add(secondLine);
                    }
                }
                else
                {
                    // Minor Z difference: adjust to same Z plane
                    XYZ adjustedEnd = new XYZ(endPoint.X, endPoint.Y, startPoint.Z);
                    if (startPoint.DistanceTo(adjustedEnd) >= MinDistanceThreshold)
                    {
                        segments.Add(new XYZ[] { startPoint, adjustedEnd });
                    }
                }

                return segments.Any() ? segments.ToArray() : null;
            }
        }

        /// <summary>
        /// Sorts a line's points based on proximity to a start point.
        /// </summary>
        private XYZ[] SortLineByStartPoint(XYZ startPoint, XYZ[] linePoints)
        {
            if (linePoints == null || linePoints.Length != 2 || startPoint == null)
            {
                return null;
            }

            if (linePoints[0].DistanceTo(startPoint) < linePoints[1].DistanceTo(startPoint))
            {
                return new XYZ[] { linePoints[0], linePoints[1] };
            }
            else
            {
                return new XYZ[] { linePoints[1], linePoints[0] };
            }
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

            // The line itself (already sorted/adjusted) - wrap in CreateLineByPoints for consistency (e.g., Z adjustments)
            var targetLineSegments = CreateLineByPoints(lineStart, lineEnd);
            if (targetLineSegments != null && targetLineSegments.Length > 0)
            {
                connectionLines.AddRange(targetLineSegments);
            }

            return connectionLines.ToArray();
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