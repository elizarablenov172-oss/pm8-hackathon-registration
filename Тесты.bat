@echo off
chcp 65001 >nul
rem Запуск модульных тестов xUnit; протокол сохраняется в папку прогон.
cd /d "%~dp0"
dotnet test Hackathon.Tests --nologo --logger "trx;LogFileName=tests.trx" --logger "console;verbosity=normal" --results-directory прогон
pause
