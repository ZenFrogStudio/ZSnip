@echo off
rem Builds and runs the window test. Add a folder name to save pictures there.
cd /d "%~dp0.."
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /main:ZSnip.WindowTest /out:WindowTest.exe ZSnip.cs tests\WindowTest.cs || exit /b 1
WindowTest.exe %*
