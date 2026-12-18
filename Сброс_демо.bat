@echo off
chcp 65001 >nul
rem Возвращает учебные данные (24 заявки), чтобы на защите цифры совпали со скриншотами.
cd /d "%~dp0"
copy /y "data\demo.json" "data\participants.json" >nul
echo Учебные данные восстановлены: data\participants.json
pause
