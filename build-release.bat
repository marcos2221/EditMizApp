@echo off
echo Building EditMizApp Release...
echo.

REM Build in Release mode
msbuild EditMizApp.sln /p:Configuration=Release /p:Platform="Any CPU" /t:Rebuild

if %errorlevel% neq 0 (
    echo Build failed!
    pause
    exit /b %errorlevel%
)

echo.
echo Build successful!
echo Release files are in: bin\Release\
echo.
pause

