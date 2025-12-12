using System.Windows;

namespace Wpf_MainWindow
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        // Public properties to access field values
        public string SequenceNumber => SeqNumberControl.InputText;
        public string DrawingNumber => DrawingNumberControl.InputText;
        public string SelectedFolder => FolderPicker.FolderPath;
        public bool SeqNumberIsEnable => SeqNumberControl.IsEnabled;

        public string ExportDWGStatus
        {
            get => ExportDWG.IsChecked ? "1" : "0";  // Returns current status as string for saving
            set
            {
                // Apply logic: "1" => true, "0" => false, anything else => true
                if (value == "1")
                {
                    ExportDWG.IsChecked = true;
                }
                else if (value == "0")
                {
                    ExportDWG.IsChecked = false;
                }
                else
                {
                    ExportDWG.IsChecked = true;  // Default to true if invalid
                }
            }
        }


        // Method to set field values from loaded settings
        public void SetFieldValues(WindowSettings settings)
        {
            if (settings == null) return;
            SeqNumberControl.InputText = settings.SequenceNumber ?? "";
            DrawingNumberControl.InputText = settings.DrawingNumber ?? "";
            FolderPicker.FolderPath = settings.SelectedFolder ?? "";
            ExportDWG.IsChecked = true;

            // Set the string status (assumes settings has ExportDWGStatus as string; defaults to "1")
            ExportDWGStatus = settings.ExportDWGStatus ?? "1";
        }

        private void PrintButton_Click(object sender, RoutedEventArgs e)
        {
            // Handle the print logic here (you can override this later in the Revit project)
            DialogResult = true; // Indicate the user clicked "Print"
            Close();
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false; // Indicate the user clicked "Cancel"
            Close();
        }
    }
}