@echo off
setlocal

set "compiler=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if exist "%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" set "compiler=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%compiler%" (
    echo .NET Framework C# compiler not found. 1>&2
    exit /b 1
)

if not exist "%~dp0dist\" mkdir "%~dp0dist" || exit /b 1
"%compiler%" /nologo /warnaserror+ /optimize+ /target:exe /platform:anycpu /out:"%~dp0dist\devport.exe" "%~dp0Program.cs" "%~dp0TcpTable.cs" "%~dp0ExcludedPorts.cs"
if errorlevel 1 exit /b 1

if /i not "%~1"=="test" exit /b 0
"%compiler%" /nologo /warnaserror+ /target:exe /out:"%~dp0dist\tests.exe" "%~dp0tests\ExcludedPortsTests.cs" "%~dp0ExcludedPorts.cs"
if errorlevel 1 exit /b 1
"%~dp0dist\tests.exe"
exit /b %errorlevel%
