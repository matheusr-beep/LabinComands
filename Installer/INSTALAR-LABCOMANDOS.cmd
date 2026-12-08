@echo off
setlocal
cd /d "%~dp0"
set "PS=%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe"
if not exist "%PS%" (
    echo ERRO: Windows PowerShell nao encontrado. Instale os componentes do Windows necessarios.
    pause
    exit /b 1
)
"%PS%" -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0INSTALAR-LABCOMANDOS.ps1"
set "RESULT=%ERRORLEVEL%"
if not "%RESULT%"=="0" (
    echo.
    echo A instalacao nao terminou. Codigo: %RESULT%
    pause
)
exit /b %RESULT%
