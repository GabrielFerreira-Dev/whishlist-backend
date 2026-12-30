> **Nota:** este material de estudo descreve a primeira versão (dois serviços com MongoDB). O código atual segue o escopo de [`docs/MVP.md`](../MVP.md); a versão antiga continua no histórico do git.

# Clean Architecture neste projeto

## A regra de dependência

Clean Architecture (Robert C. Martin) organiza o código em camadas concêntricas. A única regra
que importa de verdade é: **código de uma camada só pode depender de camadas mais internas, nunca
o contrário.** As setas de dependência sempre apontam para dentro.

```
┌─────────────────────────────────────────────────┐
│ Api            (ASP.NET Core, controllers, DI)   │  ← mais externa
│  ┌─────────────────────────────────────────────┐ │
│  │ Infrastructure  (MongoDB, BCrypt, JWT)       │ │
│  │  ┌───────────────────────────────────────┐  │ │
│  │  │ Application  (Commands/Queries)        │  │ │
│  │  │  ┌─────────────────────────────────┐  │  │ │
│  │  │  │ Domain (Entities, VOs, regras)  │  │  │ │  ← mais interna
│  │  │  └─────────────────────────────────┘  │  │ │
│  │  └───────────────────────────────────────┘  │ │
│  └─────────────────────────────────────────────┘ │
└─────────────────────────────────────────────────┘
```

Neste repositório isso não é "só uma convenção de pastas" — é uma regra que **o compilador
aplica**, porque cada camada é um `.csproj` separado com `ProjectReference` só na direção
permitida:

| Projeto | Pode referenciar | Não pode referenciar |
| --- | --- | --- |
| [`Knowletter.Core.Domain`](../../src/core/domain/Knowletter.Core.Domain.csproj) | `Knowletter.SharedKernel` | Application, Infrastructure, Api, MongoDB.Driver |
| [`Knowletter.Core.Application`](../../src/core/application/Knowletter.Core.Application.csproj) | Domain | Infrastructure, Api, MongoDB.Driver |
| [`Knowletter.Core.Infrastructure`](../../src/core/infrastructure/Knowletter.Core.Infrastructure.csproj) | Domain, Application | Api |
| [`Knowletter.Core.Api`](../../src/core/api/Knowletter.Core.Api.csproj) | todos os anteriores | — (é a borda) |

O mesmo vale para o par `Knowletter.Auth.*`. Repare que **Domain não tem nenhum pacote NuGet
além do SharedKernel** — abra [`Knowletter.Core.Domain.csproj`](../../src/core/domain/Knowletter.Core.Domain.csproj)
e confira: zero `MongoDB.Driver`, zero `Microsoft.AspNetCore.*`. Isso não é acidente, é a prova de
que a regra está sendo seguida: o coração do sistema (as regras de negócio) não sabe que existe
banco de dados, nem HTTP, nem JSON.

## O que cada camada sabe (e o que ela NÃO pode saber)

### Domain (`src/{auth,core}/domain`)
- Sabe: as regras de negócio puras. Entities (`User`, `Wishlist`, `Item`, `Person`), Value Objects
  (`EmailAddress`, `Money`), interfaces de repositório (`IUserRepository`, `IWishlistRepository`).
- NÃO sabe: que existe MongoDB, HTTP, JSON, JWT, BCrypt. Não sabe nem que existe "Application" —
  ele é consumido, nunca consome.
- Exemplo: [`Wishlist.cs`](../../src/core/domain/Wishlist.cs) lança `DomainException` quando o
  nome é vazio — não existe um `try/catch` de MongoDB ali dentro.

### Application (`src/{auth,core}/application`)
- Sabe: orquestrar um caso de uso (ex.: "registrar um usuário" = validar senha, checar duplicidade,
  chamar o Domain, salvar). Define **portas** (interfaces) para tudo que precisa do mundo externo:
  [`IPasswordHasher`](../../src/auth/application/IPasswordHasher.cs),
  [`ITokenService`](../../src/auth/application/ITokenService.cs).
- NÃO sabe: que a senha é hasheada com BCrypt especificamente, nem que o token é assinado com
  HMAC-SHA256. Isso é decisão de Infrastructure.
- Exemplo: [`RegisterUserCommand.cs`](../../src/auth/application/RegisterUserCommand.cs) recebe
  `IPasswordHasher` no construtor — não instancia `BCrypt.Net.BCrypt` diretamente.

### Infrastructure (`src/{auth,core}/infrastructure`)
- Sabe: como implementar as portas da Application com tecnologia real — MongoDB
  ([`UserRepository.cs`](../../src/auth/infrastructure/UserRepository.cs)), BCrypt
  ([`BCryptPasswordHasher.cs`](../../src/auth/infrastructure/BCryptPasswordHasher.cs)), JWT
  ([`JwtAccessTokenService.cs`](../../src/auth/infrastructure/JwtAccessTokenService.cs)).
- É aqui (não no Domain) que mora o mapeamento de persistência
  ([`UserPersistenceConfiguration.cs`](../../src/auth/infrastructure/UserPersistenceConfiguration.cs)) —
  o `User` não tem um único atributo `[BsonElement]`.

### Api (`src/{auth,core}/api`)
- Sabe: HTTP. Controllers traduzem request → Command/Query, chamam o handler certo, traduzem
  `Result` → status HTTP (via
  [`ResultActionResultExtensions`](../../src/sharedkernel/ResultActionResultExtensions.cs)).
- É o **composition root**: o único lugar que conhece Infrastructure diretamente, porque é quem
  monta a árvore de injeção de dependência em `Program.cs`
  ([exemplo](../../src/auth/api/Program.cs)). Controllers, porém, só injetam tipos de Application
  (ex.: `RegisterUserCommandHandler`) — nunca `UserRepository` diretamente.

## Por que passar por tudo isso?

O ganho não é estético — é estrutural:

1. **Testabilidade sem infraestrutura**: [`Knowletter.Auth.Tests`](../../tests/Knowletter.Auth.Tests)
   e [`Knowletter.Core.Tests`](../../tests/Knowletter.Core.Tests) testam Domain e Application sem
   subir um MongoDB, sem mocking framework — só uma implementação fake da interface de repositório
   ([`FakeUserRepository.cs`](../../tests/Knowletter.Auth.Tests/FakeUserRepository.cs)). Isso só é
   possível porque Application depende de uma abstração, não da implementação concreta.
2. **Trocar tecnologia sem tocar regra de negócio**: trocar MongoDB por Postgres significaria
   reescrever só a pasta `infrastructure/` de cada serviço — Domain e Application ficam intocados.
3. **Onde uma regra de negócio mora nunca é ambíguo**: se é uma regra ("wishlist precisa ter
   nome"), está no Domain. Se é orquestração ("carregar, validar duplicidade, salvar"), está na
   Application. Sem essa separação, esse tipo de lógica tende a se espalhar por controllers.

## Onde isso "dói" um pouco (e por quê vale a pena)

Cada camada tem seu próprio conjunto de tipos parecidos: `RegisterRequest` (Api) →
`RegisterUserCommand` (Application) → `User` (Domain) → `UserProfileResult` (Application) →
`UserResponse` (Api). É mapeamento repetitivo de propósito — é o preço de cada camada não vazar
detalhe para a outra. Ver [`04-tour-pratico.md`](04-tour-pratico.md) para o fluxo completo de uma
requisição.
