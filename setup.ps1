# Sobe o banco e prepara backend e frontend.
Write-Host "Subindo o PostgreSQL..." -ForegroundColor Cyan
docker compose up -d --wait

Write-Host "Compilando o backend..." -ForegroundColor Cyan
dotnet build

Write-Host "Instalando o frontend..." -ForegroundColor Cyan
npm ci --prefix web

Write-Host "`nPronto. Em dois terminais:" -ForegroundColor Green
Write-Host "  dotnet run --project src/Knowletter.Api    # http://localhost:5080/swagger"
Write-Host "  npm start --prefix web                     # http://localhost:4200"
