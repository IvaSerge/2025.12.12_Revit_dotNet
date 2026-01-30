@echo off
setlocal
set RevitVersion=2025
set ProjectName=ChangeSysPath
set ProjectDir=C:\06 RevitScripts\%ProjectName%\%ProjectName%\
set ProjectWindowDir=%C:\06 RevitScripts\%ProjectName%\ChangeSysPathWindow\bin\Debug\net8.0-windows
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
copy "%ProjectDir%\bin\x64\Debug\net8.0-windows\*.dll" "%DLLFolder%"

echo Copying "%ProjectWindowDir%\*.dll" to "%AddinFolder%"
copy "%ProjectWindowDir%\*.dll" "%DLLFolder%"

echo Copying "%ProjectDir%\*.json" to "%AddinFolder%"
copy "%ProjectDir%\*.json" "%DLLFolder%"

echo Done.
endlocal
pause