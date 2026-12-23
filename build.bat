@echo off
chcp 936 >nul
title Salary Management System - Build
cd /d "%~dp0"

echo ============================================================
echo   编译工资管理信息系统（C# WinForms / .NET 8）
echo ============================================================
echo.

dotnet --version >nul 2>&1
if errorlevel 1 (
    echo [错误] 未检测到 .NET SDK，请先安装 .NET 8 SDK：
    echo        https://dotnet.microsoft.com/download/dotnet/8.0
    echo.
    pause
    exit /b 1
)

echo   .NET SDK 版本如下：
dotnet --version
echo.
echo 正在编译 ...
dotnet build SalaryMS\SalaryMS.csproj -c Release

if errorlevel 1 (
    echo.
    echo [失败] 编译未通过，请查看上方错误信息。
    pause
    exit /b 1
)

echo.
echo [成功] 编译完成，可执行文件位于：
echo        SalaryMS\bin\Release\net8.0-windows\SalaryMS.exe
echo        接着双击 run.bat 运行。
echo.
pause
exit /b 0