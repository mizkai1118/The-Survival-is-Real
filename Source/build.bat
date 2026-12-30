@echo off
rem Usage: build.bat "C:\path\to\Meitou"
dotnet build -c Release -p:MeitouDir="%~1" || exit /b 1
if not exist "dist\The Survival is Real" mkdir "dist\The Survival is Real"
copy bin\Release\net11.0\SurvivalNeeds.dll "dist\The Survival is Real\"
copy meitou.json "dist\The Survival is Real\"
copy drinkables.txt "dist\The Survival is Real\"
copy art\*.png "dist\The Survival is Real\"
echo Now create "The Survival is Real.mod" in FCS, put it in "dist\The Survival is Real", then copy that folder into Kenshi\mods
