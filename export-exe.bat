@echo off
rem Exports the Windows build to build\BrawlArcano (exe + Colyseus DLL) and zips it for sharing.
rem Needs the Godot 4.7.2 Windows export templates in %APPDATA%\Godot\export_templates\4.7.2.stable.
if "%GODOT%"=="" set "GODOT=D:\Downloads\godot\Godot_v4.7.2-stable_win64.exe\Godot_v4.7.2-stable_win64_console.exe"
if not exist "%~dp0build\BrawlArcano" mkdir "%~dp0build\BrawlArcano"
"%GODOT%" --headless --path "%~dp0client" --export-release "Windows"
if errorlevel 1 exit /b 1
powershell -NoProfile -Command "Compress-Archive -Path '%~dp0build\BrawlArcano' -DestinationPath '%~dp0build\BrawlArcano.zip' -Force"
echo Pronto: build\BrawlArcano.zip
