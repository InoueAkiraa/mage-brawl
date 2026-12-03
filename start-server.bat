@echo off
rem Starts the Colyseus server on ws://localhost:2567 (installs dependencies on first run).
cd /d "%~dp0server"
if not exist node_modules call npm install
npm start
