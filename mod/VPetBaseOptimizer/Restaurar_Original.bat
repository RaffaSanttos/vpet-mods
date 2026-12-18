@echo off
chcp 65001 >nul
echo =========================================================
echo   VPet Base Engine Optimizer - Restaurar DLLs Originais
echo =========================================================
echo.

set "VPET_ROOT=%~dp0..\.."
if not exist "%VPET_ROOT%\VPet-Simulator.Windows.exe" (
    set "VPET_ROOT=%~dp0..\..\..\..\common\VPet"
)
if not exist "%VPET_ROOT%\VPet-Simulator.Windows.exe" (
    echo [ERRO] Nao foi possivel localizar a pasta raiz do VPet ^(VPet-Simulator.Windows.exe^).
    pause
    exit /b 1
)

set "BACKUP_DIR=%VPET_ROOT%\backup_original_vpet"

if not exist "%BACKUP_DIR%\VPet-Simulator.Core.dll" (
    echo [ERRO] Backup original nao encontrado em "%BACKUP_DIR%".
    pause
    exit /b 1
)

echo Fechando o VPet caso esteja em execucao...
powershell -NoProfile -Command "Stop-Process -Name 'VPet-Simulator.Windows' -Force -ErrorAction SilentlyContinue"
timeout /t 2 /nobreak >nul

echo Restaurando DLLs originais para a raiz do VPet...
copy /Y "%BACKUP_DIR%\VPet-Simulator.Core.dll" "%VPET_ROOT%\VPet-Simulator.Core.dll" >nul
if errorlevel 1 goto :erro
copy /Y "%BACKUP_DIR%\VPet-Simulator.Windows.Interface.dll" "%VPET_ROOT%\VPet-Simulator.Windows.Interface.dll" >nul
if errorlevel 1 goto :erro
copy /Y "%BACKUP_DIR%\VPet-Simulator.Windows.dll" "%VPET_ROOT%\VPet-Simulator.Windows.dll" >nul
if errorlevel 1 goto :erro

echo.
echo [OK] DLLs originais restauradas com sucesso!
echo Reiniciando o VPet...
start "" "%VPET_ROOT%\VPet-Simulator.Windows.exe"
pause
exit /b 0

:erro
echo.
echo [ERRO] Nao foi possivel substituir os arquivos. Feche o VPet completamente e tente novamente.
pause
exit /b 1
