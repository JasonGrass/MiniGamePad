@echo off
setlocal
echo Building GamePad installer with Inno Setup...
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File "%~dp0Build.ps1" -Package
set "result=%ERRORLEVEL%"
echo.
if "%result%"=="0" (
    echo GamePad installer created in artifacts\installer.
) else (
    echo Packaging failed. See the errors above.
)
pause
exit /b %result%
