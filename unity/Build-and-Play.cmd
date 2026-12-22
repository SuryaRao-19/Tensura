@echo off
setlocal EnableExtensions DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
set "UNITY=%ProgramFiles%\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe"
if not "%~1"=="" set "UNITY=%~1"
set "PROJECT=%CD%\TempestOrigins"
set "OUT=%CD%\builds"
if not exist "%UNITY%" (
  echo Install and activate Unity 6000.7.1f1 with Windows build support in Unity Hub.
  echo For a custom installation, drag Unity.exe onto this command file.
  goto fail
)
if not exist "%PROJECT%\Assets\Scripts\Editor\TempestEditorSetup.cs" (
  echo Keep this script in the unity folder next to the TempestOrigins project.
  goto fail
)
if exist "%PROJECT%\Temp\UnityLockfile" (
  echo Close the Unity Editor for this project and try again.
  goto fail
)
if exist "%OUT%" (
  echo Rename the existing builds folder before running again to keep the previous build.
  goto fail
)
mkdir "%OUT%" || goto fail
echo Preparing TextMeshPro for the local Tempest Origins checkout...
start "" /wait "%UNITY%" -batchmode -nographics -quit -buildTarget Win64 -projectPath "%PROJECT%" -executeMethod TempestOrigins.EditorTools.TempestEditorSetup.EnsureTextResources -logFile "%OUT%\prepare.log"
if errorlevel 1 goto fail
if not exist "%OUT%\prepare.log" goto fail
findstr /i /c:"error CS" "%OUT%\prepare.log" && goto fail
echo Building Windows x64...
start "" /wait "%UNITY%" -batchmode -nographics -quit -buildTarget Win64 -projectPath "%PROJECT%" -executeMethod TempestOrigins.EditorTools.TempestEditorSetup.BuildWindows -logFile "%OUT%\build.log"
if errorlevel 1 goto fail
if not exist "%OUT%\build.log" goto fail
if not exist "%OUT%\TempestOrigins.exe" goto fail
if not exist "%OUT%\TempestOrigins_Data\" goto fail
findstr /i /c:"error CS" "%OUT%\build.log" && goto fail
findstr /c:"Win64 build SUCCEEDED" "%OUT%\build.log" >nul || goto fail
certutil -hashfile "%OUT%\TempestOrigins.exe" SHA256 > "%OUT%\exe-sha256.txt"
echo Build complete. Use the Chapter 2 replay to check the shrine.
start "" notepad.exe "%CD%\Playtest.txt"
start "" /d "%OUT%" "%OUT%\TempestOrigins.exe" -screen-fullscreen 0 -screen-width 1280 -screen-height 720 -logFile "%OUT%\player.log"
if errorlevel 1 goto fail
exit /b 0

:fail
echo No game was launched. See prepare.log and build.log in builds if available.
pause
exit /b 1
