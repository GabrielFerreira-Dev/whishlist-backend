> **Nota:** este material de estudo descreve a primeira versão (dois serviços com MongoDB). O código atual segue o escopo de [`docs/MVP.md`](../MVP.md); a versão antiga continua no histórico do git.

# Domain-Driven Design neste projeto

## Bounded Contexts: por que dois microsserviços

Um *bounded context* é uma fronteira dentro da qual um modelo e uma linguagem têm um significado
único e consistente. Este projeto tem dois:

- **Auth** — o contexto de identidade. Aqui, "User" significa uma conta com senha e sessão.
- **Core** — o contexto de wishlists. Aqui, "User" não existe como entidade — só como uma
  referência por Id (`UserId`) a "o dono de uma wishlist, seja lá quem for".

Isso é o motivo de `EmailAddress` existir **duas vezes** no código
([`src/auth/domain/EmailAddress.cs`](../../src/auth/domain/EmailAddress.cs) e
[`src/core/domain/EmailAddress.cs`](../../src/core/domain/EmailAddress.cs)) em vez de morar no
`SharedKernel`. Não é duplicação por descuido: bounded contexts diferentes não devem compartilhar
*modelo de domínio*, porque o dia que a regra de validação de e-mail precisar mudar só para Auth
(ex.: bloquear domínios descartáveis no cadastro), a mudança em Core não deveria ser afetada — e
vice-versa. O `SharedKernel` só compartilha **blocos técnicos** (`Entity<TId>`, `ValueObject`,
`Result`) que não carregam nenhum conhecimento de negócio.

## Entity vs. Value Object

- **Entity**: tem identidade própria que persiste ao longo do tempo, mesmo que os atributos mudem.
  `User` (Auth) e `Wishlist`/`Item`/`Person` (Core) são Entities — cada uma tem um `Id` e dois
  `Wishlist`s com o mesmo nome ainda são wishlists diferentes.
- **Value Object**: não tem identidade — é definido inteiramente pelo valor. Dois
  `EmailAddress.Create("ana@x.com")` são **iguais**, não "duas instâncias parecidas". Ver
  [`ValueObject.cs`](../../src/sharedkernel/ValueObject.cs): a igualdade é estrutural
  (`GetEqualityComponents()`), não por referência.

Neste projeto os VOs usados são, de propósito, poucos e com motivo claro — não é "todo string vira
VO":
- [`EmailAddress`](../../src/core/domain/EmailAddress.cs) — porque "e-mail válido" é uma regra que
  se repete em vários lugares (`Person`, `User`) e merece um único ponto de validação.
- [`Money`](../../src/core/domain/Money.cs) — porque preço não é só um número: é
  quantidade + moeda, e "preço negativo" é uma regra que não devia poder ser expressa no tipo.
- Ids fortes (`WishlistId`, `ItemId`, `PersonId`, `UserId` — ver
  [`StrongIds.cs`](../../src/core/domain/StrongIds.cs)) — para o compilador impedir passar um
  `ItemId` onde se espera um `WishlistId`. Sem isso, os dois são só `Guid`, e o compilador não vê
  diferença nenhuma entre eles.

## Aggregate Root: a regra mais importante desta refatoração

Antes desta reestruturação, `Item` tinha seu próprio repositório (`IItemRepository`) e endpoints
próprios (`POST/PUT/DELETE /api/items/{id}`), completamente independentes de `Wishlist`. Isso é o
erro de modelagem que a regra de **Aggregate Root** existe para evitar: se dois clientes podem
mudar um Item ao mesmo tempo sem a Wishlist "saber", não existe nenhum jeito de garantir uma
invariante que envolva os dois juntos (por exemplo, "uma wishlist não pode ter mais de N itens", ou
qualquer regra futura que dependa do conjunto).

Depois da refatoração, [`Wishlist`](../../src/core/domain/Wishlist.cs) é o Aggregate Root e
[`Item`](../../src/core/domain/Item.cs) é uma Entity filha **sem repositório próprio**. Repare no
`Item.cs`: o construtor e os métodos de mutação (`Create`, `UpdateDetails`, `MarkAsPurchased`) são
`internal` — o compilador impede qualquer código fora do assembly `Knowletter.Core.Domain` (ou
seja, fora da própria `Wishlist`) de instanciar ou mudar um `Item` diretamente. Isso não é
convenção documentada esperando ser respeitada — é **imposto pelo compilador**.

