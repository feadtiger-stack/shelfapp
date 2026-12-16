@echo off
chcp 65001 >nul
cd /d "%~dp0"

taskkill /f /im VibeFall.exe >nul 2>&1

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"

if not exist "%CSC%" (
    echo Встроенный компилятор .NET Framework 4 не найден.
    pause
    exit /b 1
)

echo Сборка VibeFall для Windows 10 / 11...
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:"VibeFall.exe" /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Runtime.Serialization.dll "VibeFall.cs"
if errorlevel 1 (
    echo Ошибка компиляции!
    pause
    exit /b 1
)

start "" "VibeFall.exe"
