@echo off
setlocal
set "PROJECT=%~dp0GAME DEVELOPERS\EscapeWay"
if not defined UNITY_EDITOR (
    for /f "tokens=2" %%V in ('findstr /b /c:"m_EditorVersion:" "%PROJECT%\ProjectSettings\ProjectVersion.txt"') do (
        set "UNITY_EDITOR=%ProgramFiles%\Unity\Hub\Editor\%%V\Editor\Unity.exe"
    )
)
if not exist "%UNITY_EDITOR%" (
    echo Unity was not found. Open GAME DEVELOPERS\EscapeWay in Unity Hub or set UNITY_EDITOR to Unity.exe.
    pause
    exit /b 1
)
start "" "%UNITY_EDITOR%" -projectPath "%PROJECT%" -executeMethod EscapeWay.Editor.UIDesignWindow.Open
