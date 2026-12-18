@echo off
chcp 65001 >nul
echo =========================================================
echo   VPet Base Engine Optimizer - Instalador do Patch Base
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

set "PATCH_DIR=%~dp0base_patch"
set "BACKUP_DIR=%VPET_ROOT%\backup_original_vpet"

if not exist "%BACKUP_DIR%" mkdir "%BACKUP_DIR%"

if not exist "%BACKUP_DIR%\VPet-Simulator.Core.dll" (
    echo [1/3] Fazendo backup das DLLs originais em "%BACKUP_DIR%"...
    copy /Y "%VPET_ROOT%\VPet-Simulator.Core.dll" "%BACKUP_DIR%\VPet-Simulator.Core.dll" >nul
    copy /Y "%VPET_ROOT%\VPet-Simulator.Windows.Interface.dll" "%BACKUP_DIR%\VPet-Simulator.Windows.Interface.dll" >nul
    copy /Y "%VPET_ROOT%\VPet-Simulator.Windows.dll" "%BACKUP_DIR%\VPet-Simulator.Windows.dll" >nul
) else (
    echo [1/3] Backup original ja existente em "%BACKUP_DIR%".
)

echo [2/3] Fechando o VPet caso esteja em execucao...
powershell -NoProfile -Command "Stop-Process -Name 'VPet-Simulator.Windows' -Force -ErrorAction SilentlyContinue"
timeout /t 2 /nobreak >nul

echo [3/3] Aplicando DLLs otimizadas do motor base...
copy /Y "%PATCH_DIR%\VPet-Simulator.Core.dll.patch" "%VPET_ROOT%\VPet-Simulator.Core.dll" >nul
if errorlevel 1 goto :erro
copy /Y "%PATCH_DIR%\VPet-Simulator.Windows.Interface.dll.patch" "%VPET_ROOT%\VPet-Simulator.Windows.Interface.dll" >nul
if errorlevel 1 goto :erro
copy /Y "%PATCH_DIR%\VPet-Simulator.Windows.dll.patch" "%VPET_ROOT%\VPet-Simulator.Windows.dll" >nul
if errorlevel 1 goto :erro

echo.
echo [OK] Otimizacao do motor base aplicada com sucesso!
echo Reiniciando o VPet...
start "" "%VPET_ROOT%\VPet-Simulator.Windows.exe"
pause
exit /b 0

:erro
echo.
echo [ERRO] Nao foi possivel substituir os arquivos. Feche o VPet completamente e tente novamente.
pause
exit /b 1
