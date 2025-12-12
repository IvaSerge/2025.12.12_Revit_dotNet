using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.UI.Selection;

namespace ElementGetter
{
    public class ObjectSelection
    {
        public static Element SelectSingleElement(UIDocument uidoc, Document doc)
        {
            TaskDialog.Show("Select Element", "Select element");

            try
            {
                Reference pickedRef = uidoc.Selection.PickObject(ObjectType.Element, "Element selection");
                return doc.GetElement(pickedRef);
            }
            catch (Autodesk.Revit.Exceptions.OperationCanceledException)
            {
                TaskDialog.Show("No Selection", "Nothing selected");
                return null;
            }
        }
    }
}