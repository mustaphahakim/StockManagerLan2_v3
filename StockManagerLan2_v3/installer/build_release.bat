@echo off
setlocal
set ROOT=%~dp0..
echo Building solution...
dotnet build "%ROOT%\StockManagerLan.sln" -c Release
if errorlevel 1 goto :fail
echo Build completed.
echo To create Setup, open client-setup.iss with Inno Setup and compile it.
goto :eof

:fail
echo Build failed.
exit /b 1
