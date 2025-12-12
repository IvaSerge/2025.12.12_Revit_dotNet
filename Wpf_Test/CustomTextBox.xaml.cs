using System.Windows;
using System.Windows.Controls;

namespace Wpf_MainWindow
{
    public partial class CustomTextBox : System.Windows.Controls.UserControl
    {
        // Dependency property for InputText
        public static readonly DependencyProperty InputTextProperty =
            DependencyProperty.Register("InputText", typeof(string), typeof(CustomTextBox),
                new PropertyMetadata(string.Empty));

        // Dependency property for PlaceholderText
        public static readonly DependencyProperty PlaceholderTextProperty =
            DependencyProperty.Register("PlaceholderText", typeof(string), typeof(CustomTextBox),
                new PropertyMetadata(string.Empty));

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

        public CustomTextBox()
        {
            InitializeComponent();
            DataContext = this;
        }
    }
}