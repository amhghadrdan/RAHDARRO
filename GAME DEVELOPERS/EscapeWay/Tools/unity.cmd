@echo off
setlocal
where py >nul 2>&1
if not errorlevel 1 goto pylauncher
where python >nul 2>&1
if not errorlevel 1 goto pythonlauncher
echo Install Python 3.11 or newer and enable "Add Python to PATH".
exit /b 1
:pylauncher
py -3 "%~dp0unity.py" %*
exit /b %errorlevel%
:pythonlauncher
python "%~dp0unity.py" %*
exit /b %errorlevel%
