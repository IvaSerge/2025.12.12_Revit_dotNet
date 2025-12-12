@echo off
setlocal
set RevitVersion=2025
set ProjectName=CalculateEstimatedLoad
set ProjectDir=C:\06 RevitScripts\%ProjectName%
set AddinFolder=%AppData%\Autodesk\Revit\Addins\%RevitVersion%
set DLLFolder=%AddinFolder%\%ProjectName%

echo ProjectDir is: %ProjectDir%
echo AddinFolder is: %AddinFolder%
echo DLLFolder is: %DLLFolder%

if not exist "%DLLFolder%" (
    mkdir "%DLLFolder%"
    if ERRORLEVEL 1 echo ERROR: Failed to create %DLLFolder% & exit /b 1
)
if not exist "%AddinFolder%" (
    mkdir "%AddinFolder%"
    if ERRORLEVEL 1 echo ERROR: Failed to create %AddinFolder% & exit /b 1
)

echo Copying "%ProjectDir%\*.addin" to "%AddinFolder%"
copy /Y "%ProjectDir%\*.addin" "%AddinFolder%"
if ERRORLEVEL 1 echo ERROR: Failed to copy .addin files & exit /b 1

echo Copying "%ProjectDir%\bin\x64\Debug\net8.0-windows\*.dll" to "%DLLFolder%"
copy /Y "%ProjectDir%\bin\x64\Debug\net8.0-windows\*.dll" "%DLLFolder%"
if ERRORLEVEL 1 echo ERROR: Failed to copy DLLs & exit /b 1

echo Done.
endlocal