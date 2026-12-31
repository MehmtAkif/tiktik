@echo off
rem Widget acikken derlenmez; once menuden Kapat.
cd /d "%~dp0"
set CIKTI=Tiktik.exe
if not "%~1"=="" set CIKTI=%~1
if "%MIMARI%"=="" set MIMARI=x86
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
"%FW%\csc.exe" /nologo /target:winexe /platform:%MIMARI% /optimize+ /win32icon:kaynak\Tiktik.ico /codepage:65001 /out:%CIKTI% /lib:"%FW%","%FW%\WPF" ^
 /r:PresentationFramework.dll /r:PresentationCore.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Web.Extensions.dll ^
 /r:UIAutomationTypes.dll /r:UIAutomationProvider.dll /r:Microsoft.CSharp.dll ^
 /resource:kaynak\Tema.xaml,Tema.xaml /resource:kaynak\Pencere.xaml,Pencere.xaml /resource:kaynak\Takvim.xaml,Takvim.xaml /resource:kaynak\Ayarlar.xaml,Ayarlar.xaml kaynak\*.cs
