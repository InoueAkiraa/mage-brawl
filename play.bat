@echo off
rem Opens a game client. Set GODOT to your Godot 4.7 executable if it is somewhere else.
rem Extra arguments go to the game, e.g.:  play.bat --join --name=Akira --mode=2v2 --bots --start
if "%GODOT%"=="" set "GODOT=D:\Downloads\godot\Godot_v4.7.2-stable_win64.exe\Godot_v4.7.2-stable_win64.exe"
start "" "%GODOT%" --path "%~dp0client" -- %*
