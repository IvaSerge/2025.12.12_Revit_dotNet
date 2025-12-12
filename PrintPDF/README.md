# PrintPDF and DWG Export Script

## Table of Contents
- [About the Script](#about-the-script)
- [Printer Settings](#printer-settings)
- [Print Server Properties](#print-server-properties)
- [PDF Export](#pdf-export)
- [DWG Export](#dwg-export)
- [Installation](#installation)
- [Usage](#usage)
- [Troubleshooting](#troubleshooting)

---

## About the Script
The script is designed to export Revit sheets to **PDF** and **DWG** formats to a user-specified location using a selected printer. Users can choose to export sheets in two ways:
- **By Revision**: Export all sheets with a specific revision by providing the **Revision Sequence Number**.
- **By Sheet Name**: Export a single sheet by providing the **Sheet Name**.

This script is tailored for Revit and provides flexibility for managing sheet exports based on user needs.

---

## Printer Settings
To ensure the script works correctly, configure your printer settings as follows:
- **Select a Printer**: Use a printer that supports PDF output (e.g., "Adobe PDF" or "Bluebeam PDF").
- **Custom Output Folder**: Set the printer driver to save PDFs to a custom output folder of your choice.
- **Post-Print Actions**: Optionally, configure the printer to open the PDF automatically after printing for review.

The script relies on the printer driver for PDF generation, so ensure it is properly installed and configured before running the script.

---

## Print Server Properties
If you’re using a print server, follow these steps to set it up:
- **Install Printer Drivers**: Ensure the print server has the necessary printer drivers installed to process both PDF and DWG exports.
- **File Overwrite Permissions**: Configure the server to allow overwriting of existing files in the output folder, if needed.
- **Folder Access**: Verify that the script has **write permissions** to the designated output folder on the server.
- **Custom Page Sizes**: To install extra page sizes commonly used in Revit, run the `AddFormToPrint` script. For additional page sizes, contact your BIM Manager.

**Important**: If files in the output location are locked (e.g., open in another application) or the script lacks sufficient permissions, the export process may fail. Test your setup to confirm everything works smoothly.

---

## PDF Export
The script exports sheets to PDF format with the following details:
- **File Naming**: PDFs are named based on the sheet number, revision, and sheet name (e.g., `A-101[01] - Floor Plan.pdf`).
- **Export Behavior**: PDFs are generated using the selected printer and saved directly to the specified output folder.

**Note**: If the PDF file already exists and is not locked, it will be overwritten. If it is locked or access is denied, the script will throw an error.

---

## DWG Export
The script exports sheets to DWG format with the following details:
- **File Naming**: DWG files are named based on the sheet number, revision, and sheet name (e.g., `A-101_DWG[01] - Floor Plan.dwg`).
- **Export Behavior**: Only sheets with revisions are exported; sheets without revisions may cause an error.

**Warning**: 
- All **images** and **non-DWG linked elements** will **not** be exported.
- Ensure your Revit model is set up correctly for DWG export to avoid missing content.

---

## Installation
To install the script in Revit, follow these steps:

1. **Copy the Script Files**:
   - Place the script files (e.g., `PrintPDF.dll` and any dependencies) into the `PrintPDF` subfolder within the user-specific Revit Addins directory:  
     **`%appdata%\Autodesk\Revit\Addins\[RevitVersion]\PrintPDF`**  
     Example for Revit 2025: `C:\Users\[Username]\AppData\Roaming\Autodesk\Revit\Addins\2025\PrintPDF`
   - Place the `PrintPDF.addin` file in the main user-specific Revit Addins folder:  
     **`%appdata%\Autodesk\Revit\Addins\[RevitVersion]`**  
     Example for Revit 2025: `C:\Users\[Username]\AppData\Roaming\Autodesk\Revit\Addins\2025`

2. **Restart Revit**: After copying the files, restart Revit. The script should now appear in the **Add-Ins tab**.

**Note**: 
- Replace `[RevitVersion]` with the specific version of Revit you are using (e.g., `2025` for Revit 2025).
- Replace `[Username]` with your Windows username (e.g., `sivasiuk`).
- Ensure all necessary files (DLLs and any JSON configuration files) are copied to the `PrintPDF` subfolder.
- The `.addin` file must reside in the main Addins folder, while the DLLs and supporting files belong in the `PrintPDF` subfolder.

---

## Usage
Here’s how to use the script in Revit:
1. **Launch the Script**:
   - Open Revit, go to the **Add-Ins tab**, and click "PrintPDF Command" to open the interface.
2. **Choose Export Options**:
   - **Revision Sequence Number**: Enter a number to export all sheets with that revision.
   - **Sheet Name**: Enter a sheet name to export just that sheet.
   - **Output Folder**: Select where to save the PDF and DWG files.
   - **Printer**: Pick the printer for PDF generation.
3. **Run the Export**:
   - Click "Print" to generate PDFs and DWGs. PDFs will save to the output folder, and DWGs will save in a "DWG" subfolder.

**Note**: Ensure the output folder is writable and no files are locked.

---

## Troubleshooting
Here are solutions to common issues:
- **Printer Not Available**: Verify the printer is installed and listed in Revit’s print options.
- **Export Fails**: 
  - Check if files in the output folder are locked (e.g., open elsewhere). Close them and retry.
  - Ensure the script has write permissions to the folder.
- **Missing Revisions**: If a sheet lacks a revision, the export may fail. Add a revision to the sheet.
- **Custom Page Sizes Missing**: Run the `AddFormToPrint` script or ask your BIM Manager to add more sizes.