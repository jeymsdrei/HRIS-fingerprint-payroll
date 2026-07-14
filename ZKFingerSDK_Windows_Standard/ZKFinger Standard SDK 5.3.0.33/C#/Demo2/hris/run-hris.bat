@echo off
title HRIS Enterprise

cd /d "%~dp0Hris"
dotnet clean Hris.csproj -q
dotnet run --project Hris.csproj

pause