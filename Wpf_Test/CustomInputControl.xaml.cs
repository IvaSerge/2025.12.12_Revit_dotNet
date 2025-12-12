using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Wpf_MainWindow
{
    public partial class CustomInputControl : System.Windows.Controls.UserControl, INotifyPropertyChanged
    {
        // Existing dependency properties
        public static readonly DependencyProperty IsEnabledProperty =
            DependencyProperty.Register("IsEnabled", typeof(bool), typeof(CustomInputControl),
                new PropertyMetadata(false, OnIsEnabledChanged));
        public static readonly DependencyProperty InputTextProperty =
            DependencyProperty.Register("InputText", typeof(string), typeof(CustomInputControl), new PropertyMetadata(string.Empty));
        public static readonly DependencyProperty PlaceholderTextProperty =
            DependencyProperty.Register("PlaceholderText", typeof(string), typeof(CustomInputControl), new PropertyMetadata("Enter text..."));
        public static readonly DependencyProperty GroupNameProperty =
            DependencyProperty.Register("GroupName", typeof(string), typeof(CustomInputControl), new PropertyMetadata(string.Empty));

        // Properties
        public bool IsEnabled
        {
            get { return (bool)GetValue(IsEnabledProperty); }
            set { SetValue(IsEnabledProperty, value); OnPropertyChanged(nameof(IsEnabled)); }
        }

        public string InputText
        {
            get { return (string)GetValue(InputTextProperty); }
            set { SetValue(InputTextProperty, value); OnPropertyChanged(nameof(InputText)); }
        }

        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); OnPropertyChanged(nameof(PlaceholderText)); }
        }

        public string GroupName
        {
            get { return (string)GetValue(GroupNameProperty); }
            set { SetValue(GroupNameProperty, value); OnPropertyChanged(nameof(GroupName)); }
        }

        public CustomInputControl()
        {
            InitializeComponent();
            DataContext = this;
            // Ensure initial state is applied
            if (IsEnabled)
            {
                OnIsEnabledChanged(this, new DependencyPropertyChangedEventArgs(IsEnabledProperty, false, true));
            }
        }

        // Callback for when IsEnabled changes
        private static void OnIsEnabledChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is CustomInputControl control && (bool)e.NewValue)
            {
                // Focus the TextBox and move cursor to the end when IsEnabled becomes true
                control.Dispatcher.BeginInvoke(new System.Action(() =>
                {
                    control.InputTextBox.Focus();
                    control.InputTextBox.SelectionStart = control.InputTextBox.Text.Length;
                }), System.Windows.Threading.DispatcherPriority.Loaded);
            }
        }

        // Event handler for UserControl click
        private void UserControl_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!IsEnabled)
            {
                IsEnabled = true;
                // No need to focus here; OnIsEnabledChanged handles it
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}