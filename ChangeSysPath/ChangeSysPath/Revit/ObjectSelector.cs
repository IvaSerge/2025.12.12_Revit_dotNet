using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChangeSysPath.Revit
{
    internal class ObjectSelector
    {
        /// <summary>
        /// Performs selection of a single element in Revit and returns the ElementId as a string if successful.
        /// </summary>
        /// <param name="uidoc">The UIDocument for accessing the Revit selection interface.</param>
        /// <returns>
        /// String containing the ElementId if selection is successful; otherwise, a failure message.
        /// </returns>
        public static string SelectSingleObject(UIDocument uidoc)
        {
            try
            {
                // Clear any existing selection to avoid confusion
                uidoc.Selection.SetElementIds(new List<ElementId>());

                // Prompt user to select a single element
                Reference selectedRef = uidoc.Selection.PickObject(
                    ObjectType.Element,
                    "Element selection");

                // Check if selection was successful (not null)
                if (selectedRef != null)
                {
                    // Get the ElementId from the selected reference
                    string elementIdStr = selectedRef.ElementId.ToString();
                    return elementIdStr;
                }
                else
                {
                    // Return failure message if no object was selected
                    return "Selection Failed";
                }
            }
            catch (Exception)
            {
                // Catch any interruption or error during selection (e.g., user cancels)
                return "Selection Failed";
            }
        }
    }
}