O fluxo real (ver [`AddItemCommandHandler`](../../src/core/application/AddItemCommand.cs)):
1. Carrega a `Wishlist` inteira via `IWishlistRepository.GetByIdAsync`.
2. Chama `wishlist.AddItem(...)` — é a própria Wishlist que cria o Item internamente.
3. Salva a `Wishlist` inteira de volta via `IWishlistRepository.UpdateAsync`.

Nunca existe um "salvar só o item". Isso também resolveu uma inconsistência real que existia antes:
`Wishlist.Items` era uma lista sempre vazia (nunca populada), enquanto os itens de verdade viviam
numa coleção Mongo `items` separada. Hoje o item mora fisicamente dentro do documento da wishlist
(ver [`WishlistPersistenceConfiguration.cs`](../../src/core/infrastructure/WishlistPersistenceConfiguration.cs),
`cm.MapField("_items")`), porque é isso que "agregado" quer dizer: uma unidade de consistência que
é lida e escrita como um todo.

`Person` continua sendo seu próprio Aggregate Root (tem repositório próprio) porque não tem nenhum
filho — é simples, mas a regra "tem repositório = é um Aggregate Root" continua valendo.

## Domain Events

[`WishlistCreatedDomainEvent`, `ItemAddedToWishlistDomainEvent`, `ItemPurchasedDomainEvent`](../../src/core/domain/WishlistDomainEvents.cs)
são registrados via `AddDomainEvent(...)` (herdado de
[`AggregateRoot<TId>`](../../src/sharedkernel/AggregateRoot.cs)) sempre que algo relevante do
ponto de vista do negócio acontece. Neste projeto eles ainda não disparam nada externamente (não
há um message bus configurado) — eles existem para deixar explícito, no próprio código de domínio,
"isso é um fato que aconteceu e pode interessar a outras partes do sistema no futuro" (enviar um
e-mail quando um item é comprado, notificar outro bounded context, etc.). É um dos pontos naturais
de extensão do projeto — ver [`04-tour-pratico.md`](04-tour-pratico.md).

Um detalhe de infraestrutura que vale registrar: a propriedade pública `DomainEvents` (para
`IReadOnlyCollection<IDomainEvent>`) precisa ser explicitamente **des-mapeada** do MongoDB
(`cm.UnmapProperty(w => w.DomainEvents)` em
[`WishlistPersistenceConfiguration.cs`](../../src/core/infrastructure/WishlistPersistenceConfiguration.cs)),
porque `IDomainEvent` é uma interface sem serializer registrado — sem esse unmap, salvar uma
Wishlist com eventos pendentes quebraria em runtime. É o tipo de detalhe que só aparece na prática,
não em diagrama.

## Repository: uma interface por Aggregate Root, nunca por Entity filha

`IWishlistRepository` e `IPersonRepository` (Domain) — não existe `IItemRepository`. Essa é a
tradução direta, em código, da regra de Aggregate Root do parágrafo acima: se `Item` não é
acessado de fora sozinho, não faz sentido ele ter um repositório.

## O que foi deliberadamente removido (YAGNI)

`ItemGroup`, `WishlistContributor` e `ItemContribution` existiam no código antes desta
refatoração, mas nunca tiveram repositório, serviço ou endpoint algum — eram modelos "esperando"
uma feature de contribuidores múltiplos por wishlist que nunca foi implementada. Um exemplo
"limpo" de DDD não devia carregar modelo morto: foram removidos. Se a feature de "várias pessoas
contribuindo para o mesmo item" for implementada no futuro, o lugar certo para isso é como Entities
filhas dentro do Aggregate `Wishlist` (do mesmo jeito que `Item` é hoje) — nunca como um agregado
separado com seu próprio repositório, porque a consistência ("quanto já foi contribuído para este
item") precisa ser garantida junto com o resto da wishlist.
