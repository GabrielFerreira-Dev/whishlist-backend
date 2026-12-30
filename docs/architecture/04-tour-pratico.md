> **Nota:** este material de estudo descreve a primeira versão (dois serviços com MongoDB). O código atual segue o escopo de [`docs/MVP.md`](../MVP.md); a versão antiga continua no histórico do git.

# Tour prático: por onde começar

## Diagrama de dependências

```mermaid
graph TD
    subgraph Auth
        AuthApi["Knowletter.Auth.Api"] --> AuthInfra["Knowletter.Auth.Infrastructure"]
        AuthApi --> AuthApp["Knowletter.Auth.Application"]
        AuthInfra --> AuthApp
        AuthInfra --> AuthDomain["Knowletter.Auth.Domain"]
        AuthApp --> AuthDomain
    end

    subgraph Core
        CoreApi["Knowletter.Core.Api"] --> CoreInfra["Knowletter.Core.Infrastructure"]
        CoreApi --> CoreApp["Knowletter.Core.Application"]
        CoreInfra --> CoreApp
        CoreInfra --> CoreDomain["Knowletter.Core.Domain"]
        CoreApp --> CoreDomain
    end

    AuthDomain --> Shared["Knowletter.SharedKernel"]
    CoreDomain --> Shared
    AuthApi --> Shared
    CoreApi --> Shared

    Client["Cliente HTTP"] --> AuthApi
    Client --> CoreApi
    CoreApi -. "valida JWT emitido por" .-> AuthApi
```

Note que **não há seta entre `Core.Api` e `Auth.Api`** — o Core valida o JWT localmente (mesma
chave/issuer/audience via `JwtSettings`), sem nenhuma chamada HTTP entre os dois serviços em tempo
de requisição. A linha pontilhada no diagrama é só uma relação lógica (o token que um emite, o
outro entende), não uma dependência de runtime.

## O caminho de uma requisição: `POST /api/wishlist`

1. **[`WishlistController.CreateWishlist`](../../src/core/api/Controllers/WishlistController.cs)**
   recebe o `CreateWishlistRequest` (Api DTO), lê o `sub` do JWT (dono é sempre o usuário
   autenticado, nunca um valor arbitrário do corpo da requisição), monta um
   `CreateWishlistCommand` (Application DTO).
2. **[`CreateWishlistCommandHandler`](../../src/core/application/CreateWishlistCommand.cs)**
   chama `Wishlist.Create(...)` (Domain) dentro de um `try/catch` de `DomainException`, e se der
   certo, pede para `IWishlistRepository` (interface de Domain) persistir.
3. **[`Wishlist.Create`](../../src/core/domain/Wishlist.cs)** valida a regra ("nome não pode ser
   vazio"), cria o objeto e registra um `WishlistCreatedDomainEvent`.
4. **[`WishlistRepository`](../../src/core/infrastructure/WishlistRepository.cs)** (Infrastructure)
   serializa o agregado inteiro (incluindo a lista de itens, hoje vazia) num documento MongoDB.
5. De volta no controller, o `Result<WishlistResult>` é mapeado para `WishlistResponse` (Api DTO) e
   devolvido como `201 Created`.

Cada seta desse fluxo cruza exatamente uma fronteira de camada — é assim que se confirma, lendo o
código, que a regra de dependência está sendo seguida.

## "Quero adicionar uma feature: por onde começo?"

Regra geral: **de dentro para fora**. Comece pelo Domain, termine na Api.

### Exemplo: adicionar a possibilidade de "curtir" um Item

1. **Domain primeiro.** `Item` ganha um jeito de registrar curtidas (ou uma nova Entity filha, se
   fizer sentido guardar quem curtiu). A regra de negócio ("não pode curtir duas vezes",
   "só usuário autenticado pode curtir") mora aqui, como método de `Wishlist` ou `Item` — nunca no
   controller. Escreva o teste de Domain (ver
   [`WishlistTests.cs`](../../tests/Knowletter.Core.Tests/WishlistTests.cs) como referência) antes
   de mexer em qualquer outra camada — se a regra não faz sentido isolada, sem web, sem banco, ela
   não devia depender de nenhuma das duas para ser validada.
2. **Application.** Um novo `LikeItemCommand` + `LikeItemCommandHandler`, carregando a Wishlist,
   chamando o método novo, salvando de volta. Se o repositório precisar de um método novo, adicione
   na interface (`IWishlistRepository`, em Domain) — a interface é definida por quem consome
   (Application), implementada por quem sabe fazer (Infrastructure).
3. **Infrastructure.** Só mexe aqui se a interface do repositório mudou (novo método) ou se o
   mapeamento de persistência precisa de ajuste (novo campo).
4. **Api.** Novo endpoint no `ItemController`, um novo par de DTOs se a forma HTTP for diferente do
   `ItemResult` que já existe.
5. **Documentação.** Se a feature introduzir um conceito novo de domínio (ex.: um Value Object ou
   uma regra de agregado interessante), vale registrar em
   [`03-ddd.md`](03-ddd.md) — é assim que este conjunto de documentos deveria crescer junto com o
   código.

## Extensões naturais deste projeto (para continuar estudando)

- **Contribuidores de wishlist** (múltiplas pessoas contribuindo para o mesmo item) — ver a nota
  final de [`03-ddd.md`](03-ddd.md) sobre por que isso deveria ser modelado como Entity filha de
  `Wishlist`, não como agregado separado.
- **MediatR** — hoje os handlers são injetados diretamente nos controllers
  (`AddScoped<CreateWishlistCommandHandler>()` + injeção no construtor). Um projeto maior costuma
  trocar isso por um `IMediator` genérico que resolve o handler certo em runtime — o ganho é menos
  código repetitivo no `Program.cs`; o custo é perder o Ctrl+Click direto do controller até o
  handler. Comparar as duas abordagens de propósito é um bom exercício.
- **Consumir Domain Events de verdade** — hoje `WishlistCreatedDomainEvent` etc. são só
  registrados, nunca despachados. Um próximo passo natural é um `IDomainEventDispatcher` chamado
  depois de `UpdateAsync`/`AddAsync` no repositório, publicando para um outbox ou um message bus.
- **FluentValidation** — as validações de formato/tamanho hoje são guard clauses manuais em
  Domain/Application. Para uma API com muitos campos, uma biblioteca de validação declarativa reduz
  boilerplate — o trade-off é mais uma dependência e "mágica" de reflection.
