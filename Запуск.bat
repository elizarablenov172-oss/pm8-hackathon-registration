@echo off
chcp 65001 >nul
rem Запуск программы «Регистрация на хакатон» (интерфейс на русском). Сборка (если нужна) и запуск одним щелчком.
cd /d "%~dp0"
set "EXE=Hackathon.App\bin\Release\net10.0-windows\Hackathon.exe"
echo Проверяю сборку программы...
dotnet build Hackathon.App -c Release -v q --nologo >nul 2>&1
if errorlevel 1 (
  if not exist "%EXE%" (
    echo Не удалось собрать программу. Нужен .NET SDK 10: https://dotnet.microsoft.com/download
    pause
    exit /b 1
  )
  echo Сборка не выполнена, запускаю ранее собранную версию.
)
if not exist "data\participants.json" copy /y "data\demo.json" "data\participants.json" >nul
start "" "%EXE%" "%~dp0data\participants.json"
