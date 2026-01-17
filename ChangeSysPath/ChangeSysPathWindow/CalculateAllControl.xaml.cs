using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChangeSysPathWindow
{
    public partial class CalculateAllControl : UserControl
    {
        public static readonly DependencyProperty IsRBEnabledProperty =
            DependencyProperty.Register("IsRBEnabled", typeof(bool), typeof(CalculateAllControl), new PropertyMetadata(false));

        public bool IsRBEnabled
        {
            get { return (bool)GetValue(IsRBEnabledProperty); }
            set { SetValue(IsRBEnabledProperty, value); }
        }

        public static readonly DependencyProperty GroupNameProperty =
            DependencyProperty.Register("GroupName", typeof(string), typeof(CalculateAllControl), new PropertyMetadata(string.Empty));

        public string GroupName
        {
            get { return (string)GetValue(GroupNameProperty); }
            set { SetValue(GroupNameProperty, value); }
        }

        public static readonly DependencyProperty SetTrayParamsProperty =
            DependencyProperty.Register("SetTrayParams", typeof(string), typeof(CalculateAllControl), new PropertyMetadata("0"));

        public string SetTrayParams
        {
            get { return (string)GetValue(SetTrayParamsProperty); }
            set { SetValue(SetTrayParamsProperty, value); }
        }

        public static readonly DependencyProperty CheckHealthProperty =
            DependencyProperty.Register("CheckHealth", typeof(string), typeof(CalculateAllControl), new PropertyMetadata("0", OnCheckHealthChanged));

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
            chkCheckHealth.Checked += ChkCheckHealth_CheckedChanged;
            chkCheckHealth.Unchecked += ChkCheckHealth_CheckedChanged;
            chkSetTrayParams.Checked += ChkSetTrayParams_CheckedChanged;
            chkSetTrayParams.Unchecked += ChkSetTrayParams_CheckedChanged;
        }

        private void Grid_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (EnableRadioButton.IsChecked != true)
            {
                EnableRadioButton.IsChecked = true;
            }
            e.Handled = false;
        }

        private static void OnCheckHealthChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = d as CalculateAllControl;
            if (control != null && e.NewValue.ToString() == "0")
            {
                control.SetTrayParams = "0";
                control.SetAllPath = "0";
            }
        }

        private void ChkCheckHealth_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (chkCheckHealth.IsChecked != true)
            {
                chkSetTrayParams.IsChecked = false;
                chkSetAllPaths.IsChecked = false;
            }
        }

        private void ChkSetTrayParams_CheckedChanged(object sender, RoutedEventArgs e)
        {
            if (chkSetTrayParams.IsChecked != true)
            {
                chkSetAllPaths.IsChecked = false;
            }
        }
    }
}
