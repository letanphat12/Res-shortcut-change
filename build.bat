@echo off
rem Build ResShortcut.exe bang trinh bien dich C# co san trong Windows (.NET Framework 4.x).
rem Khong can cai Visual Studio hay .NET SDK.
setlocal
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" goto :nocsc

if not exist bin mkdir bin

echo Dang build ResShortcut.exe ...
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 /utf8output ^
  /win32manifest:src\app.manifest /win32icon:src\app.ico ^
  /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  /out:bin\ResShortcut.exe src\*.cs
if errorlevel 1 goto :failed

echo.
echo Build xong: %CD%\bin\ResShortcut.exe
if not defined CI pause
exit /b 0

:nocsc
echo Khong tim thay csc.exe cua .NET Framework 4.x - hay cai .NET Framework 4.8 roi chay lai.
if not defined CI pause
exit /b 1

:failed
echo.
echo BUILD LOI - xem thong bao o tren.
if not defined CI pause
exit /b 1
