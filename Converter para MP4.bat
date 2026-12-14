@echo off
chcp 65001 >nul
title Conversor de Video para MP4
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0ConverterVideo.ps1" %*
echo.
pause
