@echo off
chcp 65001 >nul
rem Запуск программы «Регистрация на хакатон» (интерфейс на казахском).
rem Готовый архив с GitHub (Releases): Hackathon.exe лежит рядом с этим файлом, ничего устанавливать не нужно.
rem Исходный код: программа собирается при запуске, нужен .NET SDK 10.
cd /d "%~dp0"
set "EXE=%~dp0Hackathon.exe"
if exist "%EXE%" goto run
set "EXE=%~dp0Hackathon.App\bin\Release\net10.0-windows\Hackathon.exe"
where dotnet >nul 2>nul || goto nobuild
echo Проверяю сборку программы...
dotnet build Hackathon.App -c Release -v q --nologo >nul 2>&1
if not errorlevel 1 goto run
:nobuild
if not exist "%EXE%" goto nosdk
echo Сборка не выполнена, запускаю ранее собранную версию.
:run
if not exist "data\participants.json" copy /y "data\demo.json" "data\participants.json" >nul
start "" "%EXE%" "%~dp0data\participants.json" --kz
exit /b 0
:nosdk
echo Не удалось собрать программу. Нужен .NET SDK 10: https://dotnet.microsoft.com/download/dotnet/10.0
echo Или скачайте готовый архив без установки: раздел Releases на странице проекта в GitHub.
pause
exit /b 1
