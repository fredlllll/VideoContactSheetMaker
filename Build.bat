CD /D VideoContactSheetMaker
dotnet publish -c Release -v q --self-contained -r win-x64 -f net10.0 -o "..\Releases\VCSM.Windows-x64"
dotnet publish -c Release -v q --self-contained -r linux-x64 -f net10.0 -o "..\Releases\VCSM.Linux-x64"
dotnet publish -c Release -v q --self-contained -r osx-x64 -f net10.0 -o "..\Releases\VCSM.macOS-x64"
dotnet publish -c Release -v q --self-contained -r osx-arm64 -f net10.0 -o "..\Releases\VCSM.macOS-arm64"
CD /D ..