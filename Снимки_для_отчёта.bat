@echo off
chcp 65001 >nul
rem Снимки окон для отчёта: окна открываются за пределами экрана на копии учебных данных.
cd /d "%~dp0"
dotnet run --project tools\Hackathon.Screens -- "%~dp0..\..\рабочие\скриншоты_окна" "%~dp0data\demo.json"
pause
