# Script para setup rapido do projeto Knowletter

Write-Host "Iniciando setup do Knowletter..." -ForegroundColor Green

# 1. Subir MongoDB
Write-Host "`nSubindo MongoDB com Docker..." -ForegroundColor Cyan
docker-compose up -d

# Aguardar MongoDB iniciar
Write-Host "`nAguardando MongoDB iniciar (30 segundos)..." -ForegroundColor Yellow
Start-Sleep -Seconds 30

# 2. Restaurar pacotes e compilar a solucao (Knowletter.Shared, Knowletter.Auth, Knowletter.Core)
Write-Host "`nRestaurando pacotes NuGet..." -ForegroundColor Cyan
dotnet restore

Write-Host "`nCompilando solucao..." -ForegroundColor Cyan
dotnet build

Write-Host "`nSetup concluido com sucesso!" -ForegroundColor Green
Write-Host "`nProximos passos:" -ForegroundColor Yellow
Write-Host "1. Execute em terminais separados:" -ForegroundColor White
Write-Host "   dotnet run --project src/auth/api" -ForegroundColor White
Write-Host "   dotnet run --project src/core/api" -ForegroundColor White
Write-Host "2. Acesse: http://localhost:5001/swagger (Auth) e http://localhost:5002/swagger (Core)" -ForegroundColor White
Write-Host "3. Visualize dados em: http://localhost:8081" -ForegroundColor White

Write-Host "`nPara parar MongoDB, execute: docker-compose down" -ForegroundColor Gray
