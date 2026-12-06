# JoaoTodoManager

API REST para gerenciamento de tarefas, construída com **.NET 10**, **ASP.NET Core Minimal APIs**, **Entity Framework Core** e **SQLite**.

## Descrição da solução

A API permite **criar, listar, consultar, editar, excluir e alterar o status** de tarefas. Cada tarefa possui:

| Campo | Tipo | Descrição |
|---|---|---|
| `id` | `Guid` | Identificador único (Guid versão 7), gerado pela aplicação |
| `title` | `string` | Obrigatório, até 100 caracteres |
| `description` | `string?` | Opcional, até 1000 caracteres |
| `createdAt` | `DateTime` | Data de criação, definida pela API em UTC |
| `status` | `enum` | `Pending` (Pendente), `InProgress` (Em Andamento) ou `Completed` (Concluída) |

Toda tarefa é criada com o status `Pending`, e o título e a descrição são gravados sem espaços nas pontas. A estrutura do banco é criada e versionada com **migrations** do EF Core, e a API é documentada e testável pelo **Swagger**.

## Tecnologias utilizadas

**API**

- .NET 10
- ASP.NET Core (Minimal APIs)
- Entity Framework Core 10 + SQLite
- OpenAPI (`Microsoft.AspNetCore.OpenApi`) + Swagger UI (`Swashbuckle.AspNetCore.SwaggerUI`)
- Validação nativa de Minimal APIs (DataAnnotations) com respostas em Problem Details

**Testes**

- xUnit v3
- Microsoft.Testing.Platform
- SQLite em memória
- Microsoft.Testing.Extensions.CodeCoverage (cobertura de código)

## Como executar o projeto

### Pré-requisitos

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- Ferramenta de linha de comando do EF Core:

```bash
dotnet tool install --global dotnet-ef
```

### Passo a passo

**1. Clonar o repositório**

```bash
git clone https://github.com/Lojlvenom/JoaoTodoManager.git
cd JoaoTodoManager
```

**2. Entrar na pasta da API e criar o banco de dados a partir das migrations**

```bash
cd src/JoaoTodoManager
dotnet ef database update
```

Esse comando cria o arquivo `todomanager.db` com a tabela `TodoItems`, dentro de `src/JoaoTodoManager`. O caminho do banco é definido na connection string `Default` do `appsettings.json` e é relativo à pasta de onde os comandos são executados.

**3. Executar a API**

Ainda dentro de `src/JoaoTodoManager`:

```bash
dotnet run
```

A API sobe em `http://localhost:5299`. Para usar HTTPS, execute `dotnet run --launch-profile https`, que também escuta em `https://localhost:7109`.

**4. Acessar o Swagger**

```
http://localhost:5299/swagger
```

O documento OpenAPI fica em `/openapi/v1.json`. O Swagger e o OpenAPI só são publicados no ambiente `Development`, que é o ambiente configurado nos perfis de execução (`Properties/launchSettings.json`).

## Testes

### Como executar

Na raiz do repositório:

```bash
dotnet test
```

Com relatório de cobertura de código:

```bash
dotnet test --coverage --coverage-output-format cobertura
```

### O que é testado

São **testes unitários**. Eles chamam os handlers de `TodoItemRoutes` diretamente, sem passar por HTTP, e verificam o retorno e o que foi gravado no banco. O foco está nas **regras de negócio**:

| Teste | Regra verificada |
|---|---|
| `FromEntity_MapsAllProperties` | A conversão da entidade para o `TodoItemDto` copia todos os campos |
| `CreateTodoItem_PersistsItemAndReturnsCreated` | Uma tarefa nasce com título e descrição sem espaços nas pontas, status `Pending`, data de criação e `Location` corretos, e é gravada no banco |
| `ListTodoItems_ReturnsItemsOrderedByCreatedAtDescending` | A listagem traz as tarefas mais recentes primeiro |
| `UpdateTodoItem_UpdatesTitleAndDescriptionOnly` | A edição altera título e descrição sem mexer no status e na data de criação |
| `UpdateTodoItemStatus_UpdatesStatusOnly` | A mudança de status não altera título e descrição |
| `DeleteTodoItem_RemovesOnlyThatItem` | A exclusão remove apenas a tarefa indicada |

