@echo off
rem Runs the tests, then builds WinDebloat.exe (Release) into the "publish" folder.
setlocal
cd /d "%~dp0"

tasklist /FI "IMAGENAME eq WinDebloat.exe" | find /I "WinDebloat.exe" >nul
if not errorlevel 1 (
    echo WinDebloat is running. Close it first, then run build.bat again.
    exit /b 1
)

echo === Running tests...
dotnet test WinDebloat.slnx -c Release
if errorlevel 1 (
    echo.
    echo Tests failed. The app was not built.
    exit /b 1
)

echo === Building the app...
dotnet publish src\WinDebloat\WinDebloat.csproj -c Release -o publish -p:PublishSingleFile=true --self-contained false
if errorlevel 1 (
    echo.
    echo Build failed.
    exit /b 1
)

echo.
echo Done: %~dp0publish\WinDebloat.exe
endlocal
