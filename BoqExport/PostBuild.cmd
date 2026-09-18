@echo off
setlocal
set RevitVersion=2025
set ProjectName=BoqExport
set ProjectDir=C:\06 RevitScripts\BoqExport
set AddinFolder=%AppData%\Autodesk\Revit\Addins\%RevitVersion%
set DLLFolder=%AddinFolder%\%ProjectName%

echo ProjectDir is: %ProjectDir%
echo AddinFolder is: %AddinFolder%
echo DLLFolder is: %DLLFolder%

if not exist "%DLLFolder%" mkdir "%DLLFolder%"
if not exist "%AddinFolder%" mkdir "%AddinFolder%"

echo Copying "%ProjectDir%\*.addin" to "%AddinFolder%"
copy "%ProjectDir%\*.addin" "%AddinFolder%"

echo Copying "%ProjectDir%\bin\Debug\net8.0-windows\*.dll" to "%DLLFolder%"
copy "%ProjectDir%\bin\Debug\net8.0-windows\*.dll" "%DLLFolder%"
copy "%ProjectDir%\boq_template.xlsx" "%DLLFolder%"
copy "%ProjectDir%\README.md" "%DLLFolder%"

echo Done.
endlocal
pause