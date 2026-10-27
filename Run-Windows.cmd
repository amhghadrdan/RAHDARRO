@echo off
if "%~1"=="" goto play
call "%~dp0GAME DEVELOPERS\EscapeWay\Tools\unity.cmd" %*
exit /b %errorlevel%
:play
call "%~dp0GAME DEVELOPERS\EscapeWay\Tools\unity.cmd" play
exit /b %errorlevel%
