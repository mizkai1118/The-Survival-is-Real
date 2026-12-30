@echo off
rem Usage: build.bat "C:\path\to\Meitou"
dotnet build -c Release -p:MeitouDir="%~1" || exit /b 1
copy /y bin\Release\net11.0\SurvivalNeeds.dll "..\The Survival is Real\"
echo Done. Copy the "The Survival is Real" folder into Kenshi\mods
