using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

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
            DependencyProperty.Register("SetTrayParams", typeof(string), typeof(CalculateAllControl), new PropertyMetadata("0"));

        public string SetTrayParams
        {
            get { return (string)GetValue(SetTrayParamsProperty); }
            set { SetValue(SetTrayParamsProperty, value); }
        }

        public static readonly DependencyProperty CheckHealthProperty =
            DependencyProperty.Register("CheckHealth", typeof(string), typeof(CalculateAllControl), new PropertyMetadata("0"));

        public string CheckHealth
        {
            get { return (string)GetValue(CheckHealthProperty); }
            set { SetValue(CheckHealthProperty, value); }
        }

        public static readonly DependencyProperty SetAllPathsProperty =
            DependencyProperty.Register("SetAllPath", typeof(string), typeof(CalculateAllControl), new PropertyMetadata("0"));

        public string SetAllPath
        {
            get { return (string)GetValue(SetAllPathsProperty); }
            set { SetValue(SetAllPathsProperty, value); }
        }

        public CalculateAllControl()
        {
            InitializeComponent();
        }

        private void Grid_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Activate the RadioButton if it's not already checked
            if (EnableRadioButton.IsChecked != true)
            {
                EnableRadioButton.IsChecked = true;
            }
            // Let the event propagate (e.g., for CheckBox clicks)
            e.Handled = false;
        }
    }
}