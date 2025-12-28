using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Autodesk.Revit.DB; // Ensure this is included for XYZ

namespace ChangeSysPath.CalculationObjects
{
    internal class PathFinder
    {
        private const double MinDistanceThreshold = 0.0033; // Minimum distance for line creation
        private const double PointEqualityThreshold = 0.01; // Threshold for checking point equality

        /// <summary>
        /// Builds a unique path of points through a list of systems (points or lines).
        /// </summary>
        /// <param name="systemsList">List of XYZ arrays representing systems (1 point for a point, 2 points for a line).</param>
        /// <returns>A unique array of XYZ points representing the path.</returns>
        public XYZ[] BuildPath(List<XYZ[]> systemsList)
        {
            if (systemsList == null || systemsList.Count == 0 || !systemsList.Any(sys => sys != null && sys.Length > 0))
            {
                return new XYZ[0]; // Return empty array if input is invalid or empty
            }

            // Initialize global list for lines (keep as List<XYZ[]> to preserve line structure)
            List<XYZ[]> globalLinesList = new List<XYZ[]>();
            // Initialize a HashSet for unique points and a List for maintaining order
            HashSet<XYZ> uniquePointsSet = new HashSet<XYZ>(new XYZEqualityComparer());
            List<XYZ> orderedPointsList = new List<XYZ>();

            XYZ checkPoint = systemsList[0][0]; // Starting point from the first system (assumed to be a single point)
            uniquePointsSet.Add(checkPoint);
            orderedPointsList.Add(checkPoint);

            // Step 3: Iterate through systems to build lines
            for (int i = 0; i < systemsList.Count; i++)
            {
                var currentSystem = systemsList[i];

                // Skip if system is null or empty
                if (currentSystem == null || currentSystem.Length == 0)
                {
                    continue;
                }

                // Step 3.1: If it's the starting point (first system), skip line creation
                if (i == 0 && currentSystem.Length == 1)
                {
                    continue; // Starting point only, no line to create
                }

                // Step 3.2: For subsequent systems or non-starting contexts
                // Step 3.2.1 & 3.2.2: Create and add a connecting line from checkPoint to the first point of current system
                var connectionLines = CreateConnectionLineByFirstPointAndArray(checkPoint, currentSystem);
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
                    // Step 3.2.3: Update checkPoint to the last point of the last added line
                    checkPoint = globalLinesList.Last()[globalLinesList.Last().Length - 1];
                }

                // Step 3.2.4: Handle additional elements in the system
                if (currentSystem.Length == 2) // If it's a line
                {
                    var sortedLine = SortLineByStartPoint(checkPoint, currentSystem);
                    if (sortedLine != null && sortedLine.Length == 2 &&
                        !globalLinesList.Any(existingLine => LineEndpointsMatch(existingLine, sortedLine)))
                    {
                        globalLinesList.Add(sortedLine);
                        checkPoint = sortedLine[1]; // Update checkPoint to the end of the line
                    }
                }
                else if (currentSystem.Length == 1) // If it's a point
                {
                    var newLines = CreateLineByPoints(checkPoint, currentSystem[0]);
                    if (newLines != null && newLines.Length > 0)
                    {
                        foreach (var line in newLines)
                        {
                            if (!globalLinesList.Any(existingLine => LineEndpointsMatch(existingLine, line)))
                            {
                                globalLinesList.Add(line);
                            }
                        }
                        checkPoint = globalLinesList.Last()[globalLinesList.Last().Length - 1];
                    }
                }
            }

            // Step 4: Convert globalLinesList to a unique ordered list of points
            foreach (var line in globalLinesList)
            {
                foreach (var point in line)
                {
                    if (uniquePointsSet.Add(point)) // Add returns true if the point was not already in the set
                    {
                        orderedPointsList.Add(point);
                    }
                }
            }

            return orderedPointsList.ToArray();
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
        /// Creates a connection line from a start point to the first point of a system array.
        /// </summary>
        private XYZ[][] CreateConnectionLineByFirstPointAndArray(XYZ startPoint, XYZ[] systemArray)
        {
            if (systemArray == null || systemArray.Length == 0)
            {
                return new XYZ[0][];
            }

            if (systemArray.Length == 1)
            {
                // Single point: Create a line from startPoint to this point
                var lines = CreateLineByPoints(startPoint, systemArray[0]);
                return lines ?? new XYZ[0][];
            }
            else if (systemArray.Length == 2)
            {
                // Line: Compute foot point (altitude) from startPoint to the line
                Vector lineVector = new Vector(systemArray[0], systemArray[1]);
                XYZ footPoint = lineVector.AltitudeFoot(startPoint);

                // If footPoint is null (e.g., degenerate line), fall back to no adjustment
                if (footPoint == null)
                {
                    var fallbackSortedLine = SortLineByStartPoint(startPoint, systemArray);
                    if (fallbackSortedLine != null)
                    {
                        return GetConnectionLines(startPoint, fallbackSortedLine[0], fallbackSortedLine[1]);
                    }
                    return new XYZ[0][];
                }

                // Sort points by proximity to startPoint
                XYZ[] sortedLine = SortLineByStartPoint(startPoint, systemArray);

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

                // "Run the method to build ordered lines by the line" – Interpreted as using sortedLines as the ordered lines
                // (if there's a specific method for this, provide details for adjustment)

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
