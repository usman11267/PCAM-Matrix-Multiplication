@echo off
title Matrix Distributed System - Launcher
color 0A

echo.
echo ╔═══════════════════════════════════════════════════════════╗
echo ║     Matrix Distributed System - PDC Project               ║
echo ║     PCAM-based Parallel Matrix Multiplication             ║
echo ╚═══════════════════════════════════════════════════════════╝
echo.

:: Check if .NET is installed
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo [ERROR] .NET SDK is not installed or not in PATH
    echo Please install .NET SDK from https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

:: Kill any existing instances
echo [INFO] Stopping any existing instances...
taskkill /F /IM ServerAPI.exe >nul 2>&1
taskkill /F /IM WebFrontend.exe >nul 2>&1
timeout /t 1 /nobreak >nul

:: Build the solution
echo [INFO] Building solution...
cd /d "%~dp0"
dotnet build --configuration Release >nul 2>&1
if errorlevel 1 (
    echo [ERROR] Build failed! Running in Debug mode...
    dotnet build >nul 2>&1
)

echo.
echo [INFO] Starting Server API on http://localhost:5000
echo [INFO] Starting Web Frontend on http://localhost:5001
echo.

:: Start Server API in a new window
start "Matrix Server API" cmd /c "cd /d "%~dp0ServerAPI" && dotnet run --no-build"

:: Wait for server to start
timeout /t 3 /nobreak >nul

:: Start Web Frontend in a new window
start "Matrix Web Frontend" cmd /c "cd /d "%~dp0WebFrontend" && dotnet run --no-build"

:: Wait for frontend to start
timeout /t 3 /nobreak >nul

:: Open browser
echo [INFO] Opening browser...
start http://localhost:5001

echo.
echo ╔═══════════════════════════════════════════════════════════╗
echo ║  Both servers are now running!                            ║
echo ║                                                           ║
echo ║  Web Frontend: http://localhost:5001                      ║
echo ║  Server API:   http://localhost:5000                      ║
echo ║  Swagger:      http://localhost:5000/swagger              ║
echo ║                                                           ║
echo ║  Press any key to STOP all servers...                     ║
echo ╚═══════════════════════════════════════════════════════════╝
echo.

pause >nul

:: Cleanup - stop servers
echo.
echo [INFO] Stopping servers...
taskkill /F /IM ServerAPI.exe >nul 2>&1
taskkill /F /IM WebFrontend.exe >nul 2>&1

echo [INFO] All servers stopped. Goodbye!
timeout /t 2 /nobreak >nul

