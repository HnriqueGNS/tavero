# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

Tavero é um PDV SaaS multi-tenant para restaurantes: API em .NET 10 / C#, com PostgreSQL (EF Core) e SPA em React + TypeScript planejados, ainda não iniciados.

## Como colaborar

- Responda sempre em português.
- É um projeto de aprendizado: o autor escreve o código. Guie o raciocínio, mostre trechos curtos e revise. Só entregue classes inteiras ou edite o código quando ele pedir.
- Explique C# comparando com o equivalente em Node.js/Express + TypeScript.
- Quando ele pedir "verifique", releia os arquivos do disco, compile e teste o comportamento de verdade antes de responder.

## Fluxo de cada correção ou melhoria

Toda alteração passa por branch e Pull Request; nada vai direto para a `main`. **Quem aprova e faz o merge é sempre o autor**: não faça merge nem ative o auto-merge.

### 1. Avaliar antes de mexer

- Confronte o pedido com a regra de negócio (`RF-xxx`, critérios de aceite, seção 26) e diga se a mudança faz sentido para o produto. Se não fizer, explique o motivo e proponha a alternativa antes de codar.
- **Correção:** reproduza o problema primeiro. Confirme se é bug ou comportamento esperado pela regra, e identifique a causa raiz: o que acontece, em qual linha e por quê. Se não conseguir reproduzir, diga isso e não corrija por suposição.
- **Melhoria, módulo ou regra nova:** aponte o requisito de origem e o que muda no comportamento atual.

### 2. Criar a branch

Uma branch por assunto, criada a partir da `main` atualizada, no formato `<número>-<tipo>-<resumo>`:

- **número:** três dígitos, sequencial. Use o maior número entre as branches locais, as remotas e as já mescladas, mais um; a primeira é `001`.
- **tipo:** `correcao`, `modulo`, `melhoria` ou `regra` (regra de negócio nova).
- **resumo:** poucas palavras que digam do que se trata, em minúsculas, sem acentos, separadas por hífen.

Exemplos: `001-modulo-categorias`, `002-correcao-edicao-inativa-categoria`, `003-regra-estorno-em-vez-de-exclusao`.

Se houver alterações não commitadas, não as descarte nem as leve para a branch nova sem perguntar.

### 3. Testar

- **Casos de teste:** a partir da regra, cubra caminho feliz, entradas inválidas, limites (ex.: nome com 1, 100 e 101 caracteres), registro inexistente e mudanças de estado. Em correções, inclua um teste que falhe antes e passe depois.
- **Exploratórios em tela:** com o sistema rodando, use a tela como um usuário usaria, inclusive fora do roteiro (campo vazio, clique duplo, voltar, recarregar), e confira o console e as respostas da API. Enquanto não houver SPA, faça a exploração chamando a API no ar e informe que não houve teste em tela.
- Teste também o que está em volta da mudança, para achar regressões. Os casos críticos do sistema estão na seção 40 da especificação, e a definição de pronto, na 43.

### 4. Subir e abrir o Pull Request

1. Rode localmente os mesmos testes da pipeline e a exploração manual. Se algo falhar, corrija antes; não suba com erro.
2. Faça o commit só do que pertence ao assunto da branch, suba e abra o PR para a `main`. A descrição traz o que mudou, o porquê, a regra de negócio e os testes feitos.
3. Espere a pipeline (`.github/workflows/testes.yml`) terminar. Se falhar, corrija na mesma branch.
4. Com tudo verde, avise o autor, com o link do PR, que está pronto para o merge.

A pipeline roda a cada push: compila, executa os casos de teste e depois os testes exploratórios (`[Trait("Categoria", "Exploratorio")]`). Estes descobrem as rotas pelo OpenAPI, então rotas novas entram sozinhas, mas só verificam que a API não quebra. O comportamento certo de cada rota precisa de caso de teste próprio, e a exploração manual continua necessária.

### 5. Explicar

Ao terminar, explique em linguagem simples:

- o que era o problema ou a necessidade, e a regra de negócio envolvida;
- a causa e por que ela gerava aquele comportamento (em correções);
- o que mudou e por que essa solução;
- quais testes foram feitos, com o resultado de cada um, e o que não foi testado.

