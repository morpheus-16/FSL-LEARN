@echo off
title FSLearn Gesture Server
cd /d "%~dp0"
echo ============================================
echo  FSLearn Gesture Server
echo  Keep this window open while using the app
echo ============================================
echo.

:start
echo [%time%] Starting gesture server...
python gesture_server.py
echo.
echo [%time%] Server exited. Restarting in 2 seconds...
timeout /t 2 /nobreak >nul
goto start
