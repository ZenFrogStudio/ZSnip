@echo off
rem Builds TempTrack.exe with the compiler that comes with Windows.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize+ /win32icon:TempTrack.ico /out:TempTrack.exe TempTrack.cs