## Comandos

```powershell
# compilar tudo
dotnet build tavero.slnx

# subir a API em http://localhost:5277, reiniciando a cada arquivo salvo
dotnet watch --project src/tavero.Api --no-hot-reload --launch-profile http

# todos os testes
dotnet test tavero.slnx

# só os exploratórios (troque "=" por "!=" para rodar só os casos de teste)
dotnet test tests/tavero.Api.Tests --filter "Categoria=Exploratorio"

# um único teste
dotnet test tests/tavero.Domain.Tests --filter "FullyQualifiedName~NomeDaClasse.NomeDoTeste"
```

Com a API no ar, o executável em `bin/` fica bloqueado no Windows. Para compilar sem parar o `dotnet watch`, mande a saída para fora do projeto com `--artifacts-path <pasta temporária>`.

Não há linter nem `.editorconfig` configurados.

## Documentos que guiam o código

| Arquivo | Papel |
|---|---|
| `especificacao_sistema_pdv_restaurantes_dotnet.md` | Fonte das regras. Requisitos numerados `RF-xxx`; regras transversais na seção 26; permissões na 27 |
| `docs/guia-mvc-spa.md` | Versão MVC: fichas de Model, DTO, Service e Controller por módulo |
| `docs/regras-de-negocio-domain.md` | Versão DDD: fichas de entidade; decisões em aberto (`[decidir]`) na seção 13 |

Ao propor ou revisar uma regra, cite o `RF-xxx` ou a seção de origem. Se a especificação não define, diga isso em vez de apresentar a sugestão como requisito.

## Arquitetura

Os dois guias têm as mesmas regras de negócio e diferem em **onde a regra mora**. O repositório contém o começo das duas versões, que não se conectam:

- **MVC, em `src/tavero.Api` (trabalho atual).** Models são só dados (`get; set;`, sem construtor que valida, porque o ASP.NET os cria a partir do JSON). Hoje a validação fica nas rotas do `Program.cs`; o destino é `Controller → Service → DbContext`, com as regras no Service.
- **DDD, em `src/tavero.Domain` (pausado).** As entidades se protegem: `private set`, validação no construtor e nos métodos, `DomainException` quando a regra é violada. Não pode depender de EF Core nem de ASP.NET.

A Api **não referencia** o Domain, então `DomainException`, `Money` e `User` não existem nela. Não misture os dois estilos na mesma classe.

Estado atual da Api: minimal API; o módulo de categorias (RF-015) está em andamento, com uma `List<Category>` em memória, que se perde a cada reinício. O `/weatherforecast` é sobra do template.

### Regras transversais que afetam o desenho

- Todo dado operacional tem `TenantId`, obtido do usuário autenticado, nunca do JSON. Registro de outro tenant responde como não encontrado.
- Preços, descontos, taxas e totais são calculados no backend; o DTO de entrada não os recebe.
- O pedido guarda um snapshot de descrição e valores do momento da confirmação.
- Nada financeiro é apagado: correção é estorno ou ajuste.
- Dinheiro é `decimal`; instantes são gravados em UTC.

## Convenções e decisões do código

- Classes de entidade em inglês (`Category`, `User`); propriedades, métodos, DTOs, rotas e mensagens em português (`Nome`, `Ativa`, `EditarCategoriaRequest`, `/categorias`). Os guias usam nomes em inglês (`Name`, `/api/v1/categories`): siga o código.
- Cada rota tem uma responsabilidade: editar não altera `Ativa`; isso cabe às rotas de ativar e inativar. Um `bool` ausente no JSON vira `false`, por isso não o inclua em DTOs de edição.
- A moeda é somente BRL. O guia DDD ainda descreve `Currency` e a recusa de moedas diferentes no `Money`: ignore.
- `DomainException.cs` fica em `Exceptions/`, mas declara o namespace `tavero.Domain.Common`.
- `Accesses.cs` é um rascunho a ser substituído por `Role` e `Membership`; não construa sobre ele. O aviso CS8618 que ele gera é conhecido.
