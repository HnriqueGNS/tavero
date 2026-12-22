# Guia do Domain — Tavero (versão DDD / Clean Architecture)

> Existem duas versões deste guia, com as mesmas regras de negócio:
> - **Este documento:** versão DDD, em que as regras ficam dentro das entidades.
> - **`guia-mvc-spa.md`:** versão MVC + SPA, em que as regras ficam nos Services.
>
> A seção 2 do guia MVC compara as duas.

Este guia transforma a especificação
(`especificacao_sistema_pdv_restaurantes_dotnet.md`) em **fichas de classe**.
Cada ficha diz o que criar, quais propriedades, quais métodos, o que cada
método recusa e quais testes escrever. É para ter este documento aberto ao
lado do código.

**Marcações**

- **[RF-xxx]**: requisito da especificação de onde a regra vem.
- **[decidir]**: a especificação não define. O guia sugere um padrão; confirme
  antes de codar (lista completa na seção 13).

---

## Sumário

1. [Antes de começar: 9 palavras](#1-antes-de-começar-9-palavras)
2. [Como ler uma ficha](#2-como-ler-uma-ficha)
3. [Regras que valem para todas as classes](#3-regras-que-valem-para-todas-as-classes)
4. [Ordem de implementação](#4-ordem-de-implementação)
5. [Common](#5-common)
6. [Catalog](#6-catalog)
7. [Orders](#7-orders)
8. [Sales](#8-sales)
9. [CashRegister](#9-cashregister)
10. [Delivery](#10-delivery)
11. [Kitchen (impressão)](#11-kitchen-impressão)
12. [Tenancy e Identity](#12-tenancy-e-identity)
13. [Decisões em aberto](#13-decisões-em-aberto)
14. [Fase 2 (resumo)](#14-fase-2-resumo)

---

## 1. Antes de começar: 9 palavras

| Palavra | O que significa | Como reconhecer |
|---|---|---|
| **Entidade** | Coisa que tem identidade própria e muda com o tempo. Tem `Id`. | Dois com os mesmos dados continuam sendo coisas diferentes (dois pedidos iguais são dois pedidos). |
| **Objeto de valor** | Coisa definida só pelos seus valores. Sem `Id`, imutável. | Dois com os mesmos dados são iguais (duas notas de R$ 10). |
| **Agregado** | Um grupo de classes que muda junto. Tem uma **raiz**, a única porta de entrada. | Você não mexe no `OrderItem` direto; pede ao `Order`. |
| **Raiz do agregado** | A entidade principal do grupo. É a única que outras partes do sistema guardam por id. | `Order` é raiz; `OrderItem` é filha. |
| **Invariante** | Regra que nunca pode ficar falsa. | "Total nunca é negativo." |
| **Guarda** | O `if` no começo do método que recusa a operação. | `if (Status != Open) throw ...` |
| **Evento de domínio** | Aviso de que algo importante aconteceu, para outros módulos reagirem. | "Pedido confirmado" → cozinha, impressão, estoque. |
| **Snapshot** | Cópia dos dados no momento da operação. | O pedido copia o nome e o preço do produto. |
| **Idempotência** | Repetir a mesma operação não duplica o efeito. | Clicar duas vezes em "finalizar" cria uma venda só. |

---

## 2. Como ler uma ficha

Toda ficha tem as mesmas partes, e cada parte vira um pedaço de código:

| Parte da ficha | Vira no código |
|---|---|
| **Tipo** | `sealed class` (entidade), `sealed record` (objeto de valor) ou `enum`. |
| **Propriedades** | `public Tipo Nome { get; private set; }` |
| **Calculadas** | `public Tipo Nome => expressão;` (sem `set`) |
| **Listas** | campo `private readonly List<T> _itens = [];` + `public IReadOnlyCollection<T> Itens => _itens;` |
| **Criação** | construtor `private` + método `public static Classe Create(...)` que valida |
| **Métodos** | `public void Verbo(...)` com as guardas no começo |
| **Recusa quando** | `throw new DomainException("mensagem")` |
| **Evento** | `RaiseEvent(new NomeDoEvento(...))` (método do `AggregateRoot`) |
| **Testes** | um `[Fact]` ou `[Theory]` por linha |

**Tipos usados nas fichas**

| Na ficha | Tipo C# | Quando |
|---|---|---|
| texto | `string` | nomes, motivos, códigos |
| texto opcional | `string?` | pode ficar vazio |
| id | `Guid` | id próprio e id de outro agregado |
| inteiro | `int` | quantidade de itens, minutos, número do pedido |
| dinheiro | `Money` | qualquer valor em reais — nunca `decimal` solto |
| sim/não | `bool` | só dois estados |
| instante | `DateTime` (sempre UTC) | quando algo aconteceu |
| data | `DateOnly` | data de operação, sem hora |
| estados | `enum` | três ou mais estados |

---

## 3. Regras que valem para todas as classes

Escreva estas regras uma vez na cabeça; elas não se repetem nas fichas.

1. **Nada de `set` público.** O estado só muda por métodos com nome de negócio
   (`Confirm()`, não `Status = ...`).
2. **Ninguém cria objeto inválido.** Construtor `private`; a criação passa pelo
   `Create`, que valida tudo.
3. **Cada verbo da especificação vira um método.** "Editar" não vira `Update`
   genérico; vira `Rename`, `ChangePrice` etc. — cada um valida só o que muda.
4. **Regra violada = `DomainException`** com mensagem em português, que a tela
   possa mostrar.
5. **O Domain não pega a hora sozinho.** Nunca use `DateTime.Now`/`UtcNow`
   dentro das classes; receba `DateTime nowUtc` como parâmetro. Assim o teste
   controla o relógio.
6. **Nada é apagado.** Não existe método `Delete` em venda, pagamento, caixa ou
   movimento. Correção = estorno ou ajuste, que é um registro novo.
7. **Outro agregado = só o id.** O `Order` guarda `ProductId`, nunca um objeto
   `Product`.
8. **Todo agregado operacional tem `TenantId`**, e os de unidade têm
   `EstablishmentId`. Os dois são obrigatórios e nunca mudam.
9. **O Domain não sabe de banco nem de HTTP.** Sem EF Core, sem atributos
   (`[Required]`, `[Key]`), sem ASP.NET.
10. **Permissão é checada fora.** A camada Application verifica se o usuário
    pode; o Domain recebe o que precisa para manter a regra (ex.: quem aprovou
    o desconto).

---

## 4. Ordem de implementação

Marque conforme for terminando. Cada item depende só dos anteriores.

- [ ] **Common:** `DomainException`, `Money`
- [ ] **Catalog:** `Category`
- [ ] **Common:** `Entity` (depois da 1ª entidade, quando o `Id` começar a repetir)
- [ ] **Common:** `AggregateRoot`, `IDomainEvent`, `SalesChannel` (o `Product` precisa deles)
- [ ] **Catalog:** `Product`, `ProductOptionGroup`, `ProductOption`, `SelectedOption`
- [ ] **Common:** `Actor` (o `Order` precisa dele)
- [ ] **Orders:** enums, `OrderItemOption`, `OrderItem`, `OrderDiscount`, `OrderFee`, `OrderStatusHistory`, `Order`
- [ ] **Sales:** enums, `Payment`, `Refund`, `Sale`
- [ ] **CashRegister:** enums, `CashMovement`, `CashClosing`, `CashSession`
- [ ] **Delivery:** `Address`, `DeliveryZone`
- [ ] **Kitchen:** `PrintJob`
- [ ] **Tenancy:** `Tenant`, `Establishment`
- [ ] **Identity:** `User`, `Role`, `Membership`, `Permissions`, `AuditEntry`

**Pastas** (dentro de `src/tavero.Domain/`): `Common`, `Catalog`, `Orders`,
`Sales`, `CashRegister`, `Delivery`, `Kitchen`, `Tenancy`, `Identity`. Crie
cada uma quando for usar. Os testes espelham as mesmas pastas em
`tests/tavero.Domain.Tests/`.

---

## 5. Common

Peças usadas por todos os módulos.

### `DomainException`

**Tipo:** classe de exceção · herda de `Exception`

- Recebe a mensagem no construtor. Mais nada.
- É a exceção que todas as guardas lançam.

---

### `Money`

**Tipo:** objeto de valor (`sealed record`) · **Origem:** regras T11 e T12

**Propriedades**

| Propriedade | Tipo | Regra |
|---|---|---|
| `Amount` | `decimal` | Sempre arredondado para 2 casas, `MidpointRounding.AwayFromZero`. Pode ser negativo. |
| `Currency` | `string` | Código de 3 letras, maiúsculo. Padrão `"BRL"`. |

**Criação**

- `Of(decimal amount, string currency = "BRL")`
- `Zero(string currency = "BRL")`
- Recusa quando: moeda vazia ou com tamanho diferente de 3.

**Métodos**

| Método | Faz | Recusa quando |
|---|---|---|
| `Add(Money)` / operador `+` | soma | moedas diferentes |
| `Subtract(Money)` / operador `-` | subtrai | moedas diferentes |
| `Multiply(decimal)` / operador `*` | multiplica (preço × quantidade) | — |
| `Percentage(decimal percent)` | calcula `percent`% do valor | — |
| `Negate()` | inverte o sinal | — |
| `CompareTo(Money)` / `<` `>` `<=` `>=` | compara | moedas diferentes |
| `static Sum(IEnumerable<Money>)` | soma uma lista; lista vazia dá zero | moedas diferentes |

**Calculadas:** `IsZero`, `IsPositive`, `IsNegative`.

**Por que pode ser negativo:** a diferença de caixa e o estorno são negativos.
A regra "total ≥ 0" é do `Order`, não do `Money`.

**Testes**

- [ ] `Of(2.675m)` vira `2.68`; `Of(0.005m)` vira `0.01`
- [ ] `Of(10m)` é igual a `Of(10.00m)`
- [ ] soma e subtração corretas
- [ ] BRL + USD lança `DomainException`
- [ ] `Of(33.33m).Percentage(10)` dá `3.33`
- [ ] soma de lista vazia é zero
- [ ] moeda `"R$"` lança `DomainException`

---

### `Entity`

**Tipo:** classe base `abstract`

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | Gerado com `Guid.NewGuid()` na criação. Nunca muda. |

- Duas entidades são iguais quando têm o mesmo `Id` (sobrescreva `Equals` e
  `GetHashCode`).
- Crie esta classe **depois** de escrever a primeira entidade, quando perceber
  que o `Id` se repete.

---

### `AggregateRoot`

**Tipo:** classe base `abstract` · herda de `Entity`

| Membro | Tipo | Regra |
|---|---|---|
| `_domainEvents` | `List<IDomainEvent>` privada | guarda os eventos gerados |
| `DomainEvents` | `IReadOnlyCollection<IDomainEvent>` | leitura da lista |
| `RaiseEvent(IDomainEvent)` | `protected` | só a própria raiz adiciona eventos |
| `ClearDomainEvents()` | `public` | a Infrastructure chama depois de publicar |

O controle de concorrência (versão) fica para a Infrastructure configurar no
EF Core; o Domain não precisa saber.

---

### `IDomainEvent`

**Tipo:** interface

- Uma propriedade: `DateTime OccurredAtUtc`.
- Cada evento é um `sealed record` que implementa a interface, ex.:
  `public sealed record OrderConfirmed(Guid OrderId, DateTime OccurredAtUtc) : IDomainEvent;`

---

### `SalesChannel`

**Tipo:** `enum` · **Origem:** [RF-017, RF-048]

Por onde o pedido chegou. Usado pelo `Product` (disponibilidade) e pelo
`Order` (origem).

`Counter` (balcão) · `DineIn` (salão) · `Phone` · `WhatsApp` · `Website`
(cardápio digital) · `Marketplace` · `Other`

---

### `Actor`

**Tipo:** objeto de valor (`sealed record`) · **Origem:** [RF-005], regra T8

Quem fez a ação: um usuário, uma integração ou o próprio sistema.

| Propriedade | Tipo | Regra |
|---|---|---|
| `Type` | `ActorType` (enum: `User`, `Integration`, `System`) | obrigatório |
| `UserId` | `Guid?` | preenchido só quando `Type = User` |
| `Name` | `string?` | nome da integração quando `Type = Integration` |

**Criação:** `Actor.User(Guid userId)`, `Actor.Integration(string name)`,
`Actor.System()`.

Recusa quando: `User` com `Guid.Empty`; `Integration` sem nome.

---

## 6. Catalog

### `Category`

**Tipo:** entidade (raiz) · **Pasta:** `Catalog/` · **Origem:** [RF-015]

**Propriedades**

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | gerado na criação |
| `TenantId` | `Guid` | obrigatório |
| `Name` | `string` | obrigatório, sem espaços nas pontas, até 100 caracteres [decidir] |
| `IsActive` | `bool` | nasce `true` |

**Criação:** `Create(Guid tenantId, string name)`

- Recusa quando: `tenantId` vazio; nome vazio ou com mais de 100 caracteres.

**Métodos**

| Método | Faz | Recusa quando |
|---|---|---|
| `Rename(string name)` | troca o nome | nome inválido |
| `Activate()` | `IsActive = true` | — |
| `Deactivate()` | `IsActive = false` | — |

**Regra de negócio:** produto de categoria inativa não pode ser pedido
[decidir]. Quem confere isso é a Application, ao montar o pedido.

**Testes**

- [ ] nasce ativa
- [ ] sem nome lança exceção
- [ ] sem tenant lança exceção
- [ ] `Rename` troca o nome; com nome vazio lança exceção
- [ ] `Deactivate` e `Activate` mudam `IsActive`

---

### `Product`

**Tipo:** entidade (raiz do agregado) · **Pasta:** `Catalog/` ·
**Origem:** [RF-016 a RF-019]

**Propriedades**

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | gerado na criação |
| `TenantId` | `Guid` | obrigatório |
| `CategoryId` | `Guid` | obrigatório |
| `Name` | `string` | obrigatório, até 150 caracteres [decidir] |
| `Description` | `string?` | opcional, até 500 caracteres [decidir] |
| `Code` | `string?` | código interno, opcional. Único por tenant — **a Application confere** (precisa consultar o banco) |
| `ImageUrl` | `string?` | opcional |
| `Price` | `Money` | ≥ 0 |
| `IsActive` | `bool` | nasce `true` |
| `OptionGroups` | lista de `ProductOptionGroup` | grupos de adicionais |
| `Unavailabilities` | lista de `ProductUnavailability` | onde o produto **não** está disponível |

**Criação:** `Create(Guid tenantId, Guid categoryId, string name, Money price, string? description, string? code)`

- Recusa quando: `tenantId` ou `categoryId` vazios; nome inválido; preço negativo.

**Métodos**

| Método | Faz | Recusa quando |
|---|---|---|
| `ChangeDetails(name, description, code)` | troca nome, descrição e código | nome inválido |
| `ChangePrice(Money newPrice, DateTime nowUtc)` | troca o preço e gera `ProductPriceChanged` | preço negativo; preço igual ao atual (não gera evento à toa) |
| `ChangeImage(string? url)` | troca a imagem | — |
| `MoveToCategory(Guid categoryId)` | troca a categoria | id vazio |
| `Activate()` / `Deactivate()` | muda `IsActive` | — |
| `AddOptionGroup(name, min, max)` | cria um grupo e devolve ele | regras do grupo (ver ficha abaixo); nome repetido no produto |
| `MarkUnavailable(Guid establishmentId, SalesChannel channel)` | adiciona na lista de indisponíveis | id vazio. Se já estiver na lista, não faz nada |
| `MarkAvailable(Guid establishmentId, SalesChannel channel)` | remove da lista de indisponíveis | — |
| `IsAvailableFor(Guid establishmentId, SalesChannel channel)` | devolve `bool`: ativo **e** fora da lista de indisponíveis | — |
| `ValidateSelection(establishmentId, channel, IReadOnlyCollection<SelectedOption>)` | confere se o produto pode ser pedido com essas opções | ver "Validação da seleção" |

**Disponibilidade [RF-017] [decidir]:** o produto está disponível em toda
unidade e canal, **a menos que** esteja na lista de indisponíveis. Assim, um
produto novo já aparece em tudo, e o gerente só marca as exceções.

**Validação da seleção** — lança `DomainException` quando:

1. o produto está inativo;
2. o produto está indisponível naquela unidade/canal;
3. alguma opção escolhida não pertence a nenhum grupo do produto;
4. alguma opção escolhida está inativa;
5. em algum grupo, a soma das quantidades escolhidas ficou abaixo do
   `MinSelection` ou acima do `MaxSelection`.

**Evento:** `ProductPriceChanged(ProductId, OldPrice, NewPrice, OccurredAtUtc)`
— base do histórico de preços [RF-024].

**Regras de negócio**

- Mudar o preço **não altera pedidos já confirmados**: o pedido guarda a cópia
  do preço (snapshot).
- Disponibilidade por canal **não mexe no estoque**.

**Testes**

- [ ] nasce ativo e com preço
- [ ] preço negativo lança exceção
- [ ] `ChangePrice` gera `ProductPriceChanged`; preço igual não gera
- [ ] `MarkUnavailable` faz `IsAvailableFor` devolver `false` só naquela unidade/canal
- [ ] produto inativo: `IsAvailableFor` devolve `false` em tudo
- [ ] `ValidateSelection`: cada um dos 5 casos de recusa
- [ ] `ValidateSelection`: seleção correta não lança nada

---

### `ProductOptionGroup`

**Tipo:** entidade filha de `Product` · **Origem:** [RF-018, RF-019]

Ex.: "Escolha o pão" (obrigatório, 1 opção) ou "Adicionais" (opcional, até 5).

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | gerado na criação |
| `Name` | `string` | obrigatório |
| `MinSelection` | `int` | ≥ 0 |
| `MaxSelection` | `int` | ≥ 1 e ≥ `MinSelection` |
| `IsRequired` | `bool` (calculada) | `MinSelection >= 1` |
| `Options` | lista de `ProductOption` | |

**Criação:** `internal` — só o `Product` cria (via `AddOptionGroup`).

**Métodos**

| Método | Faz | Recusa quando |
|---|---|---|
| `AddOption(string name, Money price)` | cria uma opção e devolve ela | nome vazio ou repetido no grupo; preço negativo |
| `ChangeLimits(int min, int max)` | troca os limites | regras de `MinSelection`/`MaxSelection` |

**Testes**

- [ ] `min = 2, max = 1` lança exceção
- [ ] `max = 0` lança exceção
- [ ] `min = 1` deixa `IsRequired = true`

---

### `ProductOption`

**Tipo:** entidade filha de `ProductOptionGroup`

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | gerado na criação |
| `Name` | `string` | obrigatório |
| `Price` | `Money` | preço adicional, ≥ 0 (pode ser zero) |
| `IsActive` | `bool` | nasce `true` |

**Métodos:** `Activate()`, `Deactivate()`, `ChangePrice(Money)` (recusa negativo).

Opção não é apagada: é desativada, porque pedidos antigos podem citar ela.

---

### `SelectedOption`

**Tipo:** objeto de valor (`sealed record`)

O que o cliente escolheu, usado em `ValidateSelection`.

| Propriedade | Tipo | Regra |
|---|---|---|
| `OptionId` | `Guid` | obrigatório |
| `Quantity` | `int` | ≥ 1 |

---

## 7. Orders

O coração do sistema: todo pedido, de qualquer canal, é um `Order`.

### Enums

**`OrderType`** — como o pedido será entregue ao cliente [decidir]:
`Counter` (balcão, consome ou leva na hora) · `Pickup` (retirada) ·
`Delivery` (entrega) · `DineIn` (mesa)

> **Origem ≠ tipo.** Um pedido por WhatsApp (`SalesChannel.WhatsApp`) pode ser
> retirada ou entrega. Por isso são dois enums.

**`OrderStatus`** [RF-050]:
`Received` · `AwaitingPayment` · `PaymentFailed` · `Confirmed` · `Preparing` ·
`Ready` · `OutForDelivery` · `Completed` · `Rejected` · `Cancelled`

**`OrderFeeType`:** `Delivery` · `Service` · `Other`

**`DiscountType`:** `Fixed` (valor) · `Percentage`

---

### `OrderItemOption`

**Tipo:** objeto de valor (`sealed record`) · cópia da opção no momento do pedido

| Propriedade | Tipo | Regra |
|---|---|---|
| `OptionId` | `Guid` | id da opção no catálogo (só referência) |
| `Name` | `string` | cópia do nome |
| `UnitPrice` | `Money` | cópia do preço, ≥ 0 |
| `Quantity` | `int` | ≥ 1 |
| `Total` | `Money` (calculada) | `UnitPrice × Quantity` |

---

### `OrderItem`

**Tipo:** entidade filha de `Order` · **Origem:** [RF-026, RF-027]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | gerado na criação |
| `ProductId` | `Guid` | só referência ao catálogo |
| `ProductName` | `string` | **cópia** do nome |
| `UnitPrice` | `Money` | **cópia** do preço, ≥ 0 |
| `Quantity` | `int` | ≥ 1 |
| `Notes` | `string?` | observação ("sem cebola"), até 200 caracteres [decidir] |
| `Options` | lista de `OrderItemOption` | cópia das opções |
| `Subtotal` | `Money` (calculada) | `(UnitPrice + soma dos Total das opções) × Quantity` |

**Criação e métodos:** `internal` — só o `Order` cria e altera, porque
mudar um item muda o total do pedido.

> **Como o pedido recebe os dados do produto sem conhecer o `Product`?**
> A Application busca o `Product`, chama `ValidateSelection`, e passa para
> `Order.AddItem` os valores copiados (id, nome, preço, opções).

---

### `OrderDiscount`

**Tipo:** objeto de valor (`sealed record`) · **Origem:** [RF-028]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Type` | `DiscountType` | |
| `Value` | `decimal` | `Fixed`: valor em reais > 0. `Percentage`: > 0 e ≤ 100 |
| `Reason` | `string` | obrigatório [decidir] |
| `AppliedBy` | `Guid` | usuário que aplicou |
| `ApprovedBy` | `Guid?` | quem aprovou, quando passou do limite do operador |

**Método:** `CalculateAmount(Money subtotal)` → `Money`

- `Fixed`: o valor, **limitado ao subtotal** (o total nunca fica negativo).
- `Percentage`: `subtotal.Percentage(Value)`.

---

### `OrderFee`

**Tipo:** objeto de valor (`sealed record`) · **Origem:** [RF-029]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Type` | `OrderFeeType` | |
| `Description` | `string` | obrigatório |
| `Amount` | `Money` | ≥ 0 |

---

### `OrderStatusHistory`

**Tipo:** entidade filha de `Order`, imutável · **Origem:** [RF-051]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `From` | `OrderStatus?` | `null` no registro de criação |
| `To` | `OrderStatus` | |
| `Actor` | `Actor` | quem mudou (usuário ou integração) |
| `Reason` | `string?` | obrigatório em `Rejected` e `Cancelled` |
| `OccurredAtUtc` | `DateTime` | |

Só é criada pelo `Order`, dentro de cada transição. Nunca é alterada.

---

### `Order`

**Tipo:** entidade (raiz do agregado) · **Pasta:** `Orders/` ·
**Origem:** [RF-046 a RF-053]

**Propriedades**

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | gerado na criação |
| `TenantId` | `Guid` | obrigatório |
| `EstablishmentId` | `Guid` | obrigatório |
| `Number` | `int` | número legível, > 0. **Gerado fora do Domain** (sequência no banco) e recebido no `Create` [RF-049] |
| `BusinessDate` | `DateOnly` | data de operação local da unidade. `Number` é único por unidade + data [decidir] |
| `Channel` | `SalesChannel` | origem [RF-048] |
| `Type` | `OrderType` | balcão, retirada, entrega, mesa |
| `Status` | `OrderStatus` | nasce `Received` |
| `IdempotencyKey` | `string` | obrigatório. Único por tenant — a Application confere antes de criar |
| `ExternalReference` | `string?` | id do pedido no marketplace/integração |
| `CustomerName` | `string?` | obrigatório em `Pickup` e `Delivery` [RF-062] |
| `CustomerPhone` | `string?` | obrigatório em `Delivery` [RF-062] |
| `DeliveryAddress` | `Address?` | obrigatório em `Delivery` |
| `DeliveryZoneId` | `Guid?` | zona usada para a taxa |
| `EstimatedMinutes` | `int?` | prazo estimado [RF-094] |
| `Items` | lista de `OrderItem` | |
| `Discount` | `OrderDiscount?` | no máximo um desconto por pedido [decidir] |
| `Fees` | lista de `OrderFee` | entrega, serviço etc. |
| `History` | lista de `OrderStatusHistory` | |
| `CreatedAtUtc` | `DateTime` | |
| `ConfirmedAtUtc` | `DateTime?` | preenchido em `Confirm` |

**Calculadas** (o total **nunca** é recebido de fora — regra T3)

| Propriedade | Cálculo |
|---|---|
| `Subtotal` | soma dos `Subtotal` dos itens |
| `DiscountAmount` | `Discount?.CalculateAmount(Subtotal)` ou zero |
| `FeesTotal` | soma dos `Amount` das taxas |
| `Total` | `Subtotal − DiscountAmount + FeesTotal` |
| `IsEditable` | `Status == Received` |

**Criação:** `Create(tenantId, establishmentId, number, businessDate, channel, type, idempotencyKey, actor, nowUtc)`

- Recusa quando: algum id vazio; `number ≤ 0`; `idempotencyKey` vazia.
- Nasce em `Received`, grava o primeiro `OrderStatusHistory` (`From = null`) e
  gera `OrderCreated`.

**Métodos de montagem** — só funcionam com `IsEditable` (status `Received`).
Depois de confirmado, o pedido fica congelado [RF-027].

| Método | Faz | Recusa quando |
|---|---|---|
| `AddItem(productId, productName, unitPrice, quantity, notes, options)` | adiciona um item com os dados copiados; devolve o item | não editável; quantidade < 1; preço negativo |
| `ChangeItemQuantity(Guid itemId, int quantity)` | troca a quantidade | não editável; item não existe; quantidade < 1 |
| `ChangeItemNotes(Guid itemId, string? notes)` | troca a observação | não editável; item não existe |
| `RemoveItem(Guid itemId)` | remove o item | não editável; item não existe |
| `ApplyDiscount(OrderDiscount discount, Money operatorLimit)` | aplica o desconto | não editável; já tem desconto; desconto calculado maior que `operatorLimit` **e** `ApprovedBy` vazio |
| `RemoveDiscount()` | tira o desconto | não editável |
| `SetCustomer(string? name, string? phone)` | dados do cliente | não editável |
| `SetDelivery(Address address, Guid zoneId, Money fee, int estimatedMinutes)` | define endereço, zona, prazo e a taxa de entrega (substitui a anterior) | não editável; tipo diferente de `Delivery`; taxa negativa; prazo ≤ 0 |
| `AddFee(OrderFee fee)` | adiciona taxa/acréscimo | não editável |

**Transições de status** — cada método confere o status atual, muda o status,
grava um `OrderStatusHistory` e gera o evento. Fora da tabela →
`DomainException` [decidir: tabela sugerida].

| Método | De → Para | Recusa também quando | Evento |
|---|---|---|---|
| `Confirm(actor, nowUtc)` | `Received` ou `AwaitingPayment` → `Confirmed` | sem itens; `Delivery` sem endereço; `Pickup`/`Delivery` sem nome; `Delivery` sem telefone | `OrderConfirmed` |
| `RequestPayment(actor, nowUtc)` | `Received` ou `PaymentFailed` → `AwaitingPayment` | sem itens | — |
| `MarkPaymentFailed(actor, nowUtc)` | `AwaitingPayment` → `PaymentFailed` | — | — |
| `Reject(reason, actor, nowUtc)` | `Received` → `Rejected` | motivo vazio | `OrderRejected` |
| `StartPreparing(actor, nowUtc)` | `Confirmed` → `Preparing` | — | `OrderStatusChanged` |
| `MarkReady(actor, nowUtc)` | `Preparing` → `Ready` | — | `OrderStatusChanged` |
| `DispatchForDelivery(actor, nowUtc)` | `Ready` → `OutForDelivery` | tipo diferente de `Delivery` | `OrderStatusChanged` |
| `Complete(actor, nowUtc)` | `Ready` → `Completed` (balcão, retirada, mesa) ou `OutForDelivery` → `Completed` (entrega) | `Delivery` saindo de `Ready` (precisa passar por `OutForDelivery`) | `OrderCompleted` |
| `Cancel(reason, actor, nowUtc)` | qualquer status **não final** → `Cancelled` | motivo vazio | `OrderCancelled` |

**Status finais:** `Completed`, `Rejected`, `Cancelled`. Nenhum método sai deles.

**Fluxos por tipo**

```text
Balcão / retirada / mesa:  Received → Confirmed → Preparing → Ready → Completed
Entrega:                   Received → Confirmed → Preparing → Ready → OutForDelivery → Completed
Pagamento online antes:    Received → AwaitingPayment → Confirmed → ...
                                        ↕
                                   PaymentFailed
```

**Venda de balcão no PDV:** o pedido é criado e confirmado na mesma operação
em que a venda é finalizada.

**Eventos** (`sealed record` em `Orders/Events/`)

| Evento | Dados | Quem reage |
|---|---|---|
| `OrderCreated` | `OrderId`, `EstablishmentId` | tela de pedidos (SignalR) |
| `OrderConfirmed` | `OrderId`, `EstablishmentId` | cozinha, impressão, estoque (Fase 2) |
| `OrderStatusChanged` | `OrderId`, `From`, `To` | telas em tempo real |
| `OrderRejected` | `OrderId`, `Reason` | notificação ao cliente |
| `OrderCancelled` | `OrderId`, `Reason`, `PreviousStatus` | estorno de estoque e benefícios (Fase 2) |
| `OrderCompleted` | `OrderId` | relatórios |

Todos têm `OccurredAtUtc`.

**Testes**

- [ ] nasce `Received` com um registro no histórico
- [ ] `Subtotal` e `Total` corretos com itens, opções, desconto e taxa
- [ ] desconto fixo maior que o subtotal deixa o total em zero, não negativo
- [ ] desconto acima do limite sem aprovador lança exceção; com aprovador passa
- [ ] `AddItem` depois de `Confirm` lança exceção
- [ ] `Confirm` sem itens lança exceção
- [ ] `Confirm` de entrega sem endereço lança exceção
- [ ] `SetDelivery` em pedido de balcão lança exceção
- [ ] fluxo completo de balcão e de entrega
- [ ] `DispatchForDelivery` em retirada lança exceção
- [ ] `Complete` de entrega saindo de `Ready` lança exceção
- [ ] `Cancel` sem motivo lança exceção
- [ ] `Cancel` de pedido `Completed` lança exceção
- [ ] cada transição grava histórico com ator e motivo
- [ ] cada transição gera o evento certo

---

## 8. Sales

A parte financeira da venda. O `Order` diz **o que** foi pedido e quanto
custa; a `Sale` diz **como foi pago**.

### Enums

**`PaymentMethod`** [RF-031]: `Cash` (dinheiro) · `Pix` · `CreditCard` ·
`DebitCard` · `Other`

**`SaleStatus`:** `Open` · `Completed` · `Cancelled`
(`Suspended` entra na P1 [RF-034])

---

### `Payment`

**Tipo:** entidade filha de `Sale`

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `Method` | `PaymentMethod` | |
| `Amount` | `Money` | > 0 |
| `ReceivedAtUtc` | `DateTime` | |
| `RefundedAmount` | `Money` (calculada) | soma dos estornos deste pagamento |

No MVP o pagamento é **registrado manualmente** pelo operador; não há gateway
[decidir].

---

### `Refund`

**Tipo:** entidade filha de `Sale`, imutável

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `PaymentId` | `Guid` | pagamento estornado |
| `Amount` | `Money` | > 0 e ≤ o que ainda resta daquele pagamento |
| `Reason` | `string` | obrigatório |
| `RefundedBy` | `Guid` | usuário |
| `RefundedAtUtc` | `DateTime` | |

---

### `Sale`

**Tipo:** entidade (raiz) · **Pasta:** `Sales/` · **Origem:** [RF-025 a RF-036]

**Propriedades**

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `TenantId` | `Guid` | obrigatório |
| `EstablishmentId` | `Guid` | obrigatório |
| `OrderId` | `Guid` | pedido pago por esta venda |
| `CashSessionId` | `Guid` | caixa aberto do operador [decidir: venda exige caixa aberto] |
| `OperatorId` | `Guid` | quem vendeu [RF-030] |
| `AmountDue` | `Money` | cópia do `Total` do pedido, > 0 |
| `Status` | `SaleStatus` | nasce `Open` |
| `IdempotencyKey` | `string` | obrigatório. Único por tenant — reenviar não cria duas vendas |
| `Payments` | lista de `Payment` | |
| `Refunds` | lista de `Refund` | |
| `CompletedAtUtc` | `DateTime?` | |
| `CancelledAtUtc` | `DateTime?` | |
| `CancelReason` | `string?` | |
| `CancelledBy` | `Guid?` | |

**Calculadas**

| Propriedade | Cálculo |
|---|---|
| `TotalPaid` | soma dos pagamentos |
| `CashPaid` | soma dos pagamentos em `Cash` |
| `Remaining` | `AmountDue − TotalPaid`, nunca abaixo de zero |
| `Change` (troco) | `TotalPaid − AmountDue` quando positivo; senão zero |

**Criação:** `Create(tenantId, establishmentId, orderId, cashSessionId, operatorId, Money amountDue, idempotencyKey)`

- Recusa quando: algum id vazio; `amountDue ≤ 0`; chave vazia.

**Métodos**

| Método | Faz | Recusa quando |
|---|---|---|
| `AddPayment(PaymentMethod method, Money amount, DateTime nowUtc)` | registra um pagamento | status ≠ `Open`; valor ≤ 0; `Remaining` já é zero; forma **não dinheiro** com valor maior que `Remaining` |
| `RemovePayment(Guid paymentId)` | tira um pagamento lançado errado | status ≠ `Open`; pagamento não existe |
| `Complete(DateTime nowUtc)` | finaliza a venda; gera `SaleCompleted` | status ≠ `Open`; `TotalPaid < AmountDue`; `Change > CashPaid` |
| `Cancel(string reason, Guid userId, DateTime nowUtc)` | cancela: cria um `Refund` do valor restante de cada pagamento; gera `SaleCancelled` [RF-036] | status ≠ `Completed`; motivo vazio |
| `RefundPayment(Guid paymentId, Money amount, string reason, Guid userId, DateTime nowUtc)` | estorno parcial de um pagamento; gera `PaymentRefunded` | status ≠ `Completed`; pagamento não existe; valor ≤ 0 ou maior que o que resta do pagamento; motivo vazio |

**Regras do troco** [decidir]

- Só existe troco com pagamento em dinheiro.
- Pix e cartão não podem passar do que falta pagar.
- O troco nunca é maior que o dinheiro recebido.

Exemplo: total R$ 50; cliente paga R$ 20 no Pix e entrega R$ 50 em dinheiro.
`TotalPaid = 70`, `Change = 20`, `CashPaid = 50` → válido.

**Regras de negócio**

- O cancelamento **mantém a venda** e registra estornos; nada é apagado.
- Desconto e permissão de desconto ficam no `Order` (ver `ApplyDiscount`).

**Eventos:** `SaleCompleted(SaleId, OrderId, CashSessionId)`,
`SaleCancelled(SaleId, OrderId, Reason)`,
`PaymentRefunded(SaleId, PaymentId, Amount)`. O caixa reage a eles para
registrar os movimentos.

**Testes**

- [ ] pagar exatamente o total e finalizar
- [ ] pagar com duas formas (Pix + dinheiro)
- [ ] dinheiro acima do total gera troco
- [ ] Pix acima do restante lança exceção
- [ ] `Complete` com pagamento faltando lança exceção
- [ ] `AddPayment` depois de `Complete` lança exceção
- [ ] `Cancel` cria estornos e mantém os pagamentos
- [ ] `Cancel` sem motivo lança exceção
- [ ] `RefundPayment` parcial; estornar mais do que resta lança exceção

---

## 9. CashRegister

### Enums

**`CashSessionStatus`:** `Open` · `Closed` (`Reviewed` entra na P1 [RF-044])

**`CashMovementType`**

| Valor | O que é | Sinal |
|---|---|---|
| `Sale` | recebimento de venda | + |
| `Refund` | estorno de venda | − |
| `Supply` | suprimento (colocar dinheiro no caixa) | + |
| `Withdrawal` | sangria (tirar dinheiro do caixa) | − |
| `ManualIn` | entrada manual | + |
| `ManualOut` | saída manual | − |

---

### `CashMovement`

**Tipo:** entidade filha de `CashSession`, imutável · **Origem:** [RF-040, RF-041]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `Type` | `CashMovementType` | |
| `Method` | `PaymentMethod` | `Supply`, `Withdrawal`, `ManualIn` e `ManualOut` são sempre `Cash` |
| `Amount` | `Money` | > 0 (o sinal vem do tipo) |
| `SignedAmount` | `Money` (calculada) | `Amount` positivo ou negativo, conforme o tipo |
| `Reason` | `string?` | **obrigatório** em `Supply`, `Withdrawal`, `ManualIn`, `ManualOut` |
| `SaleId` | `Guid?` | obrigatório em `Sale` e `Refund` |
| `UserId` | `Guid` | quem registrou |
| `OccurredAtUtc` | `DateTime` | |

**Venda em dinheiro com troco:** o movimento registra o valor **líquido**
(recebido − troco). Ex.: recebeu R$ 100, troco R$ 30 → movimento de R$ 70.

---

### `CashClosingLine`

**Tipo:** objeto de valor (`sealed record`)

| Propriedade | Tipo | Regra |
|---|---|---|
| `Method` | `PaymentMethod` | |
| `Expected` | `Money` | calculado pelo sistema |
| `Counted` | `Money` | informado pelo operador, ≥ 0 |
| `Difference` | `Money` (calculada) | `Counted − Expected` (negativo = faltou) |

---

### `CashClosingAdjustment`

**Tipo:** entidade filha de `CashSession`, imutável · correção depois do fechamento [decidir]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `Method` | `PaymentMethod` | |
| `Amount` | `Money` | ≠ 0 (pode ser negativo) |
| `Reason` | `string` | obrigatório |
| `UserId` | `Guid` | quem lançou |
| `ApprovedBy` | `Guid` | quem aprovou |
| `OccurredAtUtc` | `DateTime` | |

---

### `CashSession`

**Tipo:** entidade (raiz) · **Pasta:** `CashRegister/` · **Origem:** [RF-038 a RF-045]

**Propriedades**

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `TenantId` | `Guid` | obrigatório |
| `EstablishmentId` | `Guid` | obrigatório |
| `OperatorId` | `Guid` | dono do caixa [RF-039] |
| `OpeningAmount` | `Money` | valor inicial em dinheiro, ≥ 0 |
| `Status` | `CashSessionStatus` | nasce `Open` |
| `OpenedAtUtc` | `DateTime` | |
| `ClosedAtUtc` | `DateTime?` | |
| `ClosedBy` | `Guid?` | |
| `Movements` | lista de `CashMovement` | |
| `ClosingLines` | lista de `CashClosingLine` | vazia até fechar |
| `Adjustments` | lista de `CashClosingAdjustment` | só depois de fechar |

**Calculada:** `ExpectedFor(PaymentMethod method)` → `Money`

- `Cash`: `OpeningAmount` + soma dos `SignedAmount` dos movimentos em dinheiro.
- Outras formas: soma dos `SignedAmount` dos movimentos daquela forma.

**Criação:** `Open(tenantId, establishmentId, operatorId, Money openingAmount, DateTime nowUtc)`

- Recusa quando: algum id vazio; valor inicial negativo.
- Gera `CashSessionOpened`.
- **Um caixa aberto por operador/unidade** [decidir]: a Application consulta
  o banco antes de abrir (o Domain não enxerga outros caixas).

**Métodos** — todos, menos `AddAdjustment`, recusam com o caixa fechado
[critério da seção 8 da especificação].

| Método | Faz | Recusa também quando |
|---|---|---|
| `RegisterSale(Guid saleId, PaymentMethod method, Money amount, Guid userId, DateTime nowUtc)` | movimento `Sale` | valor ≤ 0 |
| `RegisterRefund(Guid saleId, PaymentMethod method, Money amount, Guid userId, DateTime nowUtc)` | movimento `Refund` | valor ≤ 0 |
| `Supply(Money amount, string reason, Guid userId, DateTime nowUtc)` | suprimento | valor ≤ 0; motivo vazio |
| `Withdraw(Money amount, string reason, Guid userId, DateTime nowUtc)` | sangria | valor ≤ 0; motivo vazio; valor maior que `ExpectedFor(Cash)` [decidir] |
| `RegisterManualIn(Money amount, string reason, Guid userId, DateTime nowUtc)` | entrada manual | valor ≤ 0; motivo vazio |
| `RegisterManualOut(Money amount, string reason, Guid userId, DateTime nowUtc)` | saída manual | valor ≤ 0; motivo vazio; valor maior que `ExpectedFor(Cash)` |
| `Close(IReadOnlyDictionary<PaymentMethod, Money> counted, Guid userId, DateTime nowUtc)` | cria uma `CashClosingLine` para cada forma que teve movimento ou foi informada; muda para `Closed`; gera `CashSessionClosed` | valor contado negativo; falta valor contado para alguma forma que teve movimento |
| `AddAdjustment(PaymentMethod method, Money amount, string reason, Guid userId, Guid approvedBy, DateTime nowUtc)` | correção depois do fechamento | caixa **aberto**; valor zero; motivo vazio |

**Regras de negócio**

- O fechamento **não pode ser apagado nem refeito**; correção é
  `AddAdjustment`.
- Venda cancelada ou estornada depois que o caixa fechou: o `RegisterRefund`
  é recusado, e a correção entra como `AddAdjustment`.
- Valores recebidos por entregador entram como `RegisterSale` (P1).
- Dois operadores fechando o mesmo caixa ao mesmo tempo: só um vence. Isso é
  garantido pela versão (concorrência) na Infrastructure.

**Testes**

- [ ] abre com valor inicial e status `Open`
- [ ] valor inicial negativo lança exceção
- [ ] sangria e suprimento sem motivo lançam exceção
- [ ] sangria maior que o dinheiro esperado lança exceção
- [ ] `ExpectedFor(Cash)` = inicial + vendas − sangrias + suprimentos…
- [ ] `ExpectedFor(Pix)` soma só os movimentos de Pix
- [ ] `Close` calcula esperado, contado e diferença por forma
- [ ] movimento depois de fechar lança exceção
- [ ] `Close` duas vezes lança exceção
- [ ] `AddAdjustment` com caixa aberto lança exceção

---

## 10. Delivery

### `Address`

**Tipo:** objeto de valor (`sealed record`) · **Origem:** [RF-093]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Street` | `string` | obrigatório |
| `Number` | `string` | obrigatório (texto, porque existe "s/n", "12A") |
| `Complement` | `string?` | |
| `Neighborhood` | `string` | obrigatório |
| `City` | `string` | obrigatório |
| `State` | `string` | 2 letras maiúsculas |
| `ZipCode` | `string` | 8 dígitos; guardar sem traço |
| `Reference` | `string?` | ponto de referência |

**Criação:** `Create(...)` validando cada regra acima.

---

### `DeliveryZone`

**Tipo:** entidade (raiz) · **Pasta:** `Delivery/` · **Origem:** [RF-091, RF-092, RF-094]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `TenantId` | `Guid` | obrigatório |
| `EstablishmentId` | `Guid` | obrigatório |
| `Name` | `string` | obrigatório ("Centro", "Zona Sul") |
| `Neighborhoods` | lista de `string` | bairros atendidos, sem repetição |
| `Fee` | `Money` | taxa de entrega, ≥ 0 |
| `EstimatedMinutes` | `int` | > 0 |
| `IsActive` | `bool` | nasce `true` |

**Métodos**

| Método | Faz | Recusa quando |
|---|---|---|
| `AddNeighborhood(string name)` | inclui bairro | vazio; já existe (comparar sem acento e sem diferença de maiúsculas) |
| `RemoveNeighborhood(string name)` | tira bairro | não existe |
| `ChangeFee(Money fee)` | troca a taxa | negativa |
| `ChangeEstimate(int minutes)` | troca o prazo | ≤ 0 |
| `Activate()` / `Deactivate()` | muda `IsActive` | — |
| `Covers(Address address)` | `bool`: zona ativa **e** bairro está na lista | — |

**Regra de negócio:** endereço que nenhuma zona ativa cobre é **recusado**
[decidir: ou vai para análise manual]. A Application busca as zonas da unidade,
acha a que cobre o endereço e chama `Order.SetDelivery` com a taxa e o prazo
dela. Faixa por distância entra na P1.

**Testes**

- [ ] `Covers` com bairro da lista → `true`; fora → `false`
- [ ] zona inativa → `Covers` sempre `false`
- [ ] "Centro" e "centro" contam como o mesmo bairro
- [ ] taxa negativa lança exceção

---

## 11. Kitchen (impressão)

No MVP só existe a impressão básica [RF-087 a RF-089]. O KDS completo é P1.

### `PrintJobStatus`

`Pending` · `Printed` · `Failed`

### `PrintJob`

**Tipo:** entidade (raiz) · **Pasta:** `Kitchen/`

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `TenantId` | `Guid` | obrigatório |
| `EstablishmentId` | `Guid` | obrigatório |
| `OrderId` | `Guid` | obrigatório |
| `Target` | `string` | impressora ou estação ("cozinha", "bar") |
| `IsReprint` | `bool` | `true` quando é reimpressão [RF-088] |
| `Status` | `PrintJobStatus` | nasce `Pending` |
| `Attempts` | `int` | começa em 0 |
| `LastError` | `string?` | |
| `CreatedAtUtc` | `DateTime` | |
| `PrintedAtUtc` | `DateTime?` | |

**Métodos**

| Método | Faz | Recusa quando |
|---|---|---|
| `MarkPrinted(DateTime nowUtc)` | `Pending → Printed`; soma 1 em `Attempts` | status ≠ `Pending` |
| `MarkFailed(string error, DateTime nowUtc)` | `Pending → Failed`; soma 1 em `Attempts` | status ≠ `Pending`; erro vazio |
| `Retry()` | `Failed → Pending` | status ≠ `Failed` |

**Regra de negócio:** falha de impressão **nunca** cancela nem altera o pedido.
Reimprimir cria um `PrintJob` novo com `IsReprint = true`, não um pedido novo.

---

## 12. Tenancy e Identity

Ficam por último porque os outros agregados só precisam de `TenantId` e
`EstablishmentId` como `Guid`.

### `Tenant`

**Tipo:** entidade (raiz) · **Pasta:** `Tenancy/` · **Origem:** [RF-009, RF-159 a RF-164]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `Name` | `string` | obrigatório |
| `Status` | `TenantStatus` (`Trial`, `Active`, `Suspended`, `Cancelled`) | nasce `Trial` |
| `CreatedAtUtc` | `DateTime` | |

| Método | De → Para | Recusa também quando |
|---|---|---|
| `Activate()` | `Trial` ou `Suspended` → `Active` | — |
| `Suspend(string reason)` | `Trial` ou `Active` → `Suspended` | motivo vazio |
| `Cancel(string reason)` | qualquer um, menos `Cancelled` → `Cancelled` | motivo vazio |

**Regra de negócio:** suspender ou cancelar **não apaga dados**.

---

### `EstablishmentPolicies`

**Tipo:** objeto de valor (`sealed record`) · as decisões "conforme política" da especificação

| Propriedade | Tipo | Padrão [decidir] |
|---|---|---|
| `AllowMultipleOpenCashSessionsPerOperator` | `bool` | `false` |
| `OnlineOrdersRequireManualAcceptance` | `bool` | `true` |
| `RejectAddressesOutsideZones` | `bool` | `true` (senão vai para análise manual) |

---

### `Establishment`

**Tipo:** entidade (raiz) · **Pasta:** `Tenancy/` · **Origem:** [RF-010 a RF-012]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `TenantId` | `Guid` | obrigatório |
| `Name` | `string` | obrigatório |
| `TimeZoneId` | `string` | obrigatório (ex.: `"America/Sao_Paulo"`) — para mostrar horários locais |
| `Address` | `Address?` | |
| `Phone` | `string?` | |
| `IsAcceptingOnlineOrders` | `bool` | nasce `true` |
| `Policies` | `EstablishmentPolicies` | nasce com os padrões |

| Método | Faz | Recusa quando |
|---|---|---|
| `Rename(string name)` | troca o nome | vazio |
| `ChangeContact(Address? address, string? phone)` | troca endereço e telefone | — |
| `ChangeTimeZone(string timeZoneId)` | troca o fuso | vazio |
| `PauseOnlineOrders()` | para de aceitar pedidos do cardápio digital | — |
| `ResumeOnlineOrders()` | volta a aceitar | — |
| `ChangePolicies(EstablishmentPolicies policies)` | troca as políticas | — |

---

### `User`

**Tipo:** entidade (raiz) · **Pasta:** `Identity/` · **Origem:** [RF-001, RF-002, RF-006, RF-007]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `Email` | `string` | obrigatório, formato válido, guardado em minúsculas. Único na plataforma — a Application confere [decidir] |
| `Name` | `string` | obrigatório |
| `PasswordHash` | `string` | obrigatório. **Só o hash**; quem calcula é a Infrastructure |
| `IsActive` | `bool` | nasce `true` |
| `SecurityStamp` | `Guid` | muda sempre que as sessões antigas devem cair |

| Método | Faz | Recusa quando |
|---|---|---|
| `ChangePassword(string newHash)` | troca o hash e o `SecurityStamp` | hash vazio |
| `Deactivate()` | `IsActive = false` e troca o `SecurityStamp` | já inativo |
| `Reactivate()` | `IsActive = true` | já ativo |
| `RevokeSessions()` | troca o `SecurityStamp` | — |

**Regra de negócio:** usuário inativo não inicia sessão (o login confere
`IsActive`).

---

### `Permissions`

**Tipo:** `static class` com constantes `string`

Códigos no formato `modulo.acao`. Ponto de partida para o MVP:

`catalog.manage` · `orders.create` · `orders.cancel` · `orders.change-status` ·
`sales.create` · `sales.cancel` · `sales.discount` · `sales.discount.special` ·
`cash.open` · `cash.close` · `cash.movements` · `cash.adjust` ·
`kitchen.change-status` · `delivery.manage` · `users.manage` ·
`establishment.configure` · `reports.view` · `finance.view`

---

### `Role`

**Tipo:** entidade (raiz) · **Pasta:** `Identity/` · **Origem:** [RF-003]

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `TenantId` | `Guid` | obrigatório |
| `Name` | `string` | obrigatório. Único por tenant — a Application confere |
| `Permissions` | lista de `string` | só códigos que existem em `Permissions` |

**Métodos:** `Rename(name)`, `Grant(string permission)` (recusa código
desconhecido; repetido não faz nada), `Revoke(string permission)`,
`Has(string permission)` → `bool`.

**Papéis iniciais** (criados para todo tenant novo): Proprietário,
Administrador, Gerente, Caixa, Atendente/Garçom, Cozinha, Estoquista,
Financeiro. A matriz da seção 27 da especificação diz quais permissões cada um
recebe.

---

### `Membership`

**Tipo:** entidade (raiz) · **Pasta:** `Identity/` · **Origem:** [RF-004]

O vínculo entre um usuário e um tenant.

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `TenantId` | `Guid` | obrigatório |
| `UserId` | `Guid` | obrigatório |
| `RoleIds` | lista de `Guid` | pelo menos um papel |
| `EstablishmentIds` | lista de `Guid` | unidades que o usuário acessa |
| `IsActive` | `bool` | nasce `true` |

| Método | Faz | Recusa quando |
|---|---|---|
| `AssignRole(Guid roleId)` | adiciona papel | id vazio |
| `RemoveRole(Guid roleId)` | tira papel | é o último papel |
| `GrantEstablishment(Guid establishmentId)` | dá acesso à unidade | id vazio |
| `RevokeEstablishment(Guid establishmentId)` | tira acesso | — |
| `CanAccess(Guid establishmentId)` | `bool`: ativo **e** unidade na lista | — |
| `Deactivate()` / `Reactivate()` | muda `IsActive` | — |

---

### `AuditEntry`

**Tipo:** entidade (raiz), imutável · **Pasta:** `Identity/` · **Origem:** [RF-005], regra T8

| Propriedade | Tipo | Regra |
|---|---|---|
| `Id` | `Guid` | |
| `TenantId` | `Guid` | obrigatório |
| `EstablishmentId` | `Guid?` | |
| `Actor` | `Actor` | obrigatório |
| `Action` | `string` | obrigatório ("sale.cancelled") |
| `EntityName` | `string` | obrigatório ("Sale") |
| `EntityId` | `Guid` | obrigatório |
| `Reason` | `string?` | |
| `OccurredAtUtc` | `DateTime` | |

Só tem `Create`. Nenhum método altera.

---

## 13. Decisões em aberto

Tudo marcado com **[decidir]** está aqui. Os padrões já estão aplicados nas
fichas; se mudar algum, ajuste a ficha correspondente.

| # | Decisão | Padrão adotado | Ficha |
|---|---|---|---|
| 1 | Separar origem do pedido do tipo de atendimento | sim: `SalesChannel` + `OrderType` | `Order` |
| 2 | Tabela de transições de status | a da seção 7 | `Order` |
| 3 | Pedido online: aceite manual ou automático | manual (configurável) | `EstablishmentPolicies` |
| 4 | Pagamento no MVP: manual ou gateway | registrado manualmente | `Sale` |
| 5 | Arredondamento | 2 casas, `AwayFromZero` | `Money` |
| 6 | Numeração do pedido | sequência diária por unidade | `Order` |
| 7 | Mais de um caixa aberto por operador | não | `CashSession` |
| 8 | Venda exige caixa aberto | sim | `Sale` |
| 9 | Correção depois do fechamento | `CashClosingAdjustment` com aprovador | `CashSession` |
| 10 | E-mail do usuário | único na plataforma | `User` |
| 11 | Endereço fora da área | recusar (configurável) | `DeliveryZone` |
| 12 | Produto de categoria inativa | não pode ser pedido | `Category` |
| 13 | Disponibilidade do produto | disponível em tudo, exceto onde marcado | `Product` |
| 14 | Quantos descontos por pedido | um | `Order` |
| 15 | Motivo obrigatório no desconto | sim | `OrderDiscount` |
| 16 | Sangria maior que o dinheiro do caixa | proibido | `CashSession` |
| 17 | Tamanhos de texto (nome, descrição, observação) | 100 / 150 / 500 / 200 | várias |
| 18 | Cliente global à organização ou por unidade | global (Fase 2) | `Customer` |
| 19 | Estoque no MVP | Fase 2; o `Order` já emite os eventos | `Order` |

---

## 14. Fase 2 (resumo)

Ainda não é para codar. Está aqui para você não tomar decisões no MVP que
atrapalhem depois.

**Mesas e comandas** [RF-070 a RF-080]

- `DiningArea`, `Table`, `Tab` (comanda).
- Mesa ocupada não abre de novo sem ação autorizada.
- Transferência guarda origem, destino e responsável.
- Divisão de conta soma **exatamente** o total; o centavo que sobra vai para
  uma das partes (`Money` vai precisar de um `Allocate(int parts)`).
- Comanda fechada não aceita lançamentos.

**Estoque e ficha técnica** [RF-102 a RF-114]

- Saldo calculado a partir de movimentos (`StockMovement`), nunca um campo
  editável.
- Reage a `OrderConfirmed` (baixa) e `OrderCancelled` (movimento de volta).
- Conversão de unidades (kg/g, l/ml) explícita.
- Alterar a ficha técnica não muda o consumo já registrado.

**Clientes e fidelidade** [RF-125 a RF-133]

- Vários endereços por cliente (reaproveita `Address`).
- Pontos creditados uma única vez por evento; estorno desfaz.
- Consentimento de comunicação registrado.
