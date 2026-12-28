@echo off
rem Builds and runs the window test. Add a folder name to save pictures there.
cd /d "%~dp0.."
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /main:TempTrack.WindowTest /out:WindowTest.exe TempTrack.cs tests\WindowTest.cs || exit /b 1
WindowTest.exe %*
