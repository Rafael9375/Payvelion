@echo off
rem Executa manualmente a API publicada pela pipeline de CI/CD.
rem O Swagger abre automaticamente em http://localhost:8080/swagger.

cd /d "%~dp0"

set "ASPNETCORE_ENVIRONMENT=Development"
set "ASPNETCORE_URLS=http://localhost:8080"

dotnet Payvelion.dll
