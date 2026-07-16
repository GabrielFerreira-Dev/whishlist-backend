# Knowletter

Aplicação de wishlists dividida em dois microsserviços .NET 10, cada um com seu próprio banco
MongoDB, estruturados com Clean Architecture + DDD + SOLID como material de estudo. Veja
[`docs/architecture/`](docs/architecture/01-clean-architecture.md) para a documentação
aprofundada de cada conceito, com exemplos reais deste código.

## Arquitetura

```
some-knowledge.sln
src/
  sharedkernel/                    Knowletter.SharedKernel   - blocos técnicos (Entity, ValueObject, Result, ...)
  auth/
    domain/                        Knowletter.Auth.Domain         - User, RefreshToken, EmailAddress, UserId
    application/                   Knowletter.Auth.Application     - Commands/Queries (register/login/refresh/...)
    infrastructure/                Knowletter.Auth.Infrastructure  - Mongo, BCrypt, JWT
    api/                           Knowletter.Auth.Api             - porta 5001, banco knowletter_auth
  core/
    domain/                        Knowletter.Core.Domain          - Wishlist (Aggregate Root), Item, Person
    application/                   Knowletter.Core.Application      - Commands/Queries
    infrastructure/                Knowletter.Core.Infrastructure   - Mongo
    api/                           Knowletter.Core.Api              - porta 5002, banco knowletter_core
tests/
  Knowletter.Auth.Tests/           testes de Domain + Application do Auth (sem Mongo, sem mocks)
  Knowletter.Core.Tests/           testes de Domain + Application do Core
docs/architecture/                 documentação de estudo (Clean Architecture, SOLID, DDD)
```

- **Knowletter.Auth** só prova identidade: registro, login, refresh e revogação de tokens. Emite um JWT com `sub`/`email`/`name`.
- **Knowletter.Core** valida esse JWT (mesma chave/issuer/audience) e decide autorização de recurso: `[RequireWishlistOwner]` compara o `sub` do token com `Wishlist.OwnerId`. Não há chamada HTTP entre os dois serviços — a validação do token é local e stateless.
- `Wishlist` é um Aggregate Root de verdade: `Item` não tem repositório nem endpoint próprio, só existe através de métodos da `Wishlist` (`AddItem`, `UpdateItem`, `RemoveItem`). Ver [`docs/architecture/03-ddd.md`](docs/architecture/03-ddd.md).

## Subindo o ambiente

```powershell
docker-compose up -d                # sobe o MongoDB em :27018 (+ Mongo Express em http://localhost:8081)
dotnet run --project src/auth/api   # http://localhost:5001/swagger
dotnet run --project src/core/api   # http://localhost:5002/swagger
```

```powershell
dotnet test   # roda Knowletter.Auth.Tests e Knowletter.Core.Tests (Domain + Application, sem infra real)
```

## Auth (`http://localhost:5001/api/auth`)

| Método | Rota | Descrição |
| --- | --- | --- |
| POST | `/register` | Cria um usuário (nome, email, senha) |
| POST | `/login` | Retorna access token + refresh token |
| POST | `/refresh` | Rotaciona o refresh token |
| POST | `/logout` | Revoga o refresh token informado |
| GET | `/me` | Perfil do usuário autenticado (`Authorization: Bearer <token>`) |

## Core (`http://localhost:5002/api`)

| Método | Rota | Autorização |
| --- | --- | --- |
| GET | `/wishlist/{id}` | pública |
| GET | `/wishlists/{wishlistId}/item` | pública |
| POST | `/wishlist` | autenticado (dono = usuário do token) |
| PUT/DELETE | `/wishlist/{id}` | só o dono da wishlist |
| POST/PUT/DELETE | `/wishlists/{wishlistId}/item/...` | só o dono da wishlist |
| CRUD `/person` | autenticado |

## Rodando, debugando e testando no dia a dia

Ver [`docs/GUIA-DE-DESENVOLVIMENTO.md`](docs/GUIA-DE-DESENVOLVIMENTO.md): ordem de subida dos
serviços, como debugar (VS Code/Visual Studio/`dotnet watch`) e a coleção do Postman pronta em
[`docs/postman/Knowletter.postman_collection.json`](docs/postman/Knowletter.postman_collection.json).

## Testando rapidamente (curl)

```bash
curl -X POST http://localhost:5001/api/auth/register -H "Content-Type: application/json" \
  -d '{"name":"Ana","email":"ana@example.com","password":"senha123","passwordConfirmation":"senha123"}'

curl -X POST http://localhost:5001/api/auth/login -H "Content-Type: application/json" \
  -d '{"email":"ana@example.com","password":"senha123"}'
# copie o accessToken retornado

curl -X POST http://localhost:5002/api/wishlist -H "Content-Type: application/json" \
  -H "Authorization: Bearer <accessToken>" -d '{"name":"Aniversário"}'
```

## Para estudar

- [`docs/architecture/01-clean-architecture.md`](docs/architecture/01-clean-architecture.md) — a regra de dependência, o que cada camada pode/não pode conhecer.
- [`docs/architecture/02-solid.md`](docs/architecture/02-solid.md) — cada princípio SOLID com exemplo real do código.
- [`docs/architecture/03-ddd.md`](docs/architecture/03-ddd.md) — Entity vs Value Object, Aggregate Root, Domain Events, Bounded Contexts.
- [`docs/architecture/04-tour-pratico.md`](docs/architecture/04-tour-pratico.md) — diagrama de dependências e "por onde começar" para adicionar uma feature.
