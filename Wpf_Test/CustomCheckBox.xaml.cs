using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;  // For MouseButtonEventArgs

namespace Wpf_MainWindow
{
    public partial class CustomCheckBox : System.Windows.Controls.UserControl
    {
        // Dependency property for InputText (used for TextBlock display)
        public static readonly DependencyProperty InputTextProperty =
            DependencyProperty.Register("InputText", typeof(string), typeof(CustomCheckBox),
                new PropertyMetadata(string.Empty));

        // Dependency property for PlaceholderText
        public static readonly DependencyProperty PlaceholderTextProperty =
            DependencyProperty.Register("PlaceholderText", typeof(string), typeof(CustomCheckBox),
                new PropertyMetadata(string.Empty));

        // Dependency property for CheckBox IsChecked
        public static readonly DependencyProperty IsCheckedProperty =
            DependencyProperty.Register("IsChecked", typeof(bool), typeof(CustomCheckBox),
                new PropertyMetadata(false));

        public string InputText
        {
            get { return (string)GetValue(InputTextProperty); }
            set { SetValue(InputTextProperty, value); }
        }

        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        public bool IsChecked
        {
            get { return (bool)GetValue(IsCheckedProperty); }
            set { SetValue(IsCheckedProperty, value); }
        }

        public CustomCheckBox()
        {
            InitializeComponent();
            DataContext = this;
        }

        // Event handler to toggle IsChecked when clicking on the InputText TextBlock
        private void InputTextBlock_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            // Toggle the checkbox state
            IsChecked = !IsChecked;

            // Mark the event as handled to prevent bubbling (optional, depending on your needs)
            e.Handled = true;
        }
    }
}