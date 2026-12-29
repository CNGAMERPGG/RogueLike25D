@echo off
setlocal
set "BLENDER_PY=C:\Program Files\Blender Foundation\Blender 5.3\5.3\python\bin\python.exe"
if not exist "%BLENDER_PY%" (
  echo Blender's bundled Python was not found at "%BLENDER_PY%".
  exit /b 2
)
"%BLENDER_PY%" "%~dp0run_server.py" %*
