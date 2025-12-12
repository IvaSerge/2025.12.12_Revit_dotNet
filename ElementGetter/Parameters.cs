using Autodesk.Revit.DB;

namespace ElementGetter
{
    public class Parameters
    {
        public static string GetParamVal(Element elem, string name)
        {
            if (elem == null || string.IsNullOrEmpty(name))
                throw new ArgumentException("Element or parameter name is invalid");

            Parameter param = elem.LookupParameter(name) ?? elem.get_Parameter(GetBip(name));

            if (param == null)
                throw new Exception($"No parameter found: {name}");

            switch (param.StorageType)
            {
                case StorageType.String:
                    return param.AsString();
                case StorageType.Integer:
                case StorageType.Double:
                    return param.AsDouble().ToString();
                case StorageType.ElementId:
                    return param.AsElementId().ToString();
                default:
                    throw new Exception($"Unsupported parameter type for: {name}");
            }
        }

        public static void SetParamVal(Element elem, string name, string pValue)
        {
            if (elem == null || string.IsNullOrEmpty(name))
                throw new ArgumentException("Element or parameter name is invalid");

            var elemStatus = WorksharingUtils.GetCheckoutStatus(elem.Document, elem.Id);
            if (elemStatus == CheckoutStatus.OwnedByOtherUser)
                return;

            Parameter param = elem.LookupParameter(name) ?? elem.get_Parameter(GetBip(name));

            if (param == null)
                throw new Exception($"No parameter found: {name}");


            switch (param.StorageType)
            {
                case StorageType.String:
                    param.Set(pValue);
                    break;
                case StorageType.Integer:
                    if (int.TryParse(pValue, out int intValue))
                        param.Set(intValue);
                    else
                        throw new Exception($"Value: {pValue} can't be set to Parameter: {name}");
                    break;
                case StorageType.Double:
                    if (double.TryParse(pValue, out double doubleValue))
                        param.Set(doubleValue);
                    else
                        throw new Exception($"Value: {pValue} can't be set to Parameter: {name}");
                    break;
                case StorageType.ElementId:
                    if (long.TryParse(pValue, out long idValue))
                        param.Set(new ElementId(idValue));
                    else
                        throw new Exception($"Value: {pValue} can't be set to Parameter: {name}");
                    break;
                default:
                    throw new Exception($"Unsupported parameter type for: {name}");
            }
        }

        public static BuiltInParameter GetBip(string paramName)
        {
            return (BuiltInParameter)Enum.Parse(typeof(BuiltInParameter), paramName);
        }

        public static double GetFtByMm(double mm)
        {
            return mm * 0.003280084;
        }

        public static double GetMmByFt(double ft)
        { 
            return ft * 304.8;
        }
    }
}