Por não passarem pelo pipeline HTTP, estes testes **não cobrem** a validação (`400`), as respostas `404`, o formato do JSON e o mapeamento das rotas. Esses pontos ficam para testes de integração (ver [Melhorias futuras](#melhorias-futuras)).

O guia de como os testes foram configurados e escritos está em [`docs/GUIA-TESTES.md`](docs/GUIA-TESTES.md).

## Endpoints

| Método | Rota | Descrição | Respostas |
|---|---|---|---|
| `POST` | `/api/todos` | Criar uma tarefa | `201`, `400` |
| `GET` | `/api/todos` | Listar tarefas (mais recentes primeiro) | `200` |
| `GET` | `/api/todos/{id}` | Consultar uma tarefa | `200`, `404` |
| `PUT` | `/api/todos/{id}` | Editar título e descrição | `200`, `400`, `404` |
| `PATCH` | `/api/todos/{id}/status` | Alterar o status | `200`, `400`, `404` |
| `DELETE` | `/api/todos/{id}` | Excluir uma tarefa | `204`, `404` |

### Exemplo: criar uma tarefa

**Requisição**

```http
POST /api/todos
Content-Type: application/json

{
  "title": "Estudar EF Core",
  "description": "Ler sobre migrations"
}
```

**Resposta — `201 Created`** (com o header `Location: /api/todos/{id}`)

```json
{
  "id": "01a24c24-7575-7fa6-ba25-71f5f09a008e",
  "title": "Estudar EF Core",
  "description": "Ler sobre migrations",
  "createdAt": "2026-12-06T16:16:27.5102844Z",
  "status": "Pending"
}
```

### Exemplo: editar uma tarefa

```http
PUT /api/todos/{id}
Content-Type: application/json

{
  "title": "Estudar EF Core",
  "description": "Ler sobre migrations e relacionamentos"
}
```

O `PUT` substitui os dois campos editáveis: se `description` for omitida ou enviada como `null`, a descrição da tarefa é removida.

### Exemplo: alterar o status

```http
PATCH /api/todos/{id}/status
Content-Type: application/json

{
  "status": "InProgress"
}
```

### Exemplo: erro de validação — `400 Bad Request`

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Title": ["Title is required."]
  },
  "traceId": "00-c65c0f91affb9808af7a5ed8db72e6c6-9f46f33c8ee9625d-00"
}
```

| Situação | Resposta |
|---|---|
| `title` ausente, vazio ou só com espaços | `400` — `Title is required.` |
| `title` com mais de 100 caracteres | `400` — `Title must have at most 100 characters.` |
| `description` com mais de 1000 caracteres | `400` — `Description must have at most 1000 characters.` |
| `status` ausente no `PATCH` | `400` — `Status is required.` |
| `status` numérico fora do enum (ex.: `5`) | `400` — `Status must be Pending, InProgress or Completed.` |
| `status` com texto desconhecido (ex.: `"Done"`) | `400` — o JSON não pode ser convertido para o enum |
| `id` inexistente | `404` |
| `id` fora do formato Guid (ex.: `/api/todos/abc`) | `404` — a rota não corresponde |

## Estrutura do projeto

```
JoaoTodoManager/                              ← raiz do repositório
├── src/
│   └── JoaoTodoManager/                      ← projeto da API
│       ├── Data/
│       │   ├── AppDbContext.cs               ← conexão com o banco e configuração da tabela
│       │   └── Migrations/                   ← migrations do EF Core
│       ├── DTOs/
│       │   ├── CreateTodoItemDto.cs          ← entrada do POST
│       │   ├── UpdateTodoItemDto.cs          ← entrada do PUT
│       │   ├── UpdateTodoItemStatusDto.cs    ← entrada do PATCH
│       │   └── TodoItemDto.cs                ← saída de todos os endpoints
│       ├── Models/
│       │   ├── TodoItem.cs                   ← entidade (tabela TodoItems)
│       │   └── TodoItemStatus.cs             ← enum de status
│       ├── Routes/
│       │   └── TodoItemRoutes.cs             ← endpoints da API
│       ├── Properties/
│       │   └── launchSettings.json           ← perfis de execução (portas e ambiente)
│       ├── appsettings.json                  ← connection string do SQLite
│       ├── JoaoTodoManager.csproj            ← projeto da API
│       └── Program.cs                        ← configuração da aplicação
├── tests/
│   ├── Directory.Build.props                 ← pacotes e configurações comuns aos projetos de teste
│   └── JoaoTodoManager.UnitTests/            ← projeto de testes unitários
│       ├── Infrastructure/
│       │   └── SqliteInMemoryDatabase.cs     ← banco SQLite em memória, isolado por teste
│       ├── DTOs/
│       │   └── TodoItemDtoTests.cs           ← testes da conversão entidade → DTO
│       └── Routes/
│           └── TodoItemRoutesTests.cs        ← testes dos handlers das rotas
├── docs/
│   └── GUIA-TESTES.md                        ← guia de estudo dos testes
├── global.json                               ← versão do SDK e runner de testes
└── JoaoTodoManager.slnx                      ← solution com a API e os testes
```

| Pasta | Responsabilidade |
|---|---|
| `src/` | Código que vai para produção. Cada projeto da aplicação fica em uma subpasta própria |
| `tests/` | Projetos de teste, separados do código de produção |
| `Models` | Representa os dados do negócio. A entidade `TodoItem` é mapeada para a tabela `TodoItems` |
| `Data` | Acesso ao banco: o `AppDbContext`, as regras da tabela e as migrations |
| `DTOs` | Contratos da API: o que o cliente pode enviar (com validação) e o que recebe |
| `Routes` | Camada HTTP: recebe as requisições, aplica as regras e devolve o status code adequado |
| `Program.cs` | Registro de serviços (banco, JSON, validação, Problem Details, OpenAPI) e mapeamento das rotas |

## Decisões técnicas

**Minimal APIs em vez de Controllers**
Para uma API com um único recurso, Minimal APIs têm menos cerimônia. A separação que os controllers dariam foi mantida organizando as rotas em `Routes/`, com `MapGroup` e um método de extensão (`MapTodoItemRoutes`), deixando o `Program.cs` apenas com configuração.

**DTOs separados por direção**
A entidade do banco nunca é exposta diretamente. Cada operação de escrita tem seu DTO de entrada (`CreateTodoItemDto`, `UpdateTodoItemDto`, `UpdateTodoItemStatusDto`), e todas as respostas usam o `TodoItemDto`. Assim, o cliente não consegue enviar campos controlados pela API (`id`, `createdAt`, `status` na criação), e mudanças na tabela não vazam para a API sem decisão explícita.

**Records para DTOs, classes para entidades**
Os DTOs são contratos de dados imutáveis, e o `record` garante imutabilidade e igualdade por valor com pouco código. A entidade `TodoItem` é uma `class` porque tem identidade própria (`Id`) e precisa ser alterada pelo EF Core para gerar os `UPDATE`s.

**Validação nativa do .NET 10**
As regras de entrada ficam declaradas nos DTOs com DataAnnotations (`[Required]`, `[StringLength]`, `[EnumDataType]`). A validação nativa de Minimal APIs (`AddValidation`) recusa requisições inválidas com `400` antes de executar a rota, e os erros seguem o padrão **Problem Details** (`AddProblemDetails`). O status no DTO de alteração é anulável (`TodoItemStatus?`) para que a ausência do campo seja rejeitada, em vez de virar `Pending` silenciosamente. As mesmas regras de tamanho também estão no banco (`HasMaxLength`).

**Status salvo como texto**
O enum é persistido como `string` (`HasConversion<string>()`), deixando o banco legível e imune a mudanças na ordem dos valores do enum. Na API, o `JsonStringEnumConverter` faz o status trafegar como texto (`"Pending"`) em vez de número.

**Acesso a dados**
Consultas de leitura usam `AsNoTracking`, evitando o custo de rastreamento do EF Core. Operações de escrita buscam a entidade rastreada e deixam o `SaveChangesAsync` gerar o SQL. O `CancellationToken` da requisição é repassado ao banco, cancelando consultas quando o cliente desiste. Datas são sempre gravadas em UTC.

**Handlers `internal` para permitir os testes unitários**
Os handlers de `TodoItemRoutes` eram `private`, e um método `private` não pode ser chamado de outro projeto, como o de testes. Eles passaram a ser `internal`, e o `.csproj` da API libera o acesso apenas para o projeto de testes com `<InternalsVisibleTo Include="JoaoTodoManager.UnitTests" />`. Assim, os testes chamam os handlers diretamente, enquanto os métodos continuam invisíveis para qualquer outro código. 

**Testes unitários com SQLite em memória**
Os testes usam o próprio SQLite, mas em memória (`DataSource=:memory:`), em vez do provider `InMemory` do EF Core. O provider `InMemory` não é relacional e ignora restrições do banco, podendo deixar passar erros que o SQLite real acusaria. Cada teste cria seu próprio banco, garantindo isolamento, e as verificações leem os dados com um `DbContext` novo, para confirmar o que foi de fato gravado e não o que está em memória no EF Core.

**Testes focados em regras de negócio**
Os testes cobrem o que o código da aplicação decide (trim, status inicial, ordenação, o que cada operação preserva), sem repetir comportamentos já garantidos pelo framework. Cada comportamento é testado uma única vez, mantendo a suíte pequena e fácil de manter.

**Layout `src/` + `tests/`**
Com a adição dos testes, a API foi movida da raiz do repositório para `src/JoaoTodoManager`, e os testes ficam em `tests/`, como pastas irmãs. Antes, com a API na raiz, a pasta `tests/` ficava dentro da pasta do projeto da API, e como o `.csproj` compila por padrão todos os `.cs` das subpastas, a API precisava excluir os testes manualmente (`DefaultItemExcludes`). Com as pastas separadas, cada projeto enxerga apenas os próprios arquivos, sem configuração extra. O layout separa o código de produção do código de teste e permite adicionar novos projetos (testes de integração, bibliotecas compartilhadas) como novas subpastas de `src/` e `tests/`.

Na raiz ficam apenas os arquivos que valem para o repositório inteiro: a solution `JoaoTodoManager.slnx`, que agrupa a API e os testes, e o `global.json`, que habilita o **Microsoft.Testing.Platform**, exigido pelo xUnit v3 no `dotnet test` do .NET 10. A configuração comum aos projetos de teste fica em `tests/Directory.Build.props`.

### Padrões de projeto

**Aplicados diretamente no código**

| Padrão | Onde | Para quê |
|---|---|---|
| **DTO (Data Transfer Object)** | Pasta `DTOs/` | Separar o contrato da API da entidade do banco, controlando o que entra e o que sai |
| **Injeção de Dependência** | `AddDbContext` no `Program.cs` e parâmetros dos handlers | As rotas recebem o `AppDbContext` pronto, sem criá-lo. Isso desacopla o código da configuração do banco e permite que os testes passem um `AppDbContext` ligado ao SQLite em memória |
| **Static Factory Method** | `TodoItemDto.FromEntity` | Centralizar a conversão da entidade para o DTO de saída em um único método nomeado |
| **Separação de responsabilidades em camadas** | `Models`, `Data`, `DTOs`, `Routes` | Cada pasta tem uma responsabilidade única; uma mudança em uma camada não exige alterar as outras |
| **Code First com Migrations** | `Models/` + `Data/Migrations/` | O banco é derivado do código e evolui de forma versionada junto com ele |

Não foi criada uma camada própria de Repository sobre o EF Core: o `DbContext` e o `DbSet` já cumprem esse papel, e uma abstração extra adicionaria código sem benefício para o escopo atual.

## Versionamento

O desenvolvimento seguiu o **Git Flow**:

- `main`: versões estáveis
- `develop`: integração das funcionalidades
- `feature/*`: uma branch por funcionalidade

Cada funcionalidade foi registrada como uma **issue** no GitHub (com user story e critérios de aceite), implementada em sua branch e integrada à `develop` via **Pull Request**, fechando a issue automaticamente. As mensagens de commit seguem o padrão **Conventional Commits** (`feat:`, `chore:`).

## Melhorias futuras

- **Testes de integração** com `WebApplicationFactory`, cobrindo validação (`400`), `404`, formato do JSON e rotas, que os testes unitários não alcançam
- **Datas em UTC também nas leituras**: o SQLite não guarda o tipo da data, então o `createdAt` lido do banco (`GET`) sai sem o sufixo `Z`, enquanto a resposta do `POST` sai com `Z`. Um conversor no `AppDbContext` que marque as datas lidas como UTC deixaria as respostas consistentes
- **Camada de serviços**: extrair as regras de negócio das rotas para uma camada `Services`, deixando as rotas responsáveis apenas pelo HTTP
- **Data de atualização (`UpdatedAt`)**: campo preenchido automaticamente no `SaveChangesAsync` do `AppDbContext` para toda entidade modificada, adicionado por uma nova migration
- **Autenticação** com JWT, associando tarefas a usuários
- **Docker** e **CI com GitHub Actions** (build e testes a cada push)
- **Health checks** e logs estruturados
