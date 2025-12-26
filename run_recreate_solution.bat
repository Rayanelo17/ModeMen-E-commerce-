@echo off
setlocal ENABLEDELAYEDEXPANSION
REM Run this from the project root (folder that contains src and tests)
cd /d %~dp0

echo === Recreating clean solution ModeMen.sln ===
if exist ModeMen.sln del /f /q ModeMen.sln

call :exec dotnet new sln -n ModeMen
call :exec dotnet sln add src\ModeMen.Domain\ModeMen.Domain.csproj
call :exec dotnet sln add src\ModeMen.Infrastructure\ModeMen.Infrastructure.csproj
call :exec dotnet sln add src\ModeMen.Web\ModeMen.Web.csproj
call :exec dotnet sln add tests\ModeMen.Tests\ModeMen.Tests.csproj

echo === Restoring dotnet tools ===
call :exec dotnet tool restore

echo === Building solution ===
call :exec dotnet build

echo === Applying EF Core migrations ===
call :exec dotnet tool run dotnet-ef database update -p src\ModeMen.Infrastructure -s src\ModeMen.Web

echo === Running web app ===
call :exec dotnet run --project src\ModeMen.Web

echo === Done ===
goto :eof

:exec
    echo >NUL
    echo -- %* 
    %*
    if errorlevel 1 (
        echo ERROR: Command failed with exit code !ERRORLEVEL!
        exit /b !ERRORLEVEL!
    )
    goto :eof
