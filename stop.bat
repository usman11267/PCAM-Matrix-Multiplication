@echo off
title Matrix Distributed System - Stop
color 0C

echo.
echo [INFO] Stopping Matrix Distributed System servers...
echo.

taskkill /F /IM ServerAPI.exe >nul 2>&1
taskkill /F /IM WebFrontend.exe >nul 2>&1

echo [INFO] All servers stopped!
timeout /t 2 /nobreak >nul

