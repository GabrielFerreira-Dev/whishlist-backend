> **Nota:** este material de estudo descreve a primeira versão (dois serviços com MongoDB). O código atual segue o escopo de [`docs/MVP.md`](../MVP.md); a versão antiga continua no histórico do git.

# SOLID neste projeto

Cada letra com um exemplo real do código — não a definição de livro-texto.

## S — Single Responsibility Principle

> Uma classe deve ter um único motivo para mudar.

Compare o [`WishlistController`](../../src/core/api/Controllers/WishlistController.cs) de hoje com
a versão anterior à refatoração: antes, o controller validava regra de negócio, montava a resposta
E falava com o repositório, tudo na mesma classe. Hoje cada responsabilidade tem uma casa:

- `WishlistController` — só traduz HTTP ↔ Command/Query (nenhuma regra de negócio).
- [`CreateWishlistCommandHandler`](../../src/core/application/CreateWishlistCommand.cs) — só
  orquestra o caso de uso "criar wishlist".
- [`Wishlist.Create(...)`](../../src/core/domain/Wishlist.cs) — só garante que a regra ("nome não
  pode ser vazio") é respeitada.
- [`WishlistRepository`](../../src/core/infrastructure/WishlistRepository.cs) — só sabe salvar/ler
  do MongoDB.

Motivo para mudar cada uma: mudou a rota HTTP → mexe no controller. Mudou a regra de negócio →
mexe no Domain. Mudou o banco → mexe na Infrastructure. Uma mudança nunca obriga a mexer nas
quatro ao mesmo tempo.

## O — Open/Closed Principle

> Aberto para extensão, fechado para modificação.

[`Result`](../../src/sharedkernel/Result.cs) tem um `ResultErrorType` (`Validation`, `NotFound`,
`Conflict`, `Unauthorized`, `Forbidden`). O mapeamento para status HTTP mora em UM lugar só —
[`ResultActionResultExtensions.ToProblem`](../../src/sharedkernel/ResultActionResultExtensions.cs).
Se amanhã surgir um novo tipo de erro (ex.: `RateLimited` → 429), você adiciona um valor no enum e
uma linha no `switch` — **nenhum controller existente precisa mudar**. Compare com a alternativa
ingênua (cada controller decidindo status HTTP na mão a partir do texto da exception): qualquer
novo tipo de erro exigiria tocar em todo controller que trata aquele erro.

## L — Liskov Substitution Principle

> Uma subclasse deve poder substituir sua superclasse sem quebrar o comportamento esperado.

Todo Value Object herda de [`ValueObject`](../../src/sharedkernel/ValueObject.cs) e implementa
`GetEqualityComponents()`. Isso garante que **qualquer** VO (`EmailAddress`, `Money`) se comporta
de forma consistente com igualdade estrutural — `a == b` sempre significa "mesmos valores", nunca
"mesma referência de objeto", em nenhuma parte do código. Um teste que usa `Assert.Equal` num VO
([`MoneyTests.cs`](../../tests/Knowletter.Core.Tests/MoneyTests.cs)) funciona igual não importa
qual VO específico esteja sendo comparado — a base garante o contrato.

## I — Interface Segregation Principle

> Prefira várias interfaces pequenas e específicas a uma grande e genérica.

[`IPasswordHasher`](../../src/auth/application/IPasswordHasher.cs) só tem `Hash` e `Verify`.
[`ITokenService`](../../src/auth/application/ITokenService.cs) só tem geração de token. Não existe
um `IAuthInfrastructure` gigante misturando os dois — cada handler da Application injeta só o que
realmente usa. `RegisterUserCommandHandler` injeta `IPasswordHasher` mas não `ITokenService`
(registro não emite token); `LoginCommandHandler` injeta os dois porque realmente precisa dos dois.

## D — Dependency Inversion Principle

> Módulos de alto nível não devem depender de módulos de baixo nível — ambos devem depender de
> abstrações.

Este é o princípio que mais aparece no projeto, porque é o que sustenta toda a Clean Architecture:

- `RegisterUserCommandHandler` (alto nível: regra de negócio de registro) depende de
  `IPasswordHasher` (abstração), não de `BCryptPasswordHasher` (baixo nível, concreto). Quem decide
  qual implementação usar é o composition root
  ([`Program.cs`](../../src/auth/api/Program.cs), `AddScoped<IPasswordHasher, BCryptPasswordHasher>`).
- A prova de que isso realmente funciona:
  [`RegisterUserCommandHandlerTests.cs`](../../tests/Knowletter.Auth.Tests/RegisterUserCommandHandlerTests.cs)
  testa o handler passando um
  [`FakePasswordHasher`](../../tests/Knowletter.Auth.Tests/FakeUserRepository.cs) — nenhuma
  chamada real a BCrypt, nenhum Mongo rodando, e o teste roda em milissegundos.

## Um padrão extra que também é sobre DIP/OCP: Result em vez de exception para erro esperado

Antes desta refatoração, erros de negócio (senha errada, e-mail duplicado, wishlist inexistente)
eram `throw` de exceptions capturadas por um middleware genérico — funciona, mas mistura "fluxo de
controle esperado" com "erro de programação real". Agora, [`Result`/`Result<T>`](../../src/sharedkernel/Result.cs)
representa explicitamente "essa operação pode falhar de um jeito conhecido" no **tipo de retorno**
do handler — dá pra ver isso sem ler o corpo do método. `DomainException` continua existindo, mas
só para invariantes de Domain (guard clauses); a Application a captura e converte em
`Result.Failure`. O middleware de exceção
([`ExceptionHandlingMiddlewareExtensions.cs`](../../src/sharedkernel/ExceptionHandlingMiddlewareExtensions.cs))
virou só uma rede de segurança para bug real (erro 500), não para regra de negócio.
