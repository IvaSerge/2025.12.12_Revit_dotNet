using System;
using Autodesk.Revit.DB;

namespace ChangeSysPath.CalculationObjects
{
    internal class Vector
    {
        private const double Epsilon = 0.0001; // Small threshold for floating-point comparisons and degenerate checks

        public XYZ Start { get; }
        public XYZ End { get; }
        public XYZ Coord { get; } // The vector (End - Start)
        public double Direction { get; } // Angle to BasisX in radians

        /// <summary>
        /// Initializes a Vector from start and end XYZ points.
        /// </summary>
        /// <param name="start">Starting XYZ point.</param>
        /// <param name="end">Ending XYZ point.</param>
        public Vector(XYZ start, XYZ end)
        {
            if (start == null || end == null)
            {
                throw new ArgumentNullException("Start and end points cannot be null.");
            }

            Start = start;
            End = end;
            Coord = new XYZ(end.X - start.X, end.Y - start.Y, end.Z - start.Z);

            XYZ basis = XYZ.BasisX;
            Direction = basis.AngleTo(Coord); // Angle in radians
        }

        /// <summary>
        /// Finds the foot of the perpendicular (point X) from the given point to the line segment defined by Start (A) and End (B).
        /// Returns null if the line is degenerate (zero length) or if no valid foot can be computed.
        /// </summary>
        /// <param name="point">The point (C) to project onto the line segment AB.</param>
        /// <returns>The foot point X on AB, or null for invalid cases.</returns>
        public XYZ AltitudeFoot(XYZ point)
        {
            if (point == null)
            {
                return null;
            }

            XYZ ab = Coord; // Vector AB
            double abLengthSquared = ab.DotProduct(ab);

            // Degenerate line check: if AB is nearly zero length, no valid foot
            if (abLengthSquared < Epsilon * Epsilon)
            {
                return null;
            }

            // Special case: Vertical line (parallel to Z-axis)
            XYZ basisZ = XYZ.BasisZ;
            double angleToZ = Math.Abs(basisZ.AngleTo(ab)); // In radians
            if (Math.Abs(angleToZ) < Epsilon || Math.Abs(angleToZ - Math.PI) < Epsilon)
            {
                return new XYZ(Start.X, Start.Y, point.Z);
            }

            // Vector AC = point - Start
            XYZ ac = new XYZ(point.X - Start.X, point.Y - Start.Y, point.Z - Start.Z);

            // Projection parameter t = dot(AC, AB) / dot(AB, AB)
            double t = ac.DotProduct(ab) / abLengthSquared;

            // Clamp t to [0, 1] to stay within the segment
            //t = Math.Max(0, Math.Min(1, t));

            // Compute foot X = Start + t * AB
            XYZ foot = new XYZ(
                Start.X + t * ab.X,
                Start.Y + t * ab.Y,
                Start.Z + t * ab.Z
            );

            return foot;
        }
    }
}