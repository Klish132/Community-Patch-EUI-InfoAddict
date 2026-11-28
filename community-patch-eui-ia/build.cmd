@echo off
rem Build tool launcher for maintainers. Never shipped to players.
rem Run it from anywhere: community-patch-eui-ia\build.cmd [options]
rem First run downloads the 32-bit .NET runtime pack; later runs take a few seconds.
setlocal
set "HERE=%~dp0"
set "PROJ=%HERE%tools\build\CpeuiBuild.csproj"
set "OUT=%HERE%tools\build\out"

dotnet publish "%PROJ%" -c Release -r win-x86 --self-contained -o "%OUT%" -v q
if errorlevel 1 (
    echo BUILD TOOL FAILED TO COMPILE
    exit /b %errorlevel%
)

"%OUT%\CpeuiBuild.exe" %*
exit /b %errorlevel%
