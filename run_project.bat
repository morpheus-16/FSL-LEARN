@echo off
title FSLearn - Filipino Sign Language Learning Platform
echo ==================================================
echo  FSLearn - Filipino Sign Language Learning Platform
echo ==================================================
echo.
echo Rebuilding frontend project to apply latest changes...
echo.

:: Try to stop any running instances to prevent locked file errors during build
taskkill /f /im FSLearnUI.exe 2>nul

:: Set MSBuild path
set MSBUILD_PATH="C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\MSBuild.exe"
if not exist %MSBUILD_PATH% (
    set MSBUILD_PATH=msbuild
)

:: Build the project
%MSBUILD_PATH% "frontend\FSLearnUI\FSLearnUI.csproj" /t:Build /p:Configuration=Release /nologo
if %ERRORLEVEL% neq 0 (
    echo.
    echo ==================================================
    echo ERROR: Build failed. Please check the errors above.
    echo ==================================================
    pause
    exit /b %ERRORLEVEL%
)

echo.
echo Launching FSLearn...
start "FSLearn" "frontend\FSLearnUI\bin\Release\FSLearnUI.exe"
echo.
echo FSLearn is running! The gesture server will start
echo automatically when you open the Sign-to-Speech module.
ping 127.0.0.1 -n 4 >nul
exit
