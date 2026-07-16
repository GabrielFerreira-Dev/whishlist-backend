# Guia de desenvolvimento: rodar, debugar e testar

Este guia é sobre o dia a dia de rodar o projeto — não sobre arquitetura (isso está em
[`docs/architecture/`](architecture/01-clean-architecture.md)). Aqui: o que subir, em que ordem,
como debugar e como mandar requisições sem escrever curl na mão.

## Pré-requisitos

- .NET 10 SDK (`dotnet --version` deve mostrar `10.x`)
- Docker Desktop rodando (para o MongoDB)
- Postman (ou Insomnia/Bruno — a coleção em [`docs/postman/`](postman/Knowletter.postman_collection.json) é um JSON padrão, importa em qualquer um)
- Opcional: `mongosh` instalado no host, se quiser inspecionar o banco direto pelo terminal em vez de só pelo Mongo Express

## Ordem de execução (isso importa, o build não)

**Compilar não tem ordem que você precise se preocupar.** `dotnet build some-knowledge.sln` (ou
abrir a solução na IDE) resolve a ordem sozinho, porque cada `.csproj` declara suas
`ProjectReference` e o MSBuild monta o grafo de compilação a partir disso — é literalmente a mesma
regra de dependência da Clean Architecture (ver [`01-clean-architecture.md`](architecture/01-clean-architecture.md))
refletida no jeito de compilar: `SharedKernel` compila primeiro porque ninguém depende dele sem que
ele já exista, depois `Domain`, depois `Application`, depois `Infrastructure`, depois `Api`. Você
nunca precisa rodar `dotnet build` pasta por pasta na ordem certa — só:

```powershell
dotnet build some-knowledge.sln
```

**Execução, por outro lado, tem uma ordem real**, porque são processos independentes que dependem
de infraestrutura estar de pé:

1. **MongoDB primeiro** (`docker-compose up -d`) — os dois serviços falham ao subir se não
   conseguirem conectar no banco deles.
2. **Auth.Api e Core.Api podem subir em qualquer ordem entre si** — não existe uma chamada HTTP de
   um para o outro no runtime (ver [`01-clean-architecture.md`](architecture/01-clean-architecture.md)
   sobre isso). Mas, **na prática**, você sempre vai querer o Auth de pé primeiro, porque é dele que
   sai o token JWT que você precisa para testar qualquer endpoint autenticado do Core.

```powershell
docker-compose up -d                # Mongo (:27018) + Mongo Express (:8081)
dotnet run --project src/auth/api   # http://localhost:5001 (deixe rodando)
dotnet run --project src/core/api   # http://localhost:5002 (outro terminal, deixe rodando)
```

Cada `dotnet run --project` compila o projeto pedido (e suas dependências, na ordem certa,
automaticamente) antes de rodar — não precisa de um `dotnet build` manual antes, mas rodar um build
completo primeiro ajuda a ver erro de compilação sem esperar o `dotnet run` de cada serviço.

## Como debugar

### Opção 1 — VS Code (mais rápido para os dois serviços juntos)

Este repo já tem [`'.vscode/launch.json'`](../.vscode/launch.json) configurado com uma
**configuração composta** que sobe os dois serviços em modo debug ao mesmo tempo:

1. Abra a pasta raiz do repo no VS Code.
2. Aba "Run and Debug" (`Ctrl+Shift+D`) → escolha **"Debug Auth + Core (os dois juntos)"** → `F5`.
3. Os dois processos sobem com o debugger anexado; breakpoint em qualquer camada (Domain,
   Application, Infrastructure, Api) funciona normalmente — dá pra colocar um breakpoint dentro de
   [`Wishlist.AddItem`](../src/core/domain/Wishlist.cs) e ver o agregado sendo montado em tempo
   real quando você chama o endpoint pelo Postman.
