# Knowletter

Listas de presentes para casamentos, aniversários e outros eventos. Escopo e regras em
[`docs/MVP.md`](docs/MVP.md).

- **Backend:** .NET 10, monólito modular, EF Core e PostgreSQL
- **Frontend:** Angular 22 e Angular Material (`web/`)

```
src/
  Knowletter.Domain          regras (usuário, evento, categoria, contribuição)
  Knowletter.Application     casos de uso
  Knowletter.Infrastructure  banco, JWT, e-mail, leitura da página do produto
  Knowletter.Api             HTTP
tests/
  Knowletter.UnitTests       regras, sem banco
  Knowletter.Api.Tests       fluxo da API com PostgreSQL real
web/                         Angular
```

## Rodando

Requisitos: .NET SDK 10, Node 22.22.3+ (ou 24.15+) e Docker.

```bash
docker compose up -d
```

```bash
dotnet run --project src/Knowletter.Api
```

```bash
cd web && npm ci && npm start
```

App em http://localhost:4200 e Swagger em http://localhost:5080/swagger.

Sem SMTP configurado, o link de recuperação de senha aparece no log da API.

```bash
dotnet test
```

Os testes da API precisam do PostgreSQL do `docker compose`.

Fluxo completo no navegador (com o banco no ar):

```bash
dotnet build src/Knowletter.Api
```

```bash
cd web && npx playwright install chromium && npx playwright test
```
