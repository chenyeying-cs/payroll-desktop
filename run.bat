@echo off
chcp 936 >nul
title Salary Management System - Launcher
cd /d "%~dp0"

echo ============================================================
echo   工资管理信息系统  Salary Management System
echo   C# / .NET 8 WinForms  +  MySQL 8.0
echo ============================================================
echo.

set "EXE=SalaryMS\bin\Release\net8.0-windows\SalaryMS.exe"

if not exist "%EXE%" (
    echo [错误] 未找到已编译的程序：
    echo        %EXE%
    echo        请先运行 build.bat 完成编译。
    echo.
    pause
    exit /b 1
)

sc query MySQL80 | find "RUNNING" >nul 2>&1
if errorlevel 1 (
    echo [提示] MySQL80 服务未运行，登录会失败。
    echo        请以管理员身份执行： net start MySQL80
    echo.
)

echo 正在启动客户端 ...
start "" "%EXE%"
echo.
echo 演示账号：admin / hr01 / E009，初始密码均为 123456
echo 关闭本窗口不会结束程序。
pause >nul
exit /b 0