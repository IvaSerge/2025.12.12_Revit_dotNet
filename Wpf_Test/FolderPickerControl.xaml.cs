using System.Windows;
using System.Windows.Controls;
using System.Windows.Forms; // For FolderBrowserDialog

namespace Wpf_MainWindow
{
    public partial class FolderPickerControl : System.Windows.Controls.UserControl
    {
        // Dependency property for FolderPath
        public static readonly DependencyProperty FolderPathProperty =
            DependencyProperty.Register("FolderPath", typeof(string), typeof(FolderPickerControl),
                new PropertyMetadata(string.Empty));

        public string FolderPath
        {
            get { return (string)GetValue(FolderPathProperty); }
            set { SetValue(FolderPathProperty, value); }
        }

        public FolderPickerControl()
        {
            InitializeComponent();
            DataContext = this;
        }

        private void BrowseButton_Click(object sender, RoutedEventArgs e)
        {
            using (var dialog = new FolderBrowserDialog())
            {
                DialogResult result = dialog.ShowDialog();
                if (result == DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
                {
                    FolderPath = dialog.SelectedPath;
                }
            }
        }
    }
}