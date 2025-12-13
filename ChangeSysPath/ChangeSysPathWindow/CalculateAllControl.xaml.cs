using System.Windows;
using System.Windows.Controls;

namespace ChangeSysPathWindow
{
    /// <summary>
    /// Interaction logic for CalculateAllControl.xaml
    /// </summary>
    public partial class CalculateAllControl : UserControl
    {

        // Dependency Property for RadioButton IsChecked (IsEnabled)
        public static readonly DependencyProperty IsRBEnabledProperty =
            DependencyProperty.Register("IsRBEnabled", typeof(bool), typeof(CalculateAllControl), new PropertyMetadata(false));

        public bool IsRBEnabled
        {
            get { return (bool)GetValue(IsRBEnabledProperty); }
            set { SetValue(IsRBEnabledProperty, value); }
        }

        // Dependency Property for GroupName of RadioButton
        public static readonly DependencyProperty GroupNameProperty =
            DependencyProperty.Register("GroupName", typeof(string), typeof(CalculateAllControl), new PropertyMetadata(string.Empty));

        public string GroupName
        {
            get { return (string)GetValue(GroupNameProperty); }
            set { SetValue(GroupNameProperty, value); }
        }

        // Dependency Properties for Checkboxes
        public static readonly DependencyProperty SetTrayParamsProperty =
            DependencyProperty.Register("SetTrayParams", typeof(bool), typeof(CalculateAllControl), new PropertyMetadata(false));

        public bool SetTrayParams
        {
            get { return (bool)GetValue(SetTrayParamsProperty); }
            set { SetValue(SetTrayParamsProperty, value); }
        }

        public static readonly DependencyProperty CheckHealthProperty =
            DependencyProperty.Register("CheckHealth", typeof(bool), typeof(CalculateAllControl), new PropertyMetadata(false));

        public bool CheckHealth
        {
            get { return (bool)GetValue(CheckHealthProperty); }
            set { SetValue(CheckHealthProperty, value); }
        }

        public static readonly DependencyProperty SetAllPathsProperty =
            DependencyProperty.Register("SetAllPaths", typeof(bool), typeof(CalculateAllControl), new PropertyMetadata(false));

        public bool SetAllPaths
        {
            get { return (bool)GetValue(SetAllPathsProperty); }
            set { SetValue(SetAllPathsProperty, value); }
        }
        public CalculateAllControl()
        {
            InitializeComponent();
        }
    }
}
