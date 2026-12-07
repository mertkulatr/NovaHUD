@echo off
setlocal
cd /d "%~dp0"

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [HATA] .NET Framework 4 derleyicisi ^(csc.exe^) bulunamadi.
    pause
    exit /b 1
)

tasklist /FI "IMAGENAME eq TufKeys.exe" 2>nul | find /I "TufKeys.exe" >nul
if not errorlevel 1 (
    echo [UYARI] TufKeys calisiyor. Once tepsi simgesinden Cikis yapin, sonra tekrar deneyin.
    pause
    exit /b 1
)

echo TufKeys derleniyor...
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:TufKeys.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll TufKeys.cs
if errorlevel 1 (
    echo [HATA] Derleme basarisiz.
    pause
    exit /b 1
)

echo Tamam: %CD%\TufKeys.exe
pause
