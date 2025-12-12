namespace Wpf_MainWindow
{
    public class WindowSettings
    {
        public string SequenceNumber { get; set; }
        public string DrawingNumber { get; set; }
        public string SelectedFolder { get; set; }
        public string PrinterName { get; set; }
        public bool SeqNumberIsEnable { get; set; }
        public string ExportDWGStatus { get; set; }

        // Default constructor for JSON deserialization
        public WindowSettings()
        {
        }

        // Constructor to initialize with values
        public WindowSettings(string seqNumber, string drawingNumber, string selectedFolder, string printerName, string exportDWGStatus)
        {
            SequenceNumber = seqNumber;
            DrawingNumber = drawingNumber;
            SelectedFolder = selectedFolder;
            PrinterName = printerName;
            ExportDWGStatus = exportDWGStatus;
        }
    }
}