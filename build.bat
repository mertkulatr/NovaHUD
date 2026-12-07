@echo off
setlocal
cd /d "%~dp0"

set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FW%\csc.exe" set "FW=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FW%\csc.exe" (
    echo [HATA] .NET Framework 4 derleyicisi ^(csc.exe^) bulunamadi.
    pause
    exit /b 1
)
set "WM=%WINDIR%\System32\WinMetadata"
if not exist "%WM%\Windows.Media.winmd" (
    echo [HATA] Windows 10 / 11 gerekli ^(WinMetadata bulunamadi^).
    pause
    exit /b 1
)

tasklist /FI "IMAGENAME eq NovaHUD.exe" 2>nul | find /I "NovaHUD.exe" >nul
if not errorlevel 1 (
    echo [UYARI] NovaHUD calisiyor. Once tepsi simgesinden Cikis yapin, sonra tekrar deneyin.
    pause
    exit /b 1
)

echo NovaHUD derleniyor...
"%FW%\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:NovaHUD.exe ^
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Management.dll ^
  /r:"%FW%\System.Runtime.dll" /r:"%WM%\Windows.Foundation.winmd" /r:"%WM%\Windows.Media.winmd" /r:"%WM%\Windows.Storage.winmd" ^
  src\*.cs
if errorlevel 1 (
    echo [HATA] Derleme basarisiz.
    pause
    exit /b 1
)

echo Tamam: %CD%\NovaHUD.exe
pause
