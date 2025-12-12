using System.Windows;
using System.Windows.Controls;

namespace Wpf_MainWindow
{
    public partial class CustomTextBox : UserControl
    {
        // Dependency property for InputText
        public static readonly DependencyProperty InputTextProperty =
            DependencyProperty.Register("InputText", typeof(string), typeof(CustomTextBox),
                new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

        // Dependency property for PlaceholderText
        public static readonly DependencyProperty TitleTextProperty =
            DependencyProperty.Register("ControlTitle", typeof(string), typeof(CustomTextBox),
                new PropertyMetadata(string.Empty));

        public string InputText
        {
            get { return (string)GetValue(InputTextProperty); }
            set { SetValue(InputTextProperty, value); }
        }

        public string ControlTitle
        {
            get { return (string)GetValue(TitleTextProperty); }
            set { SetValue(TitleTextProperty, value); }
        }

        public CustomTextBox()
        {
            InitializeComponent();
        }
    }
}