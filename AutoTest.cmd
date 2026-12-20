@echo off
setlocal
pushd "%~dp0" || exit /b 2
where python.exe >nul 2>&1
if errorlevel 1 goto launcher
python.exe -B -X utf8 tools\offline\run.py %*
goto done
:launcher
where py.exe >nul 2>&1
if errorlevel 1 goto missing
py.exe -3 -B -X utf8 tools\offline\run.py %*
goto done
:missing
echo Python 3.10 or newer is required. See docs or tools\offline.
set "rc=2"
goto finish
:done
set "rc=%ERRORLEVEL%"
:finish
popd
if "%~1"=="" if not "%rc%"=="0" pause
exit /b %rc%
