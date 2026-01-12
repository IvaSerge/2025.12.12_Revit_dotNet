using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using System;
using System.Collections.Generic;

namespace ChangeSysPath.TestLines
{
    internal class TestLine
    {
        public static void CreateLines(Document doc, XYZ[] points, TrayNetManager trayNetManager)
        {
            var linesListId = new List<ElementId>();
            // Check if the points array has at least 2 elements to form at least one line
            if (points == null || points.Length < 2)
            {
                TaskDialog.Show("Error", "Insufficient points to create lines. At least 2 points are required.");
                return;
            }

            // Start a transaction to modify the Revit model
            using (Transaction trans = new Transaction(doc, "Create 3D Lines"))
            {
                trans.Start();

                try
                {
                    // Loop through the points array, excluding the last element
                    for (int i = 0; i < points.Length - 1; i++)
                    {
                        XYZ startPoint = points[i];
                        XYZ endPoint = points[i + 1];

                        // Create a line between the start and end points
                        Line line = Line.CreateBound(startPoint, endPoint);

                        // Define a plane for the line
                        // Use the start point as the origin of the plane
                        // Compute a normal for the plane (we'll assume a default direction if the line is vertical)
                        XYZ direction = endPoint.Subtract(startPoint);
                        XYZ normal;

                        // Check if the line is vertical (parallel to Z-axis)
                        if (Math.Abs(direction.X) < 0.0001 && Math.Abs(direction.Y) < 0.0001)
                        {
                            // If vertical, use X-axis as a reference to define the plane
                            normal = XYZ.BasisX.CrossProduct(direction).Normalize();
                        }
                        else
                        {
                            // For non-vertical lines, use Z-axis as a reference to compute the normal
                            normal = direction.CrossProduct(XYZ.BasisZ).Normalize();
                            if (normal.IsZeroLength())
                            {
                                normal = direction.CrossProduct(XYZ.BasisX).Normalize();
                            }
                        }

                        // Create a plane using the start point and the computed normal
                        Plane plane = Plane.CreateByNormalAndOrigin(normal, startPoint);

                        // Create a sketch plane for the line
                        SketchPlane sketchPlane = SketchPlane.Create(doc, plane);

                        // Create a model curve using the line and the sketch plane
                        ModelCurve newLine = doc.Create.NewModelCurve(line, sketchPlane);
                        trayNetManager.LinesInModel.Add(newLine.Id);
                    }

                    trans.Commit();
                }
                catch (Exception ex)
                {
                    trans.RollBack();
                    TaskDialog.Show("Error", $"Failed to create lines: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Deletes a list of Revit elements by their ElementIds within a single transaction.
        /// </summary>
        /// <param name="doc">The active Revit Document.</param>
        /// <param name="listOfElementIds">A list of ElementIds of the elements to delete.</param>
        public static void DeleteRevitElementByIdList(Document doc, List<ElementId> listOfElementIds)
        {
            if (listOfElementIds == null || listOfElementIds.Count == 0)
            {
                return;
            }

            using (Transaction trans = new Transaction(doc, "Delete Elements"))
            {
                trans.Start();
                try
                {
                    foreach (ElementId elemId in listOfElementIds)
                    {
                        if (elemId != null && elemId != ElementId.InvalidElementId)
                        {
                            doc.Delete(elemId);
                        }
                    }
                    trans.Commit();
                }
                catch (Exception ex)
                {
                    trans.RollBack();
                    TaskDialog.Show("Error", $"Failed to delete elements: {ex.Message}");
                }
            }
        }
    }
}
