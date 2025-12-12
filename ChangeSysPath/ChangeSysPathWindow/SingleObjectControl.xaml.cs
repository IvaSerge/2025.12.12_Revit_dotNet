
using System.Windows;
using System.Windows.Controls;

namespace ChangeSysPathWindow
{
    /// <summary>
    /// Interaction logic for SingleObjectControl.xaml
    /// </summary>
    public partial class SingleObjectControl : UserControl
    {
        // Dependency property for PlaceholderText
        public static readonly DependencyProperty TitleTextProperty =
            DependencyProperty.Register("ControlTitle", typeof(string), typeof(SingleObjectControl),
                new PropertyMetadata(string.Empty));

        public string ControlTitle
        {
            get { return (string)GetValue(TitleTextProperty); }
            set { SetValue(TitleTextProperty, value); }
        }

        public SingleObjectControl()
        {
            InitializeComponent(); // Corrected from IniializeComponent
        }
    }
}