4. Se quiser debugar só um dos dois, use as configurações individuais ("Debug Auth.Api" / "Debug
   Core.Api") — o outro serviço você sobe por `dotnet run` num terminal separado.

Isso exige a extensão **C# Dev Kit** (ou a extensão C# do OmniSharp) instalada no VS Code.

### Opção 2 — Visual Studio

Botão direito na solução → **Configure Startup Projects** → "Multiple startup projects" → marque
`Knowletter.Auth.Api` e `Knowletter.Core.Api` como "Start" → `F5`. Os dois sobem com debug anexado,
cada um numa janela de console própria.

### Opção 3 — `dotnet watch` (hot reload, sem debugger anexado)

Útil quando você só quer ver o efeito de uma mudança rápido, sem parar para inspecionar variável:

```powershell
dotnet watch run --project src/auth/api
```

### Lendo o que está acontecendo sem debugger

- **Console do próprio serviço**: toda requisição loga método+rota (`info: Microsoft.Hosting...`).
  Um `Console.WriteLine` temporário num handler de Application é o jeito mais rápido de confirmar
  uma hipótese rápido sem montar um breakpoint — só lembre de tirar depois (isso mordeu a gente
  uma vez durante o desenvolvimento deste projeto: um bug de refresh token só apareceu com um
  `Console.WriteLine` temporário no meio do handler, porque o Result pattern não gera nenhum log de
  exception quando o "erro" é só um `Result.Failure` esperado).
- **Swagger UI**: `http://localhost:5001/swagger` e `http://localhost:5002/swagger` — dá pra montar
  e disparar uma requisição sem sair do navegador, incluindo o cadeado de "Authorize" para colar o
  Bearer token. Bom para um teste pontual; para um fluxo com várias chamadas em sequência (login →
  criar wishlist → adicionar item), o Postman é mais prático porque encadeia variáveis.
- **Mongo Express**: `http://localhost:8081` — navega pelas coleções (`users` no banco
  `knowletter_auth`, `wishlists`/`persons` no banco `knowletter_core`) e inspeciona o documento
  exatamente como ele foi persistido. Ótimo para confirmar se um campo foi salvo com o nome/formato
  esperado depois de mexer em um `BsonClassMap` (ver [`WishlistPersistenceConfiguration.cs`](../src/core/infrastructure/WishlistPersistenceConfiguration.cs)).
- **`mongosh` direto** (se tiver instalado no host), para uma consulta pontual sem abrir o navegador:
  ```powershell
  mongosh "mongodb://admin:password@localhost:27018/knowletter_core?authSource=admin" --eval "db.wishlists.find().pretty()"
  ```

## Como mandar requisições via Postman

1. Importe [`docs/postman/Knowletter.postman_collection.json`](postman/Knowletter.postman_collection.json)
   (Postman → *Import* → arraste o arquivo).
2. A coleção já vem com variáveis (`authBaseUrl=http://localhost:5001`,
   `coreBaseUrl=http://localhost:5002`, mais `accessToken`/`refreshToken`/`userId`/`wishlistId`/
   `itemId`/`personId` vazias) — não precisa criar um Environment separado, é tudo variável de
   coleção mesmo.
3. **Rode nesta ordem** (as requisições de Login/Register/Create já têm um script na aba *Tests*
   que salva o resultado automaticamente na variável certa — não precisa copiar/colar token nem id
   na mão):
   1. `Auth → Register` (uma vez só; se rodar de novo com o mesmo e-mail, dá 409 — é o esperado)
   2. `Auth → Login` → salva `accessToken`, `refreshToken` e `userId`
   3. `Core - Wishlist → Create Wishlist` → salva `wishlistId`
   4. `Core - Item → Add Item` → salva `itemId`
   5. Daqui pra frente, qualquer requisição da coleção (Get, Update, Delete, Me, Refresh...) já usa
      essas variáveis automaticamente.
4. Para testar a regra de autorização (só o dono edita), registre um segundo usuário
   (`Auth → Register` com outro e-mail, depois `Login`) — isso sobrescreve `accessToken` com o do
   segundo usuário. Chame `Core - Wishlist → Update Wishlist` com esse token: deve voltar `403`. Aí
   rode `Auth → Login` de novo com o primeiro e-mail para restaurar o token do dono.
5. `Core - Wishlist → Get Wishlist` e `Core - Item → Get Item`/`Get Wishlist Items` não têm
   `Authorization` — são as rotas públicas (funcionam mesmo sem rodar Login antes).

## Problemas comuns

- **`docker-compose up -d` funciona, mas os serviços não conseguem conectar no Mongo** — no
  Windows, é comum já existir um serviço nativo "MongoDB Server (MongoDB)" ocupando a porta 27017
  do host. Por isso o `docker-compose.yml` deste projeto mapeia o Mongo para `27018` — se você
  mudar essa porta, lembre de atualizar `MongoDB.ConnectionString` nos dois `appsettings.json`
  ([`src/auth/api/appsettings.json`](../src/auth/api/appsettings.json) e
  [`src/core/api/appsettings.json`](../src/core/api/appsettings.json)).
- **Login funciona no Auth, mas o Core responde 401 em rota autenticada** — confira se
  `JwtSettings.SecretKey`/`Issuer`/`Audience` são **idênticos** nos dois `appsettings.json`. O Core
  nunca fala com o Auth por HTTP (ver [`01-clean-architecture.md`](architecture/01-clean-architecture.md));
  ele só consegue validar o token se tiver a mesma chave de assinatura configurada.
- **`docker ps` retorna erro de pipe/engine** — o Docker Desktop não terminou de subir ainda;
  espere alguns segundos e tente de novo (no Windows, o ícone da bandeja para de "carregar" quando
  está pronto).
- **Erro de porta em uso ao rodar `dotnet run`** — outro processo já está escutando 5001/5002
  (provavelmente uma instância anterior do próprio serviço que você esqueceu de derrubar). Feche o
  terminal anterior ou finalize o processo `dotnet.exe` correspondente antes de rodar de novo.
