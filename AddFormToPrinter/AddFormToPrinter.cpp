#include <windows.h>
#include <winspool.h>
#include <iostream>
#include <vector>

#pragma comment(lib, "winspool.lib") // Link the spooler library

// Structure to hold form details
struct FormDefinition {
    const wchar_t* name; // Using wchar_t for Unicode (Windows default)
    LONG width;          // In hundredths of a millimeter
    LONG height;         // In hundredths of a millimeter
};

int main() {
    HANDLE hPrinter = NULL;

    // Open a handle to the print server (system-wide)
    if (!OpenPrinter(NULL, &hPrinter, NULL)) {
        std::cerr << "Failed to open printer. Error: " << GetLastError() << std::endl;
        return 1;
    }

    // Define multiple forms (add more as needed)
    std::vector<FormDefinition> forms = {
        { L"0594x420",  420000, 594000 },  // 59.4 cm x 42 cm
        { L"1000x594", 594000, 1000000 },  // 100 cm x 59.4 cm
        { L"1200x594", 594000, 1200000 },  // 120 cm x 59.4 cm
        { L"1500x594", 594000, 1500000 },  // 150 cm x 59.4 cm
        { L"1500x841", 841000, 1500000 },  // 150 cm x 84.1 cm
        { L"1600x1000", 1000000, 1600000 },  // 160 cm x 100 cm
        { L"2000x841", 841000, 2000000 },  // 200 cm x 84.1 cm
        { L"2100x841", 841000, 2100000 },  // 210 cm x 84.1 cm
        { L"2500x841", 841000, 2500000 },  // 250 cm x 84.1 cm
        { L"3000x840", 840000, 3000000 },  // 300 cm x 84.0 cm
        { L"3000x841", 841000, 3000000 },  // 300 cm x 84.1 cm
        { L"2100x841", 841000, 3000000 },  // 300 cm x 84.1 cm
        { L"3276x1100", 1100000, 3276000 },  // 327.6 cm x 110 cm
    };

    // Add each form
    for (const auto& form : forms) {
        FORM_INFO_1 formInfo = { 0 };
        formInfo.Flags = 0;              // User-defined form
        formInfo.pName = (LPWSTR)form.name; // Cast to LPWSTR
        formInfo.Size.cx = form.width;   // Width in hundredths of mm
        formInfo.Size.cy = form.height;  // Height in hundredths of mm
        formInfo.ImageableArea.left = 0;
        formInfo.ImageableArea.top = 0;
        formInfo.ImageableArea.right = form.width;   // Full width printable
        formInfo.ImageableArea.bottom = form.height; // Full height printable

        if (!AddForm(hPrinter, 1, (BYTE*)&formInfo)) {
            DWORD error = GetLastError();
            if (error == ERROR_FILE_EXISTS) {
                std::wcout << L"Form '" << form.name << L"' already exists, skipping." << std::endl;
            }
            else {
                std::cerr << "Failed to add form '" << form.name << "'. Error: " << error << std::endl;
            }
        }
        else {
            std::wcout << L"Form '" << form.name << L"' added successfully!" << std::endl;
        }
    }

    // Clean up
    ClosePrinter(hPrinter);
    return 0;
}