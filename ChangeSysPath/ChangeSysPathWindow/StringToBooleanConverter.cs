using System;
using System.Globalization;
using System.Windows.Data;

namespace ChangeSysPathWindow
{
    public class StringToBooleanConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string str)
            {
                return str == "1";
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b)
            {
                return b ? "1" : "0";
            }
            return "0";
        }
    }
}