@echo off
rem Usage: build.bat "C:\path\to\Meitou"
dotnet build -c Release -p:MeitouDir="%~1" || exit /b 1
copy /y bin\Release\net11.0\SurvivalNeeds.dll "..\"
echo Done. The new DLL is in the mod folder.
