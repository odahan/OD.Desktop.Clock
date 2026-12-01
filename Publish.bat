@echo off
setlocal

echo ============================================
echo  Publication de l'horloge (exe autonome)
echo ============================================
echo.

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish.ps1"
set "RESULT=%ERRORLEVEL%"

echo.
if not "%RESULT%"=="0" goto failed

echo Publication terminee.
echo L'exe se trouve dans le dossier Publish.
goto end

:failed
echo Echec de la publication (code %RESULT%).
echo Consultez le message ci-dessus.

:end
echo.
pause
exit /b %RESULT%
