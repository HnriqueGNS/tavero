# Guia MVC + SPA — Tavero

Este é o guia da **versão MVC**: uma API ASP.NET Core com Controllers, Models
e Services, e o front em React (SPA). As regras de negócio são **as mesmas**
do guia DDD (`regras-de-negocio-domain.md`); o que muda é **onde cada regra
mora** no código.

Use os dois guias para treinar: faça cada versão num branch separado
(ex.: `treino/mvc` e `treino/ddd`) e compare.

**Marcações**

- **[RF-xxx]**: requisito da especificação de onde a regra vem.
- **[decidir]**: a especificação não define; o padrão sugerido é o mesmo da
  seção 13 do guia DDD.

---

## Sumário

1. [O que é MVC + SPA neste projeto](#1-o-que-é-mvc--spa-neste-projeto)
2. [MVC × DDD: o que muda](#2-mvc--ddd-o-que-muda)
3. [Estrutura de pastas](#3-estrutura-de-pastas)
4. [O caminho de uma requisição](#4-o-caminho-de-uma-requisição)
5. [Como ler uma ficha e qual sintaxe usar](#5-como-ler-uma-ficha-e-qual-sintaxe-usar)
6. [Regras que valem para todo o código](#6-regras-que-valem-para-todo-o-código)
7. [Ordem de implementação](#7-ordem-de-implementação)
8. [Common](#8-common)
9. [Catalog](#9-catalog)
10. [Orders](#10-orders)
11. [Sales (checkout do PDV)](#11-sales-checkout-do-pdv)
12. [CashRegister](#12-cashregister)
13. [Delivery](#13-delivery)
14. [Kitchen (impressão)](#14-kitchen-impressão)
15. [Tenancy e Identity](#15-tenancy-e-identity)
16. [SPA (React)](#16-spa-react)

---

## 1. O que é MVC + SPA neste projeto

MVC divide o sistema em três papéis:

| Letra | Papel | Neste projeto |
|---|---|---|
| **M** — Model | Os dados e como eles são guardados | Classes em `Models/`, mapeadas para tabelas pelo EF Core |
| **V** — View | O que o usuário vê | **O React** (SPA). A API não gera HTML; devolve JSON |
| **C** — Controller | Recebe a requisição HTTP e devolve a resposta | Classes em `Controllers/` |

Falta um quarto papel que o MVC clássico não tem nome: **onde ficam as regras
de negócio?** Se ficarem no Controller, ele vira um arquivo gigante. Por isso
usamos uma camada de **Services**:

```text
React (View)  →  Controller  →  Service  →  DbContext  →  PostgreSQL
                 (HTTP)         (regras)     (EF Core)
```

**SPA** (Single Page Application): o React carrega uma vez no navegador e
conversa com a API por JSON. A tela muda sem recarregar a página.

---

## 2. MVC × DDD: o que muda

| Pergunta | Versão MVC (este guia) | Versão DDD (outro guia) |
|---|---|---|
| Onde ficam as regras? | Nos **Services** | Dentro das **entidades** |
| Como é o Model/entidade? | Propriedades com `get; set;` públicos, só dados | `private set`, métodos com nome de negócio |
| Como impede estado inválido? | O Service valida antes de salvar | A entidade se recusa a ficar inválida |
| Quantos projetos? | Um projeto de API + o front | Domain, Application, Infrastructure, Api |
| Dinheiro | `decimal` + um helper de arredondamento | Objeto de valor `Money` |
| "Avisar outro módulo" | O Service chama o outro Service | Evento de domínio |
| Como testa? | Testa o Service, com banco em memória | Testa a entidade, sem banco |
| Vantagem | Menos arquivos, mais rápido de começar, fácil de entender | Regra protegida: impossível pular a validação |
| Risco | Qualquer código pode fazer `order.Total = 0` e pular o Service | Mais cerimônia e conceitos |

**Resumo:** no MVC, o Service é o "guarda". Por isso a regra de ouro é:
**nenhum Controller altera Model direto — sempre passa pelo Service.**

---

## 3. Estrutura de pastas

```text
tavero/
├── src/
│   └── tavero.Api/
│       ├── Controllers/        ← recebem HTTP, chamam o Service
│       ├── Models/             ← classes das tabelas + enums
│       │   ├── Catalog/
│       │   ├── Orders/
│       │   └── ...
│       ├── Dtos/               ← o formato do JSON de entrada e saída
│       │   ├── Catalog/
│       │   └── ...
│       ├── Services/           ← as regras de negócio
│       │   ├── Catalog/
│       │   └── ...
│       ├── Data/
│       │   ├── TaveroDbContext.cs
│       │   ├── Configurations/ ← mapeamento EF (índices, precisão, relacionamentos)
│       │   └── Migrations/
│       ├── Common/             ← exceções, helpers, usuário atual, relógio
│       ├── Hubs/               ← SignalR (tempo real)
│       └── Program.cs
├── tests/
│   └── tavero.Api.Tests/       ← testes dos Services
└── web/                        ← o React (SPA)
```

Nesta versão **não se usam** os projetos `tavero.Domain`, `tavero.Application`
e `tavero.Infrastructure`. Eles são da versão DDD.

---

## 4. O caminho de uma requisição

Exemplo: o gerente inativa uma categoria.

```text
1. React       PATCH /api/v1/categories/{id}/deactivate
2. Controller  CategoriesController.Deactivate(id)
                 → chama _categoryService.DeactivateAsync(id)
3. Service     CategoryService.DeactivateAsync(id)
                 → busca a categoria DO TENANT do usuário
                 → não achou? lança NotFoundException
                 → category.IsActive = false
                 → grava auditoria
                 → await _db.SaveChangesAsync()
4. Controller  devolve 204 No Content
5. Erro?       o middleware de erros transforma a exceção em JSON (Problem Details)
```

Cada camada faz **uma coisa**:

| Camada | Faz | Não faz |
|---|---|---|
| Controller | lê a rota e o JSON, chama o Service, escolhe o código HTTP | regra de negócio, acesso ao banco |
| DTO | define o formato do JSON e validações de formato (`[Required]`, `[MaxLength]`) | regra que precisa do banco |
| Service | regras de negócio, consultas, `SaveChangesAsync` | saber de HTTP (`Ok()`, `NotFound()`) |
| Model | guardar os dados | validar regra de negócio |

---

## 5. Como ler uma ficha e qual sintaxe usar

Cada módulo tem quatro fichas: **Model**, **DTOs**, **Service** e
**Controller**, mais os testes.

### Da documentação para o código

| Na especificação aparece… | Vai para… | Sintaxe |
|---|---|---|
| Substantivo ("produto") | Model | `public class Product` |
| Característica ("nome, preço") | propriedade do Model | `public string Name { get; set; } = "";` |
| "obrigatório", "até N caracteres" | atributo no DTO **e** no Model | `[Required]`, `[MaxLength(100)]` |
| Verbo ("cancelar") | método do Service + rota no Controller | `public async Task CancelAsync(...)` + `[HttpPost("{id}/cancel")]` |
| "não pode", "impede" | `if` no Service lançando exceção | `throw new BusinessException("...")` |
| "não encontrado" / de outro tenant | exceção de não encontrado | `throw new NotFoundException("...")` |
| "único", "duplicado" | conferência no Service + índice único no banco | `throw new ConflictException("...")` |
| Lista de estados | `enum` + dicionário de transições no Service | `Dictionary<OrderStatus, OrderStatus[]>` |
| "um ou mais" | lista no Model (relacionamento) | `public List<OrderItem> Items { get; set; } = [];` |
| "pertence a" | id + propriedade de navegação | `public Guid CategoryId { get; set; }` + `public Category Category { get; set; } = null!;` |
| "calculado" | o Service calcula e grava | método privado `RecalculateTotals(order)` |
| "histórico", "auditável" | o Service grava uma linha de histórico | `_db.OrderStatusHistory.Add(...)` |
| "não apaga" | não existe endpoint `DELETE` | — |

### Sintaxe que aparece em todo Service

| Sintaxe | Para quê |
|---|---|
| `public async Task<T> NomeAsync(...)` | método assíncrono que devolve `T` (acesso ao banco é assíncrono) |
| `await` | espera a operação no banco terminar |
| `_db.Products.Where(p => p.TenantId == tenantId)` | filtra a consulta |
| `.Include(p => p.OptionGroups)` | carrega uma lista relacionada junto |
| `.FirstOrDefaultAsync(p => p.Id == id)` | busca um; devolve `null` se não achar |
| `.AnyAsync(...)` | `true` se existir algum |
| `_db.Products.Add(product)` | marca para inserir |
| `await _db.SaveChangesAsync()` | grava tudo no banco de uma vez |
| `await using var tx = await _db.Database.BeginTransactionAsync();` | várias gravações que precisam dar certo juntas |

### Sintaxe que aparece em todo Controller

| Sintaxe | Para quê |
|---|---|
| `[ApiController]` + `[Route("api/v1/categories")]` | marca a classe como API e define a rota base |
| `[HttpGet]`, `[HttpPost]`, `[HttpPut]`, `[HttpPatch]` | verbo HTTP do método |
| `[HttpPost("{id:guid}/cancel")]` | rota com parâmetro |
| `[FromBody] CreateCategoryRequest request` | lê o JSON do corpo |
| `[Authorize(Policy = "catalog.manage")]` | exige permissão |
| `return Ok(result);` / `CreatedAtAction(...)` / `NoContent();` | resposta 200 / 201 / 204 |
| construtor recebendo `ICategoryService` | injeção de dependência (registrado no `Program.cs`) |

---

## 6. Regras que valem para todo o código

1. **Controller não tem regra de negócio** e não usa o `DbContext`. Só chama o
   Service.
2. **Toda alteração passa pelo Service.** É ele que protege as regras.
3. **Toda consulta filtra pelo tenant** do usuário logado:
   `.Where(x => x.TenantId == _currentUser.TenantId)`. Registro de outro tenant
   = `NotFoundException` (nunca revele que existe).
4. **O tenant e a unidade vêm do usuário logado** (`ICurrentUser`), nunca do
   JSON enviado pelo front.
5. **Total, desconto e taxa são calculados no Service.** O DTO de entrada
   **não tem** campo de total.
6. **Dinheiro é `decimal`** com `[Precision(10, 2)]`, sempre arredondado pelo
   `MoneyMath.Round`.
7. **A hora vem do `IClock`**, não de `DateTime.UtcNow` espalhado. Assim o teste
   controla o relógio. Grave sempre em UTC.
8. **Nada financeiro é apagado.** Não existe `DELETE` para venda, pagamento,
   caixa ou movimento; correção é estorno ou ajuste.
9. **Nunca devolva o Model no JSON.** Sempre um DTO de resposta. O Model tem
   campos internos e relacionamentos que não devem sair da API.
10. **Erros de negócio viram exceção** (`BusinessException`, `NotFoundException`,
    `ConflictException`); o middleware transforma em resposta HTTP.
11. **Operações de criação/finalização aceitam `Idempotency-Key`**: se a mesma
    chave chegar de novo, devolve o resultado da primeira vez.
12. **Gravações que dependem umas das outras usam transação** (ex.: venda +
    pagamentos + movimentos de caixa).

---

## 7. Ordem de implementação

- [ ] **Base:** pacotes EF Core + Npgsql, `TaveroDbContext`, connection string, primeira migration
- [ ] **Common:** exceções, middleware de erros, `MoneyMath`, `IClock`, `ICurrentUser` (fixo no começo, ver 8.5)
- [ ] **Catalog:** `Category` (Model → DTO → Service → Controller → testes)
- [ ] **Catalog:** `Product`, grupos e opções, disponibilidade
- [ ] **Delivery:** `DeliveryZone` (o pedido de entrega precisa dela)
- [ ] **Orders:** `Order` e filhos, numeração, transições
- [ ] **CashRegister:** `CashSession` e movimentos
- [ ] **Sales:** checkout do PDV, cancelamento e estorno
- [ ] **Kitchen:** `PrintJob`
- [ ] **Tenancy e Identity:** login de verdade, tenants, unidades, papéis
- [ ] **SignalR:** pedidos e cozinha em tempo real
- [ ] **SPA:** telas na mesma ordem dos módulos

Faça **um módulo inteiro por vez** (Model → DTO → Service → Controller →
testes → tela) antes de passar ao próximo.

---

## 8. Common

### 8.1 Exceções

| Classe | Quando usar | HTTP |
|---|---|---|
| `BusinessException` | regra de negócio violada ("caixa fechado") | 422 Unprocessable Entity |
| `NotFoundException` | registro não existe ou é de outro tenant | 404 Not Found |
| `ConflictException` | duplicidade ou concorrência ("código já usado") | 409 Conflict |

Todas herdam de `Exception` e recebem a mensagem no construtor.

### 8.2 Middleware de erros

- Captura as três exceções acima e devolve **Problem Details** (JSON padrão:
  `title`, `status`, `detail`).
- Qualquer outra exceção → 500, **sem** mostrar detalhes internos ao front.
- No .NET: implemente `IExceptionHandler` e registre com
  `builder.Services.AddExceptionHandler<...>()` e `app.UseExceptionHandler()`.

### 8.3 `MoneyMath`

**Tipo:** `static class`

| Método | Faz |
|---|---|
| `Round(decimal value)` | `Math.Round(value, 2, MidpointRounding.AwayFromZero)` |
| `Percentage(decimal value, decimal percent)` | `Round(value * percent / 100m)` |

**Regra:** todo valor em dinheiro calculado passa pelo `Round` antes de ser
gravado. No banco, toda propriedade de dinheiro tem `[Precision(10, 2)]`.

### 8.4 `IClock`

- Interface com `DateTime UtcNow { get; }`.
- Implementação real devolve `DateTime.UtcNow`; no teste, uma implementação
  com hora fixa.

### 8.5 `ICurrentUser`

| Membro | Tipo | Origem |
|---|---|---|
| `UserId` | `Guid` | claim do token |
| `TenantId` | `Guid` | claim do token |
| `EstablishmentId` | `Guid` | unidade selecionada, **conferida** contra os vínculos do usuário |
| `HasPermission(string code)` | `bool` | permissões do papel |

**Para começar:** enquanto o login não existe, faça uma implementação com
valores fixos (`FakeCurrentUser`). Quando chegar em Identity, troque pela real
sem mexer nos Services.

### 8.6 Classes base dos Models

| Classe | Propriedades |
|---|---|
| `Entity` (abstract) | `Guid Id`, `DateTime CreatedAtUtc` |
| `TenantEntity : Entity` | `Guid TenantId` |
| `EstablishmentEntity : TenantEntity` | `Guid EstablishmentId` |

### 8.7 `SalesChannel` (enum)

`Counter` · `DineIn` · `Phone` · `WhatsApp` · `Website` · `Marketplace` ·
`Other` [RF-017, RF-048]

### 8.8 `AuditLog` (Model) + `AuditService`

| Propriedade | Tipo | Regra |
|---|---|---|
| `TenantId`, `EstablishmentId?` | `Guid` | |
| `UserId` | `Guid?` | `null` quando foi integração |
| `IntegrationName` | `string?` | |
| `Action` | `string` | ex.: `"sale.cancelled"` |
| `EntityName`, `EntityId` | `string`, `Guid` | |
| `Reason` | `string?` | |
| `OccurredAtUtc` | `DateTime` | |

`AuditService.Add(action, entityName, entityId, reason)` adiciona a linha no
`DbContext` **sem** salvar; quem chamou salva junto com a operação.

---

## 9. Catalog

### Models

**`Category`** : `TenantEntity` · [RF-015]

| Propriedade | Tipo | Atributos / regra |
|---|---|---|
| `Name` | `string` | `[Required]`, `[MaxLength(100)]` |
| `IsActive` | `bool` | padrão `true` |
| `Products` | `List<Product>` | navegação |

**`Product`** : `TenantEntity` · [RF-016 a RF-019]

| Propriedade | Tipo | Atributos / regra |
|---|---|---|
| `CategoryId` / `Category` | `Guid` / `Category` | obrigatório |
| `Name` | `string` | `[Required]`, `[MaxLength(150)]` |
| `Description` | `string?` | `[MaxLength(500)]` |
| `Code` | `string?` | `[MaxLength(30)]`; índice único (`TenantId`, `Code`) |
| `ImageUrl` | `string?` | |
| `Price` | `decimal` | `[Precision(10, 2)]`, ≥ 0 |
| `IsActive` | `bool` | padrão `true` |
| `OptionGroups` | `List<ProductOptionGroup>` | |
| `Unavailabilities` | `List<ProductUnavailability>` | |

**`ProductOptionGroup`** : `Entity`

| Propriedade | Tipo | Regra |
|---|---|---|
| `ProductId` | `Guid` | |
| `Name` | `string` | `[Required]` |
| `MinSelection` | `int` | ≥ 0 |
| `MaxSelection` | `int` | ≥ 1 e ≥ `MinSelection` |
| `Options` | `List<ProductOption>` | |

**`ProductOption`** : `Entity` — `OptionGroupId`, `Name`, `Price`
(`decimal` ≥ 0), `IsActive`.

**`ProductUnavailability`** : `Entity` — `ProductId`, `EstablishmentId`,
`Channel` (`SalesChannel`). Índice único nos três.

**`ProductPriceHistory`** : `Entity` — `ProductId`, `OldPrice`, `NewPrice`,
`ChangedByUserId`, `ChangedAtUtc` [RF-024]. Na versão MVC isso substitui o
evento `ProductPriceChanged`: o Service grava a linha direto.

### DTOs

| DTO | Campos |
|---|---|
| `CreateCategoryRequest` | `Name` (`[Required]`, `[MaxLength(100)]`) |
| `RenameCategoryRequest` | `Name` |
| `CategoryResponse` | `Id`, `Name`, `IsActive` |
| `CreateProductRequest` | `CategoryId`, `Name`, `Description?`, `Code?`, `Price` (`[Range(0, 999999)]`) |
| `UpdateProductRequest` | `CategoryId`, `Name`, `Description?`, `Code?`, `ImageUrl?` — **sem preço** |
| `ChangePriceRequest` | `Price` |
| `CreateOptionGroupRequest` | `Name`, `MinSelection`, `MaxSelection` |
| `CreateOptionRequest` | `Name`, `Price` |
| `SetAvailabilityRequest` | `EstablishmentId`, `Channel`, `IsAvailable` |
| `ProductResponse` | tudo do produto + grupos e opções |

> **Por que o preço tem DTO próprio?** Trocar preço tem regra própria
> (histórico). Separar evita que uma edição de nome mude o preço sem registro.

### `CategoryService`

| Método | Faz | Lança quando |
|---|---|---|
| `ListAsync()` | categorias do tenant | — |
| `CreateAsync(CreateCategoryRequest)` | cria ativa | — (formato já validado pelo DTO) |
| `RenameAsync(id, RenameCategoryRequest)` | troca o nome | `NotFound`: não existe no tenant |
| `ActivateAsync(id)` / `DeactivateAsync(id)` | muda `IsActive` | `NotFound` |

### `ProductService`

| Método | Faz | Lança quando |
|---|---|---|
| `ListAsync(filtros)` | produtos do tenant, paginados | — |
| `GetAsync(id)` | produto com grupos e opções | `NotFound` |
| `CreateAsync(CreateProductRequest)` | cria ativo | `NotFound`: categoria não existe no tenant · `Conflict`: código já usado no tenant |
| `UpdateAsync(id, UpdateProductRequest)` | troca dados (não o preço) | `NotFound` · `Conflict`: código já usado por **outro** produto |
| `ChangePriceAsync(id, ChangePriceRequest)` | troca o preço e grava `ProductPriceHistory` | `NotFound` · `Business`: preço negativo. Preço igual: não faz nada |
| `ActivateAsync` / `DeactivateAsync` | muda `IsActive` | `NotFound` |
| `AddOptionGroupAsync(productId, request)` | cria grupo | `Business`: `Min < 0`, `Max < 1`, `Max < Min`, nome repetido no produto |
| `AddOptionAsync(groupId, request)` | cria opção | `Business`: preço negativo, nome repetido no grupo |
| `DeactivateOptionAsync(optionId)` | desativa (não apaga: pedidos antigos citam ela) | `NotFound` |
| `SetAvailabilityAsync(productId, request)` | `IsAvailable = false` cria `ProductUnavailability`; `true` remove | `NotFound` |
| `ValidateSelection(product, establishmentId, channel, selectedOptions)` | usado pelo `OrderService` | ver abaixo |

**Disponibilidade [decidir]:** o produto está disponível em tudo, **menos**
onde houver `ProductUnavailability`.

**`ValidateSelection`** lança `BusinessException` quando:

1. produto inativo ou da categoria inativa;
2. produto indisponível na unidade/canal;
3. opção escolhida não pertence ao produto ou está inativa;
4. em algum grupo, a soma das quantidades ficou fora de `[MinSelection, MaxSelection]`.

**Regras de negócio**

- Mudar o preço **não muda pedidos confirmados** (o pedido copia o preço).
- Disponibilidade por canal **não mexe no estoque**.

### Controllers

| Verbo e rota | Service | Permissão |
|---|---|---|
| `GET /api/v1/categories` | `CategoryService.ListAsync` | autenticado |
| `POST /api/v1/categories` | `CreateAsync` → 201 | `catalog.manage` |
| `PUT /api/v1/categories/{id}` | `RenameAsync` → 204 | `catalog.manage` |
| `PATCH /api/v1/categories/{id}/activate` · `/deactivate` | → 204 | `catalog.manage` |
| `GET /api/v1/products` · `GET /api/v1/products/{id}` | `ProductService` | autenticado |
| `POST /api/v1/products` | `CreateAsync` → 201 | `catalog.manage` |
| `PUT /api/v1/products/{id}` | `UpdateAsync` → 204 | `catalog.manage` |
| `PUT /api/v1/products/{id}/price` | `ChangePriceAsync` → 204 | `catalog.manage` |
| `PATCH /api/v1/products/{id}/activate` · `/deactivate` | → 204 | `catalog.manage` |
| `POST /api/v1/products/{id}/option-groups` | `AddOptionGroupAsync` → 201 | `catalog.manage` |
| `POST /api/v1/option-groups/{id}/options` | `AddOptionAsync` → 201 | `catalog.manage` |
| `PATCH /api/v1/options/{id}/deactivate` | → 204 | `catalog.manage` |
| `PUT /api/v1/products/{id}/availability` | `SetAvailabilityAsync` → 204 | `catalog.manage` |

### Testes do Catalog

- [ ] cria categoria ativa
- [ ] categoria de outro tenant → `NotFoundException`
- [ ] produto com código repetido no mesmo tenant → `ConflictException`
- [ ] mesmo código em tenants diferentes → permitido
- [ ] `ChangePriceAsync` grava histórico; preço igual não grava
- [ ] grupo com `Min > Max` → `BusinessException`
- [ ] indisponível num canal: `ValidateSelection` recusa só naquele canal
- [ ] `ValidateSelection`: cada um dos 4 casos de recusa

---

## 10. Orders

### Enums

- **`OrderType`:** `Counter` · `Pickup` · `Delivery` · `DineIn` [decidir]
- **`OrderStatus`:** `Received` · `AwaitingPayment` · `PaymentFailed` ·
  `Confirmed` · `Preparing` · `Ready` · `OutForDelivery` · `Completed` ·
  `Rejected` · `Cancelled`
- **`DiscountType`:** `Fixed` · `Percentage`
- **`OrderFeeType`:** `Delivery` · `Service` · `Other`

> **Origem ≠ tipo:** pedido pelo WhatsApp (`SalesChannel`) pode ser retirada
> ou entrega (`OrderType`).

### Models

**`Address`** — classe marcada com `[Owned]`: não vira tabela própria; as
colunas entram na tabela de quem usa (`DeliveryAddress_Street`…).

| Propriedade | Tipo | Regra |
|---|---|---|
| `Street`, `Number`, `Neighborhood`, `City` | `string` | obrigatórios |
| `Complement`, `Reference` | `string?` | |
| `State` | `string` | 2 letras |
| `ZipCode` | `string` | 8 dígitos, sem traço |

**`Order`** : `EstablishmentEntity` · [RF-046 a RF-053]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Number` | `int` | gerado pelo Service (ver "Numeração") |
| `BusinessDate` | `DateOnly` | data local da unidade |
| `Channel` | `SalesChannel` | |
| `Type` | `OrderType` | |
| `Status` | `OrderStatus` | nasce `Received` |
| `IdempotencyKey` | `string` | índice único (`TenantId`, `IdempotencyKey`) |
| `ExternalReference` | `string?` | id no marketplace |
| `CustomerName` | `string?` | obrigatório em `Pickup` e `Delivery` |
| `CustomerPhone` | `string?` | obrigatório em `Delivery` |
| `DeliveryAddress` | `Address?` | obrigatório em `Delivery` |
| `DeliveryZoneId` | `Guid?` | |
| `EstimatedMinutes` | `int?` | |
| `DiscountType` / `DiscountValue` | `DiscountType?` / `decimal?` | no máximo um desconto [decidir] |
| `DiscountReason` | `string?` | obrigatório quando há desconto [decidir] |
| `DiscountAppliedBy` / `DiscountApprovedBy` | `Guid?` | |
| `Subtotal`, `DiscountAmount`, `FeesTotal`, `Total` | `decimal` | **só o Service grava** (`RecalculateTotals`) |
| `ConfirmedAtUtc` | `DateTime?` | |
| `Items` | `List<OrderItem>` | |
| `Fees` | `List<OrderFee>` | |
| `History` | `List<OrderStatusHistory>` | |
| `Version` | `uint` | token de concorrência (no Postgres, mapeie para a coluna `xmin`) |

**`OrderItem`** : `Entity` — `OrderId`, `ProductId`, **`ProductName`**
(cópia), **`UnitPrice`** (cópia), `Quantity` (≥ 1), `Notes?` (até 200),
`Subtotal` (`decimal`, gravado pelo Service), `Options`.

**`OrderItemOption`** : `Entity` — `OrderItemId`, `OptionId`, **`Name`**
(cópia), **`UnitPrice`** (cópia), `Quantity` (≥ 1).

**`OrderFee`** : `Entity` — `OrderId`, `Type`, `Description`, `Amount` (≥ 0).

**`OrderStatusHistory`** : `Entity` — `OrderId`, `From` (`OrderStatus?`),
`To`, `UserId?`, `IntegrationName?`, `Reason?`, `OccurredAtUtc`. Nunca é
alterada.

**`OrderNumberSequence`** — `EstablishmentId`, `BusinessDate`, `LastNumber`.
Chave: (`EstablishmentId`, `BusinessDate`).

### DTOs

| DTO | Campos |
|---|---|
| `CreateOrderRequest` | `Channel`, `Type`, `Items` (lista de `OrderItemRequest`), `CustomerName?`, `CustomerPhone?`, `DeliveryAddress?` — **sem preço e sem total** |
| `OrderItemRequest` | `ProductId`, `Quantity`, `Notes?`, `Options` (lista de `{ OptionId, Quantity }`) |
| `ApplyDiscountRequest` | `Type`, `Value`, `Reason`, `ApprovedByUserId?` |
| `ReasonRequest` | `Reason` (`[Required]`) — usado em rejeitar e cancelar |
| `OrderResponse` | dados, itens com preços copiados, taxas, totais, status, histórico |

A `Idempotency-Key` vem no **cabeçalho** HTTP, não no corpo.

### `OrderService`

**Cálculo — `RecalculateTotals(order)`** (método privado, chamado depois de
qualquer mudança em itens, desconto ou taxas)

```text
item.Subtotal  = Round((UnitPrice + Σ opção.UnitPrice × opção.Quantity) × Quantity)
Subtotal       = Σ item.Subtotal
DiscountAmount = Fixed:      mínimo entre DiscountValue e Subtotal
                 Percentage: Percentage(Subtotal, DiscountValue)
FeesTotal      = Σ fee.Amount
Total          = Subtotal − DiscountAmount + FeesTotal      (nunca < 0)
```

**Numeração — `NextNumberAsync(establishmentId, businessDate)`** [RF-049]:
dentro da transação, busca a linha de `OrderNumberSequence`, soma 1 em
`LastNumber` e devolve. Não existe → cria com 1.

**Edição:** itens, desconto e taxas só mudam com `Status == Received`. Depois,
o pedido fica congelado [RF-027].

| Método | Faz | Lança quando |
|---|---|---|
| `CreateAsync(request, idempotencyKey)` | busca os produtos, chama `ValidateSelection`, **copia** nome e preço, gera número, grava histórico (`From = null`) | chave já usada → **devolve o pedido existente** (não é erro) · `Business`: sem itens, quantidade < 1, produto inválido · `Business`: `Delivery` com endereço fora das zonas |
| `GetAsync(id)` | pedido completo | `NotFound` |
| `ListAsync(filtros)` | pedidos da unidade, por status e data | — |
| `AddItemAsync(id, OrderItemRequest)` | inclui item | `NotFound` · `Business`: não está `Received` |
| `ChangeItemQuantityAsync(id, itemId, quantity)` | troca quantidade | idem · `Business`: quantidade < 1 |
| `RemoveItemAsync(id, itemId)` | remove item | idem |
| `ApplyDiscountAsync(id, ApplyDiscountRequest)` | aplica desconto | `Business`: não está `Received`; já tem desconto; percentual fora de (0, 100]; sem motivo · `Business`: valor acima do limite do operador sem aprovador (ou aprovador sem a permissão `sales.discount.special`) |
| `RemoveDiscountAsync(id)` | tira desconto | `Business`: não está `Received` |
| `SetDeliveryAsync(id, address)` | acha a zona que cobre o bairro, grava endereço, prazo e taxa de entrega (substitui a anterior) | `Business`: tipo ≠ `Delivery`; nenhuma zona ativa cobre o endereço [decidir] |
| `ConfirmAsync(id)` | `Confirmed`; cria os `PrintJob`; avisa por SignalR | `Business`: transição inválida; sem itens; `Delivery` sem endereço/telefone; `Pickup`/`Delivery` sem nome |
| `RejectAsync(id, ReasonRequest)` | `Rejected` | transição inválida |
| `CancelAsync(id, ReasonRequest)` | `Cancelled`; se tem venda, o cancelamento financeiro é feito pelo `SaleService` | transição inválida |
| `StartPreparingAsync(id)` | `Preparing` | transição inválida |
| `MarkReadyAsync(id)` | `Ready` | transição inválida |
| `DispatchAsync(id)` | `OutForDelivery` | transição inválida; tipo ≠ `Delivery` |
| `CompleteAsync(id)` | `Completed` | transição inválida; `Delivery` saindo de `Ready` |

**Transições permitidas** [decidir] — um dicionário estático no Service:

| De | Pode ir para |
|---|---|
| `Received` | `AwaitingPayment`, `Confirmed`, `Rejected`, `Cancelled` |
| `AwaitingPayment` | `Confirmed`, `PaymentFailed`, `Cancelled` |
| `PaymentFailed` | `AwaitingPayment`, `Cancelled` |
| `Confirmed` | `Preparing`, `Cancelled` |
| `Preparing` | `Ready`, `Cancelled` |
| `Ready` | `OutForDelivery` (só entrega), `Completed` (não entrega), `Cancelled` |
| `OutForDelivery` | `Completed`, `Cancelled` |
| `Completed`, `Rejected`, `Cancelled` | nenhum (finais) |

**Toda mudança de status** usa um método privado `ChangeStatus(order, to,
reason)` que:

1. confere o dicionário → senão `BusinessException("Não é possível passar de X para Y.")`;
2. exige motivo em `Rejected` e `Cancelled`;
3. muda `order.Status`;
4. adiciona um `OrderStatusHistory` com o usuário atual e `IClock.UtcNow`.

Depois do `SaveChangesAsync`, o Service avisa as telas pelo SignalR.

### Controller

| Verbo e rota | Service | Permissão |
|---|---|---|
| `POST /api/v1/orders` | `CreateAsync` → 201 | `orders.create` |
| `GET /api/v1/orders` · `GET /api/v1/orders/{id}` | `ListAsync` · `GetAsync` | autenticado |
| `POST /api/v1/orders/{id}/items` | `AddItemAsync` | `orders.create` |
| `PUT /api/v1/orders/{id}/items/{itemId}` | `ChangeItemQuantityAsync` | `orders.create` |
| `DELETE /api/v1/orders/{id}/items/{itemId}` | `RemoveItemAsync` (permitido: pedido ainda não confirmado) | `orders.create` |
| `POST /api/v1/orders/{id}/discount` | `ApplyDiscountAsync` | `sales.discount` |
| `DELETE /api/v1/orders/{id}/discount` | `RemoveDiscountAsync` | `sales.discount` |
| `PUT /api/v1/orders/{id}/delivery` | `SetDeliveryAsync` | `orders.create` |
| `POST /api/v1/orders/{id}/confirm` | `ConfirmAsync` | `orders.change-status` |
| `POST /api/v1/orders/{id}/reject` | `RejectAsync` | `orders.change-status` |
| `POST /api/v1/orders/{id}/cancel` | `CancelAsync` | `orders.cancel` |
| `POST /api/v1/orders/{id}/start` · `/ready` · `/dispatch` · `/complete` | transições | `kitchen.change-status` / `orders.change-status` |

### Testes do Orders

- [ ] pedido copia nome e preço; mudar o preço do produto depois não altera o pedido
- [ ] totais corretos com opções, desconto e taxa
- [ ] desconto fixo maior que o subtotal → total zero, não negativo
- [ ] desconto acima do limite sem aprovador → `BusinessException`
- [ ] mesma `Idempotency-Key` duas vezes → um pedido só
- [ ] numeração sequencial por unidade e data; reinicia no dia seguinte
- [ ] adicionar item depois de confirmar → `BusinessException`
- [ ] confirmar sem itens → `BusinessException`
- [ ] entrega sem endereço não confirma
- [ ] fluxo completo de balcão e de entrega
- [ ] `Dispatch` em retirada → `BusinessException`
- [ ] cancelar sem motivo → `BusinessException`
- [ ] cancelar pedido `Completed` → `BusinessException`
- [ ] toda transição grava histórico
- [ ] pedido de outro tenant → `NotFoundException`

---

## 11. Sales (checkout do PDV)

Na versão MVC, a venda de balcão acontece numa **única chamada**: o PDV manda
itens, desconto e pagamentos; o Service cria o pedido, a venda, os pagamentos
e os movimentos de caixa **na mesma transação**.

### Enums

- **`PaymentMethod`:** `Cash` · `Pix` · `CreditCard` · `DebitCard` · `Other`
- **`SaleStatus`:** `Completed` · `Cancelled`

### Models

**`Sale`** : `EstablishmentEntity` · [RF-025 a RF-036]

| Propriedade | Tipo | Regra |
|---|---|---|
| `OrderId` | `Guid` | |
| `CashSessionId` | `Guid` | caixa aberto do operador [decidir] |
| `OperatorId` | `Guid` | [RF-030] |
| `AmountDue` | `decimal` | cópia do `Total` do pedido |
| `TotalPaid` | `decimal` | |
| `Change` | `decimal` | troco |
| `Status` | `SaleStatus` | |
| `IdempotencyKey` | `string` | índice único (`TenantId`, `IdempotencyKey`) |
| `CompletedAtUtc` | `DateTime` | |
| `CancelledAtUtc`, `CancelReason`, `CancelledBy` | | preenchidos no cancelamento |
| `Payments` | `List<Payment>` | |
| `Refunds` | `List<Refund>` | |

**`Payment`** : `Entity` — `SaleId`, `Method`, `Amount` (> 0), `ReceivedAtUtc`.

**`Refund`** : `Entity` — `SaleId`, `PaymentId`, `Amount` (> 0), `Reason`,
`RefundedBy`, `RefundedAtUtc`. Nunca é alterado.

### DTOs

| DTO | Campos |
|---|---|
| `CheckoutRequest` | `Items` (lista de `OrderItemRequest`), `Discount?` (`ApplyDiscountRequest`), `Payments` (lista de `{ Method, Amount }`) |
| `RefundRequest` | `PaymentId`, `Amount`, `Reason` |
| `SaleResponse` | `Id`, `OrderId`, `OrderNumber`, `AmountDue`, `TotalPaid`, `Change`, pagamentos, estornos, status |

### `SaleService`

| Método | Faz | Lança quando |
|---|---|---|
| `CheckoutAsync(request, idempotencyKey)` | abre transação → cria e confirma o `Order` (tipo `Counter`) → valida pagamentos → cria `Sale` e `Payment` → `CashService.RegisterSaleMovements` → salva → confirma transação | chave já usada → **devolve a venda existente** · `Business`: operador sem caixa aberto · `Business`: regras de pagamento abaixo |
| `GetAsync(id)` / `ListAsync(filtros)` | consulta e reimpressão [RF-033] | `NotFound` |
| `CancelAsync(id, ReasonRequest)` | `Cancelled`; cria um `Refund` do valor restante de cada pagamento; cancela o pedido; registra os estornos no caixa; auditoria [RF-036] | `Business`: já cancelada; sem motivo |
| `RefundPaymentAsync(id, RefundRequest)` | estorno parcial de um pagamento; registra no caixa | `Business`: venda cancelada; pagamento não é desta venda; valor ≤ 0 ou maior que o que resta do pagamento; sem motivo |

**Regras de pagamento** (no `CheckoutAsync`)

1. Pelo menos um pagamento, cada um > 0.
2. `TotalPaid ≥ AmountDue` (soma dos pagamentos cobre o total).
3. Só existe troco com dinheiro: `Change = TotalPaid − AmountDue` e
   `Change ≤ soma dos pagamentos em dinheiro`.
4. Pix e cartão não podem passar do total sozinhos: a soma das formas
   **não dinheiro** é ≤ `AmountDue`.

Exemplo: total R$ 50; R$ 20 no Pix + R$ 50 em dinheiro → `TotalPaid = 70`,
`Change = 20` ≤ 50 em dinheiro → válido.

**Regras de negócio**

- Cancelar **não apaga** a venda: muda o status e cria estornos.
- Se o caixa da venda já estiver fechado, o estorno entra como **ajuste** do
  fechamento (`CashService.AddAdjustmentAsync`), não como movimento.

### Controller

| Verbo e rota | Service | Permissão |
|---|---|---|
| `POST /api/v1/sales/checkout` | `CheckoutAsync` → 201 | `sales.create` |
| `GET /api/v1/sales` · `GET /api/v1/sales/{id}` | consulta | `sales.create` |
| `POST /api/v1/sales/{id}/cancel` | `CancelAsync` | `sales.cancel` |
| `POST /api/v1/sales/{id}/refunds` | `RefundPaymentAsync` | `sales.cancel` |

### Testes do Sales

- [ ] checkout com valor exato
- [ ] checkout com Pix + dinheiro e troco
- [ ] Pix acima do total → `BusinessException`
- [ ] pagamento insuficiente → `BusinessException`
- [ ] sem caixa aberto → `BusinessException`
- [ ] mesma `Idempotency-Key` duas vezes → uma venda só
- [ ] erro no meio do checkout → nada fica gravado (transação)
- [ ] cancelamento cria estornos e mantém a venda
- [ ] estorno parcial; estornar mais que o pagamento → `BusinessException`

---

## 12. CashRegister

### Enums

- **`CashSessionStatus`:** `Open` · `Closed`
- **`CashMovementType`:** `Sale` (+) · `Refund` (−) · `Supply` suprimento (+) ·
  `Withdrawal` sangria (−) · `ManualIn` (+) · `ManualOut` (−)

### Models

**`CashSession`** : `EstablishmentEntity` · [RF-038 a RF-045]

| Propriedade | Tipo | Regra |
|---|---|---|
| `OperatorId` | `Guid` | |
| `OpeningAmount` | `decimal` | ≥ 0 |
| `Status` | `CashSessionStatus` | nasce `Open` |
| `OpenedAtUtc` / `ClosedAtUtc` | `DateTime` / `DateTime?` | |
| `ClosedBy` | `Guid?` | |
| `Movements` | `List<CashMovement>` | |
| `ClosingLines` | `List<CashClosingLine>` | |
| `Adjustments` | `List<CashClosingAdjustment>` | |
| `Version` | `uint` | concorrência — dois fechamentos ao mesmo tempo: só um vence |

Índice único parcial: um `Open` por (`EstablishmentId`, `OperatorId`) [decidir].

**`CashMovement`** : `Entity` — `CashSessionId`, `Type`, `Method`
(`PaymentMethod`), `Amount` (> 0; o sinal vem do tipo), `Reason?`
(obrigatório em suprimento, sangria e manuais), `SaleId?`, `UserId`,
`OccurredAtUtc`. Nunca é alterado.

**`CashClosingLine`** : `Entity` — `CashSessionId`, `Method`, `Expected`,
`Counted`, `Difference` (`Counted − Expected`).

**`CashClosingAdjustment`** : `Entity` — `CashSessionId`, `Method`, `Amount`
(≠ 0, pode ser negativo), `Reason`, `UserId`, `ApprovedBy`, `OccurredAtUtc`.

### DTOs

| DTO | Campos |
|---|---|
| `OpenCashSessionRequest` | `OpeningAmount` |
| `CashMovementRequest` | `Type` (só `Supply`, `Withdrawal`, `ManualIn`, `ManualOut`), `Amount`, `Reason` |
| `CloseCashSessionRequest` | `Counted` (lista de `{ Method, Amount }`) |
| `CashAdjustmentRequest` | `Method`, `Amount`, `Reason`, `ApprovedByUserId` |
| `CashSessionResponse` | dados, movimentos, esperado por forma, linhas do fechamento |

### `CashService`

**Esperado — `CalculateExpected(session, method)`**

- `Cash`: `OpeningAmount` + Σ movimentos em dinheiro (com sinal).
- Outras formas: Σ movimentos daquela forma (com sinal).
- Venda em dinheiro com troco entra **líquida**: recebeu 100, troco 30 → movimento de 70.

| Método | Faz | Lança quando |
|---|---|---|
| `OpenAsync(request)` | abre o caixa do usuário atual na unidade atual | `Business`: já tem caixa aberto [decidir] · `Business`: valor negativo |
| `GetCurrentAsync()` | caixa aberto do usuário | `NotFound` |
| `AddMovementAsync(sessionId, request)` | suprimento, sangria ou manual | `Business`: caixa fechado; valor ≤ 0; sem motivo; tipo `Sale`/`Refund` (esses são automáticos); sangria ou saída maior que o esperado em dinheiro [decidir] |
| `RegisterSaleMovements(session, sale)` | chamado pelo `SaleService`, **sem salvar**: um movimento `Sale` por forma de pagamento | `Business`: caixa fechado |
| `RegisterRefundMovement(session, refund)` | chamado pelo `SaleService`, sem salvar | `Business`: caixa fechado |
| `CloseAsync(sessionId, request)` | cria uma `CashClosingLine` por forma (esperado, contado, diferença) e muda para `Closed` | `Business`: já fechado; contado negativo; falta contado para forma que teve movimento · `Conflict`: outro usuário fechou ao mesmo tempo |
| `AddAdjustmentAsync(sessionId, request)` | correção depois do fechamento | `Business`: caixa aberto; valor zero; sem motivo; aprovador sem permissão `cash.adjust` |

**Regras de negócio**

- Com o caixa fechado, nenhum movimento entra [critério da seção 8 da especificação].
- O fechamento **não é apagado nem refeito**; correção é ajuste.
- Toda sangria, suprimento e ajuste registra motivo e usuário.

### Controller

| Verbo e rota | Service | Permissão |
|---|---|---|
| `POST /api/v1/cash-sessions/open` | `OpenAsync` → 201 | `cash.open` |
| `GET /api/v1/cash-sessions/current` | `GetCurrentAsync` | `cash.open` |
| `POST /api/v1/cash-sessions/{id}/movements` | `AddMovementAsync` | `cash.movements` |
| `POST /api/v1/cash-sessions/{id}/close` | `CloseAsync` | `cash.close` |
| `POST /api/v1/cash-sessions/{id}/adjustments` | `AddAdjustmentAsync` | `cash.adjust` |

### Testes do CashRegister

- [ ] abrir dois caixas para o mesmo operador → `BusinessException`
- [ ] sangria sem motivo → `BusinessException`
- [ ] sangria maior que o dinheiro esperado → `BusinessException`
- [ ] esperado em dinheiro = inicial + vendas líquidas + suprimentos − sangrias
- [ ] fechamento calcula diferença por forma
- [ ] movimento depois de fechar → `BusinessException`
- [ ] fechar duas vezes → `BusinessException`
- [ ] ajuste com caixa aberto → `BusinessException`

---

## 13. Delivery

### Model

**`DeliveryZone`** : `EstablishmentEntity` · [RF-091, RF-092, RF-094]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Name` | `string` | `[Required]` |
| `Neighborhoods` | `List<string>` | bairros atendidos (o Npgsql guarda como array). Sem repetição |
| `Fee` | `decimal` | ≥ 0 |
| `EstimatedMinutes` | `int` | > 0 |
| `IsActive` | `bool` | padrão `true` |

### DTOs

`DeliveryZoneRequest` (`Name`, `Neighborhoods`, `Fee`, `EstimatedMinutes`) e
`DeliveryZoneResponse`.

### `DeliveryZoneService`

| Método | Faz | Lança quando |
|---|---|---|
| `ListAsync()` | zonas da unidade | — |
| `CreateAsync(request)` / `UpdateAsync(id, request)` | cria ou altera | `Business`: taxa negativa; prazo ≤ 0; bairro repetido (inclusive em outra zona ativa da unidade) |
| `ActivateAsync` / `DeactivateAsync` | muda `IsActive` | `NotFound` |
| `FindZoneForAsync(establishmentId, Address address)` | devolve a zona ativa que tem o bairro, ou `null` | — |

**Comparação de bairro:** ignore maiúsculas, acentos e espaços nas pontas
("Centro" = "centro" = " Centro ").

**Regra de negócio:** endereço sem zona é **recusado** [decidir: ou análise
manual]. Quem chama o `FindZoneForAsync` é o `OrderService`.

### Controller

`GET/POST /api/v1/delivery-zones`, `PUT /api/v1/delivery-zones/{id}`,
`PATCH /api/v1/delivery-zones/{id}/activate` · `/deactivate` — permissão
`delivery.manage`.

### Testes

- [ ] bairro com acento ou maiúscula diferente é encontrado
- [ ] zona inativa não cobre nada
- [ ] taxa negativa → `BusinessException`

---

## 14. Kitchen (impressão)

### Model

**`PrintJob`** : `EstablishmentEntity` · [RF-087 a RF-089]

| Propriedade | Tipo | Regra |
|---|---|---|
| `OrderId` | `Guid` | |
| `Target` | `string` | impressora ou estação |
| `IsReprint` | `bool` | |
| `Status` | `PrintJobStatus` (`Pending`, `Printed`, `Failed`) | nasce `Pending` |
| `Attempts` | `int` | |
| `LastError` | `string?` | |
| `PrintedAtUtc` | `DateTime?` | |

### `PrintJobService`

| Método | Faz | Lança quando |
|---|---|---|
| `CreateForOrder(order)` | chamado no `ConfirmAsync`, sem salvar | — |
| `ReprintAsync(orderId)` | novo `PrintJob` com `IsReprint = true` | `NotFound` |
| `GetPendingAsync()` | o agente de impressão busca os pendentes | — |
| `MarkPrintedAsync(id)` | `Printed`, `Attempts + 1` | `Business`: não está `Pending` |
| `MarkFailedAsync(id, error)` | `Failed`, `Attempts + 1`, guarda o erro | `Business`: não está `Pending` |
| `RetryAsync(id)` | `Failed → Pending` | `Business`: não está `Failed` |

**Regra de negócio:** falha de impressão **nunca** mexe no pedido. Reimprimir
não cria pedido novo.

---

## 15. Tenancy e Identity

### Recomendação para o login

Use o **ASP.NET Core Identity** para usuário, senha (hash), bloqueio e
recuperação de senha. Não escreva hash de senha na mão. Por cima dele, crie os
Models de tenant, unidade, papel e vínculo.

### Models

**`Tenant`** : `Entity` — `Name`, `Status` (`Trial`, `Active`, `Suspended`,
`Cancelled`; nasce `Trial`).

**`Establishment`** : `TenantEntity`

| Propriedade | Tipo | Regra |
|---|---|---|
| `Name` | `string` | `[Required]` |
| `TimeZoneId` | `string` | obrigatório (ex.: `"America/Sao_Paulo"`) |
| `Address` | `Address?` | `[Owned]` |
| `Phone` | `string?` | |
| `IsAcceptingOnlineOrders` | `bool` | padrão `true` |
| `AllowMultipleOpenCashSessionsPerOperator` | `bool` | padrão `false` [decidir] |
| `OnlineOrdersRequireManualAcceptance` | `bool` | padrão `true` [decidir] |
| `RejectAddressesOutsideZones` | `bool` | padrão `true` [decidir] |

**`AppUser`** : `IdentityUser<Guid>` — mais `Name` e `IsActive`.

**`TenantRole`** : `TenantEntity` — `Name` (único por tenant),
`Permissions` (`List<string>`).

**`Membership`** : `TenantEntity` — `UserId`, `IsActive`, `RoleIds`
(`List<Guid>`), `EstablishmentIds` (`List<Guid>`).

**`Permissions`** (`static class` com constantes): `catalog.manage` ·
`orders.create` · `orders.cancel` · `orders.change-status` · `sales.create` ·
`sales.cancel` · `sales.discount` · `sales.discount.special` · `cash.open` ·
`cash.close` · `cash.movements` · `cash.adjust` · `kitchen.change-status` ·
`delivery.manage` · `users.manage` · `establishment.configure` ·
`reports.view` · `finance.view`

### Services e regras

| Service | Regras |
|---|---|
| `TenantService` | `Suspend` e `Cancel` exigem motivo; **nunca apagam dados**; transições: `Trial/Suspended → Active`, `Trial/Active → Suspended`, qualquer → `Cancelled` (final) |
| `EstablishmentService` | pausar/retomar pedidos online; trocar fuso e políticas (`establishment.configure`) |
| `UserService` | convidar, desativar e reativar [RF-002]; desativar derruba as sessões (Identity: `UpdateSecurityStampAsync`); usuário inativo não faz login; erro de login **não revela** se o e-mail existe |
| `RoleService` | só aceita códigos de `Permissions`; cria os 8 papéis iniciais para todo tenant novo (Proprietário, Administrador, Gerente, Caixa, Atendente/Garçom, Cozinha, Estoquista, Financeiro) conforme a matriz da seção 27 da especificação |
| `MembershipService` | pelo menos um papel por vínculo; o último Proprietário do tenant não pode perder o papel; o usuário só acessa as unidades do vínculo |

### Autorização

- Cada código de `Permissions` vira uma **policy** no `Program.cs`, e os
  Controllers usam `[Authorize(Policy = Permissions.OrdersCreate)]`.
- A policy confere o papel do vínculo do usuário **no tenant atual**.

---

## 16. SPA (React)

### Estrutura

```text
web/
├── src/
│   ├── api/           ← funções que chamam a API (uma por módulo) + tipos dos DTOs
│   ├── pages/         ← uma pasta por módulo: catalog/, orders/, pdv/, cash/, kitchen/
│   ├── components/    ← peças reaproveitadas (botão, tabela, modal)
│   ├── hooks/         ← lógica de tela reaproveitada (useCurrentCashSession…)
│   └── realtime/      ← conexão SignalR
└── package.json
```

Crie com Vite: `npm create vite@latest web -- --template react-ts`.

### Regras para o front

1. **O back-end é a autoridade.** O front pode validar para ajudar o usuário
   (campo obrigatório, grupo de opções incompleto), mas **toda regra é
   conferida de novo na API**.
2. **Nunca mande preço ou total.** O carrinho mostra uma prévia; o valor que
   vale é o que a API devolve.
3. **`Idempotency-Key`:** gere com `crypto.randomUUID()` quando o operador
   clicar em finalizar, e **reuse a mesma chave** se precisar reenviar
   (internet caiu, clique duplo).
4. **Mostre a mensagem do erro** que vem no Problem Details (`detail`): ela
   já está em português.
5. **Estados explícitos:** carregando, vazio, erro e sem conexão.
6. **Tempo real:** pedidos e cozinha escutam o SignalR. Ao reconectar,
   **busque de novo pela API** — o SignalR não guarda o que perdeu.
7. **Horários:** a API devolve UTC; o front converte para o fuso da unidade.

### Telas por módulo (na ordem de implementação)

| Tela | Endpoints |
|---|---|
| Categorias e produtos | `/categories`, `/products`, `/option-groups`, `/options` |
| Zonas de entrega | `/delivery-zones` |
| Caixa (abrir, movimentar, fechar) | `/cash-sessions` |
| PDV (carrinho e checkout) | `/products`, `/sales/checkout` |
| Painel de pedidos | `/orders` + SignalR |
| Cozinha | `/orders` (start, ready) + SignalR |
| Usuários e papéis | Identity |

---

## Decisões em aberto

São as mesmas 19 da seção 13 do guia DDD, com os mesmos padrões. Diferenças
desta versão:

- **Histórico de preço** é gravado direto em `ProductPriceHistory` (no DDD é
  um evento).
- **Checkout do PDV** é uma chamada só (no DDD, `Order`, `Sale` e
  `CashSession` são agregados separados, coordenados pela Application).
- **Login** usa ASP.NET Core Identity.
