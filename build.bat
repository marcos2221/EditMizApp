@echo off
echo Building DCS Mission Editor...
echo.

REM Use Visual Studio 2022 MSBuild
set MSBUILD_PATH="C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"

REM Check if MSBuild exists
if not exist %MSBUILD_PATH% (
    echo MSBuild not found at expected location.
    echo Please ensure Visual Studio 2022 Community is installed.
    pause
    exit /b 1
)

REM Build the project
echo Building project...
%MSBUILD_PATH% EditMizApp.csproj /p:Configuration=Debug /verbosity:minimal

if %ERRORLEVEL% EQU 0 (
    echo.
    echo Build successful!
    echo Executable created in: bin\Debug\EditMizApp.exe
    echo.
    set /p choice="Do you want to run the application? (y/n): "
    if /i "%choice%"=="y" (
        start bin\Debug\EditMizApp.exe
    )
) else (
    echo.
    echo Build failed! Please check the error messages above.
)

echo.
pause
