@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "SDK=%ProgramFiles%\Microsoft SDKs\Kinect\v1.8\Assemblies\Microsoft.Kinect.dll"
if not exist "%SDK%" (
  echo Instala Kinect for Windows SDK 1.8 primero.
  exit /b 1
)
if not exist bin mkdir bin
copy /y "%SDK%" bin\Microsoft.Kinect.dll >nul || exit /b 1
set "FLAGS=/nologo /platform:x64 /codepage:65001 /optimize+ /reference:bin\Microsoft.Kinect.dll"
"%CSC%" %FLAGS% /out:bin\Tests.exe /main:Tests src\*.cs tests\Tests.cs || exit /b 1
bin\Tests.exe --icon || exit /b 1
"%CSC%" %FLAGS% /target:winexe /win32icon:bin\camera.ico /out:bin\KinectStudio3D.exe /main:Studio src\*.cs || exit /b 1
exit /b %errorlevel%
