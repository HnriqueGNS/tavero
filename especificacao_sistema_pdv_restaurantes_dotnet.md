# Especificação de Requisitos --- Plataforma SaaS de PDV e Gestão para Restaurantes

**Versão:** 1.0\
**Data:** 20/12/2026\
**Status:** Documento-base para descoberta, planejamento e
desenvolvimento\
**Plataforma-alvo:** ASP.NET Core / C# / .NET 10, PostgreSQL e React +
TypeScript

------------------------------------------------------------------------

## 1. Objetivo do documento

Este documento define o escopo funcional, os critérios de aceite, as
regras de negócio e a arquitetura técnica de uma plataforma SaaS para
lanchonetes, restaurantes, cafeterias, pizzarias e operações de
delivery.

A solução deve centralizar a operação do estabelecimento: vendas
presenciais, pedidos digitais, salão, cozinha, delivery, estoque,
financeiro, clientes, relatórios e integrações externas.

O documento é uma especificação inicial. Regras fiscais, contratos de
integração, meios de pagamento e requisitos legais devem ser validados
com especialistas e fornecedores antes da entrada em produção.

## 2. Visão do produto

### 2.1 Objetivos

-   Permitir que o estabelecimento opere vendas e pedidos em um único
    sistema.
-   Reduzir retrabalho entre atendimento, caixa e cozinha.
-   Oferecer cardápio digital e canal próprio de pedidos.
-   Controlar estoque e custos a partir das vendas e fichas técnicas.
-   Dar visibilidade financeira e operacional ao gestor.
-   Permitir que o fornecedor comercialize a solução para vários
    estabelecimentos (SaaS multi-tenant).
-   Criar uma base extensível para integrações com marketplaces,
    pagamentos, mensageria e serviços fiscais.

### 2.2 Perfis de estabelecimento

-   Lanchonete ou hamburgueria.
-   Restaurante com salão e mesas.
-   Pizzaria.
-   Cafeteria e padaria.
-   Restaurante por quilo.
-   Operação exclusivamente delivery.
-   Grupo empresarial com várias unidades.

### 2.3 Princípios do produto

1.  O fluxo de venda deve ser rápido e exigir poucos passos.
2.  Um pedido deve possuir uma única fonte de verdade, independentemente
    do canal de origem.
3.  Toda operação crítica deve ser auditável.
4.  Dados de um estabelecimento não podem ser acessados por outro.
5.  Falhas em integrações externas não podem apagar ou duplicar pedidos.
6.  O sistema deve permitir evolução modular sem exigir uma arquitetura
    de microsserviços prematura.
7.  A operação deve prever contingência de internet e impressão,
    conforme as capacidades do dispositivo e do navegador.

## 3. Escopo e prioridades

### 3.1 Legenda

-   **P0 --- MVP:** necessário para a primeira versão operacional.
-   **P1 --- Próxima versão:** importante para completar a operação.
-   **P2 --- Evolução:** diferencial ou recurso avançado.
-   **Fora do MVP:** exige integração, homologação, fornecedor ou
    validação especializada.

### 3.2 Escopo por fase

  -----------------------------------------------------------------------
  Fase                                Escopo
  ----------------------------------- -----------------------------------
  MVP                                 Multi-tenant básico, usuários,
                                      catálogo, PDV, caixa, pedidos,
                                      cardápio digital, retirada/delivery
                                      básico, impressão e dashboard
                                      simples

  Fase 2                              Mesas, comandas, KDS, entregadores,
                                      estoque, ficha técnica, clientes e
                                      relatórios

  Fase 3                              Financeiro ampliado, WhatsApp,
                                      marketplaces, pagamentos online,
                                      fiscal e fidelidade

  Fase 4                              Totem, aplicativo próprio, BI,
                                      previsão de demanda, franquias e
                                      automações avançadas
  -----------------------------------------------------------------------

A prioridade final deve ser confirmada com entrevistas e testes em
estabelecimentos reais.

------------------------------------------------------------------------

# PARTE I --- REQUISITOS FUNCIONAIS

## 4. Identidade, usuários e acesso

**Objetivo:** controlar autenticação, usuários, papéis e permissões por
empresa/unidade.

### Requisitos

-   **RF-001 (P0):** O sistema deve permitir autenticação de usuários.
-   **RF-002 (P0):** O administrador deve poder convidar, cadastrar,
    editar, desativar e reativar usuários.
-   **RF-003 (P0):** O sistema deve permitir atribuir papéis e
    permissões.
-   **RF-004 (P0):** O usuário deve estar associado a um tenant e,
    quando aplicável, a uma ou mais unidades.
-   **RF-005 (P0):** O sistema deve registrar operações críticas com
    usuário, data, hora e contexto.
-   **RF-006 (P1):** O sistema deve permitir recuperação e redefinição
    segura de senha.
-   **RF-007 (P1):** O sistema deve permitir revogar sessões e
    credenciais.
-   **RF-008 (P2):** O sistema poderá oferecer autenticação multifator.

### Critérios de aceite

-   Um usuário válido consegue autenticar e recebe apenas as permissões
    atribuídas.
-   Um usuário desativado não consegue iniciar nova sessão.
-   Um usuário de um tenant não consegue consultar ou alterar dados de
    outro tenant, mesmo manipulando identificadores na API.
-   Operações críticas registram o ator e o instante da operação.
-   Tentativas inválidas não revelam se determinado e-mail está
    cadastrado.
-   Senhas nunca são armazenadas em texto puro.

### Regras de negócio

-   A autorização deve ser verificada no servidor, não apenas na
    interface.
-   Papéis iniciais sugeridos: Proprietário, Administrador, Gerente,
    Caixa, Atendente/Garçom, Cozinha, Estoquista e Financeiro.
-   Permissões devem ser granulares por ação e módulo.
-   O acesso de suporte da plataforma aos dados do cliente deve ser
    restrito, justificado e auditado.

## 5. Empresas, estabelecimentos e unidades

**Objetivo:** suportar clientes SaaS e grupos com múltiplas unidades.

### Requisitos

-   **RF-009 (P0):** Cadastrar uma organização/empresa cliente.
-   **RF-010 (P0):** Cadastrar pelo menos um estabelecimento vinculado à
    organização.
-   **RF-011 (P1):** Permitir várias unidades por organização.
-   **RF-012 (P1):** Permitir configurações operacionais por unidade:
    horário, endereço, telefone, taxas, impressoras e canais.
-   **RF-013 (P1):** Permitir transferências controladas entre estoques
    de unidades.
-   **RF-014 (P2):** Permitir visão consolidada de grupo empresarial.

### Critérios de aceite

-   Uma organização pode ter uma ou mais unidades sem misturar seus
    caixas, pedidos ou estoques.
-   Um usuário com acesso a duas unidades pode alternar entre elas.
-   Um usuário sem acesso a uma unidade não consegue acessar seus
    recursos por URL ou API.
-   Relatórios consolidados incluem somente unidades autorizadas.

## 6. Catálogo, produtos e preços

**Objetivo:** manter os itens comercializados e suas configurações.

### Requisitos

-   **RF-015 (P0):** Cadastrar, editar, ativar e inativar categorias.
-   **RF-016 (P0):** Cadastrar produtos com nome, descrição, código
    interno, imagem, preço e situação.
-   **RF-017 (P0):** Permitir disponibilidade por unidade e canal.
-   **RF-018 (P0):** Permitir adicionais, complementos e grupos de
    opções.
-   **RF-019 (P0):** Configurar grupos obrigatórios/opcionais e
    quantidades mínima/máxima de seleção.
-   **RF-020 (P1):** Criar tamanhos, variações, sabores e opções.
-   **RF-021 (P1):** Criar combos e kits compostos por produtos.
-   **RF-022 (P1):** Configurar preço por unidade, canal e período.
-   **RF-023 (P1):** Programar disponibilidade por dia e horário.
-   **RF-024 (P2):** Manter histórico de alterações de preço.

### Critérios de aceite

-   Produto inativo ou indisponível não pode ser incluído em um novo
    pedido pelo canal correspondente.
-   Um grupo obrigatório impede adicionar o item ao carrinho enquanto
    não atingir a seleção mínima.
-   O sistema impede exceder o limite máximo de opções.
-   O preço do pedido é calculado no servidor, não confiando no total
    enviado pelo cliente.
-   Alterar o preço do catálogo não modifica pedidos já confirmados.

### Regras de negócio

-   O pedido deve guardar uma fotografia dos dados comerciais relevantes
    no momento da confirmação: descrição, preço, adicionais, descontos e
    taxas.
-   Valores monetários devem usar `decimal`, nunca `float` ou `double`.
-   A política de arredondamento deve ser única e documentada.
-   A disponibilidade por canal não deve alterar automaticamente o
    estoque sem uma regra explícita.

## 7. PDV e vendas presenciais

**Objetivo:** registrar vendas de balcão e atendimento rápido.

### Requisitos

-   **RF-025 (P0):** Iniciar uma venda no PDV.
-   **RF-026 (P0):** Pesquisar e adicionar produtos e adicionais.
-   **RF-027 (P0):** Alterar quantidades e observações antes da
    confirmação.
-   **RF-028 (P0):** Aplicar desconto conforme permissão.
-   **RF-029 (P0):** Aplicar taxas e acréscimos configurados.
-   **RF-030 (P0):** Identificar operador e unidade.
-   **RF-031 (P0):** Finalizar venda com uma ou mais formas de
    pagamento.
-   **RF-032 (P0):** Emitir ou imprimir comprovante não fiscal.
-   **RF-033 (P0):** Consultar vendas e reimprimir comprovantes.
-   **RF-034 (P1):** Suspender e recuperar venda em andamento.
-   **RF-035 (P1):** Vincular venda a cliente.
-   **RF-036 (P1):** Cancelar venda com motivo e permissão.
-   **RF-037 (P1):** Integrar o fluxo à emissão fiscal, após
    homologação.

### Critérios de aceite

-   O operador consegue concluir uma venda com dinheiro, Pix, cartão ou
    combinação permitida.
-   A soma dos pagamentos deve corresponder ao total devido, respeitando
    eventual regra de troco.
-   O sistema não permite finalizar uma venda com total inválido ou
    itens indisponíveis.
-   Descontos acima do limite exigem permissão superior.
-   O cancelamento mantém o registro original e cria evento de
    auditoria/estorno; não apaga a venda.
-   Reenvio da mesma solicitação de finalização não cria duas vendas.

## 8. Caixa

**Objetivo:** controlar o dinheiro e os movimentos de cada turno.

### Requisitos

-   **RF-038 (P0):** Abrir caixa com valor inicial.
-   **RF-039 (P0):** Associar caixa a unidade, operador e turno.
-   **RF-040 (P0):** Registrar entradas e saídas manuais com motivo.
-   **RF-041 (P0):** Registrar sangria e suprimento.
-   **RF-042 (P0):** Fechar caixa informando valores contados por forma
    de pagamento.
-   **RF-043 (P0):** Calcular diferença entre valor esperado e contado.
-   **RF-044 (P1):** Permitir conferência e aprovação de divergências.
-   **RF-045 (P1):** Consultar histórico de caixas e fechamentos.

### Critérios de aceite

-   Não é possível abrir dois caixas ativos para o mesmo
    operador/unidade quando a política configurada proibir.
-   O fechamento apresenta saldo esperado, valor contado e diferença por
    meio de pagamento.
-   Movimentações após o fechamento são bloqueadas.
-   Toda sangria, suprimento e ajuste exige motivo e identificação do
    usuário.
-   O fechamento não pode ser apagado; correções devem gerar ajuste
    auditável.

## 9. Pedidos e ciclo operacional

**Objetivo:** unificar pedidos originados em diferentes canais.

### Requisitos

-   **RF-046 (P0):** Criar pedido pelo PDV.
-   **RF-047 (P0):** Criar pedido pelo cardápio digital.
-   **RF-048 (P0):** Registrar origem do pedido: balcão, salão,
    telefone, WhatsApp, site, marketplace ou outro canal.
-   **RF-049 (P0):** Atribuir número identificador legível por
    unidade/período.
-   **RF-050 (P0):** Controlar status do pedido.
-   **RF-051 (P0):** Registrar histórico de transições e observações.
-   **RF-052 (P0):** Permitir aceitar, rejeitar e cancelar conforme o
    estado e as permissões.
-   **RF-053 (P0):** Permitir retirada e entrega.
-   **RF-054 (P1):** Agendar pedidos.
-   **RF-055 (P1):** Priorizar pedidos e indicar atrasos.
-   **RF-056 (P1):** Consultar histórico completo do pedido.
-   **RF-057 (P2):** Permitir regras configuráveis de fluxo por tipo de
    operação.

### Critérios de aceite

-   Cada pedido possui identificador único e tenant/unidade
    proprietários.
-   Toda transição inválida é recusada pela API.
-   A mudança de status é registrada com usuário ou integração
    responsável e data/hora.
-   Pedidos cancelados mantêm motivo e histórico.
-   Eventos repetidos recebidos de integração não duplicam pedidos.
-   A interface atualiza o estado sem exigir recarregamento manual,
    quando conectada.

### Estados iniciais sugeridos

`Received → Confirmed → Preparing → Ready → OutForDelivery → Completed`

Estados alternativos: `Rejected`, `Cancelled`, `AwaitingPayment` e
`PaymentFailed`.

O fluxo deve variar conforme o tipo de pedido. Retirada não precisa
passar por `OutForDelivery`; consumo no salão pode encerrar em
`Completed` após o fechamento da conta.

## 10. Cardápio digital e pedidos online

**Objetivo:** disponibilizar canal próprio de pedidos.

### Requisitos

-   **RF-058 (P0):** Disponibilizar cardápio público por
    estabelecimento.
-   **RF-059 (P0):** Exibir categorias, produtos, imagens, descrições e
    preços.
-   **RF-060 (P0):** Exibir variações e adicionais.
-   **RF-061 (P0):** Permitir carrinho e revisão do pedido.
-   **RF-062 (P0):** Coletar dados mínimos para retirada ou entrega.
-   **RF-063 (P0):** Calcular taxas e total no servidor.
-   **RF-064 (P0):** Permitir configuração de horário e disponibilidade.
-   **RF-065 (P1):** Gerar QR Code geral e por mesa.
-   **RF-066 (P1):** Aplicar cupons.
-   **RF-067 (P1):** Integrar pagamento online.
-   **RF-068 (P1):** Permitir domínio próprio ou endereço personalizado.
-   **RF-069 (P2):** Permitir cardápios por período e campanhas.

### Critérios de aceite

-   O cardápio público apresenta apenas produtos disponíveis para aquele
    canal e horário.
-   O cliente não consegue alterar o preço final manipulando a
    requisição.
-   O pedido só é confirmado conforme a política de pagamento e aceite
    configurada.
-   Cupons inválidos, expirados ou fora das condições são recusados.
-   O estabelecimento pode pausar temporariamente o recebimento de
    pedidos.
-   O QR Code de mesa identifica a mesa correta sem permitir acesso
    administrativo.

## 11. Salão, mesas e comandas

**Prioridade:** P1.

### Requisitos

-   **RF-070:** Cadastrar mesas e áreas do salão.
-   **RF-071:** Visualizar mapa de mesas e situação.
-   **RF-072:** Abrir atendimento/comanda.
-   **RF-073:** Associar garçom responsável.
-   **RF-074:** Lançar itens e observações na comanda.
-   **RF-075:** Transferir mesa, comanda ou itens com registro.
-   **RF-076:** Agrupar mesas.
-   **RF-077:** Dividir conta por pessoa, item ou valor.
-   **RF-078:** Fechar conta parcialmente ou integralmente.
-   **RF-079:** Configurar taxa de serviço.
-   **RF-080:** Permitir pedido pelo QR Code da mesa.

### Critérios de aceite

-   Uma mesa ocupada não pode ser aberta novamente sem ação explícita
    autorizada.
-   Transferências preservam histórico de origem, destino e responsável.
-   A divisão da conta deve somar exatamente o valor devido, conforme
    regra de arredondamento.
-   O fechamento impede novos lançamentos na comanda encerrada.
-   O pedido via QR Code é vinculado à mesa correta e segue a política
    de confirmação do restaurante.

## 12. Cozinha --- KDS e impressão

**Prioridade:** P0 para impressão básica; P1 para KDS completo.

### Requisitos

-   **RF-081:** Encaminhar itens confirmados para produção.
-   **RF-082:** Exibir fila de pedidos na cozinha.
-   **RF-083:** Separar itens por estação: chapa, fritadeira, bebidas,
    sobremesas etc.
-   **RF-084:** Exibir tempo decorrido e prioridade.
-   **RF-085:** Permitir marcar item ou pedido como em preparação e
    pronto.
-   **RF-086:** Notificar atendimento quando o pedido estiver pronto.
-   **RF-087:** Configurar impressoras por unidade e estação.
-   **RF-088:** Reimprimir comanda.
-   **RF-089:** Registrar falhas de impressão e permitir reenvio.
-   **RF-090:** Exibir histórico e indicadores de produção.

### Critérios de aceite

-   Um pedido confirmado aparece nas estações correspondentes.
-   Itens de estações diferentes são encaminhados corretamente.
-   Uma falha de impressão não apaga nem cancela o pedido.
-   Reenvio de impressão é identificado e não cria novo pedido.
-   O KDS atualiza pedidos em tempo real e recupera o estado ao
    reconectar.
-   O tempo de preparo é calculado a partir de eventos registrados pelo
    servidor.

## 13. Delivery e entregadores

**Prioridade:** P0 para entrega básica; P1 para gestão de entregadores.

### Requisitos

-   **RF-091:** Configurar regiões e bairros atendidos.
-   **RF-092:** Configurar taxa por região ou faixa de distância.
-   **RF-093:** Registrar endereço e referência de entrega.
-   **RF-094:** Definir prazo estimado.
-   **RF-095:** Cadastrar entregadores.
-   **RF-096:** Atribuir entregador ao pedido.
-   **RF-097:** Controlar estados de entrega.
-   **RF-098:** Registrar valores recebidos pelo entregador.
-   **RF-099:** Consultar histórico de entregas.
-   **RF-100:** Notificar cliente sobre andamento.
-   **RF-101 (P2):** Oferecer rastreamento, se houver integração
    apropriada.

### Critérios de aceite

-   Endereço fora da área atendida é recusado ou encaminhado para
    análise manual.
-   Taxa é calculada no servidor conforme a configuração vigente.
-   Apenas usuários autorizados atribuem ou alteram entregadores.
-   O pedido mantém histórico de atribuições e estados.
-   Valores recebidos na entrega são conciliáveis com o caixa.

## 14. Estoque, insumos e ficha técnica

**Prioridade:** P1.

### Requisitos

-   **RF-102:** Cadastrar insumos, unidades de medida e categorias.
-   **RF-103:** Cadastrar fornecedores.
-   **RF-104:** Registrar entrada de mercadorias.
-   **RF-105:** Registrar saídas, perdas e ajustes.
-   **RF-106:** Consultar saldo e movimentações.
-   **RF-107:** Definir estoque mínimo e alertas.
-   **RF-108:** Controlar lote e validade, quando aplicável.
-   **RF-109:** Criar ficha técnica de produto vendido.
-   **RF-110:** Baixar insumos conforme venda confirmada.
-   **RF-111:** Calcular custo estimado por ficha técnica.
-   **RF-112:** Realizar inventário.
-   **RF-113:** Transferir estoque entre unidades.
-   **RF-114:** Registrar desperdício e motivo.

### Critérios de aceite

-   Toda alteração de saldo gera movimentação rastreável.
-   Uma venda confirmada gera baixa conforme a ficha técnica ativa e a
    política definida.
-   Cancelamentos e estornos geram movimentos compensatórios, sem apagar
    o histórico.
-   O sistema impede saldo negativo quando essa política estiver
    habilitada.
-   Conversões entre unidades (kg/g, l/ml, unidade) são explícitas e
    testadas.
-   Alterações de ficha técnica não reescrevem o consumo histórico já
    registrado.

## 15. Financeiro e conciliação

**Prioridade:** P1/P2, conforme estratégia do produto.

### Requisitos

-   **RF-115:** Registrar contas a pagar e receber.
-   **RF-116:** Classificar despesas e receitas.
-   **RF-117:** Registrar pagamentos e recebimentos.
-   **RF-118:** Consultar fluxo de caixa.
-   **RF-119:** Conciliar transações de cartão e Pix.
-   **RF-120:** Registrar taxas de marketplaces e adquirentes.
-   **RF-121:** Calcular faturamento bruto, descontos, taxas e líquido.
-   **RF-122:** Exibir margem estimada por produto.
-   **RF-123:** Gerar relatórios gerenciais e DRE simplificada.
-   **RF-124:** Exportar relatórios.

### Critérios de aceite

-   Cada lançamento financeiro possui origem, valor, vencimento e
    situação.
-   O sistema distingue faturamento, recebimento e lucro.
-   Taxas são apresentadas separadamente e não alteram o valor original
    da venda.
-   Conciliação aponta divergências sem modificar transações
    silenciosamente.
-   Relatórios respeitam período, unidade e permissões do usuário.

## 16. Clientes, CRM e fidelização

**Prioridade:** P1.

### Requisitos

-   **RF-125:** Cadastrar clientes e contatos.
-   **RF-126:** Manter múltiplos endereços.
-   **RF-127:** Consultar histórico de pedidos.
-   **RF-128:** Identificar frequência e ticket médio.
-   **RF-129:** Criar cupons e campanhas.
-   **RF-130:** Criar programa de pontos ou cashback.
-   **RF-131:** Registrar avaliações.
-   **RF-132:** Identificar clientes inativos e recorrentes.
-   **RF-133:** Registrar consentimentos e preferências de comunicação.

### Critérios de aceite

-   Um cliente pode consultar seu histórico conforme autenticação e
    política de privacidade.
-   Pontos e cashback são creditados uma única vez por evento elegível.
-   Estornos revertem benefícios quando a regra do programa determinar.
-   Campanhas respeitam consentimento, opt-out e limites de envio.
-   Dados pessoais são acessíveis somente a perfis autorizados.

## 17. Relatórios e indicadores

**Prioridade:** P0 para visão básica; P1 para indicadores avançados.

### Requisitos

-   **RF-134:** Exibir vendas e pedidos por período.
-   **RF-135:** Exibir ticket médio.
-   **RF-136:** Listar produtos e categorias mais vendidos.
-   **RF-137:** Comparar canais de venda.
-   **RF-138:** Exibir cancelamentos e descontos.
-   **RF-139:** Exibir vendas por operador e unidade.
-   **RF-140:** Exibir tempos de preparo e entrega.
-   **RF-141:** Exibir CMV estimado e margem, quando houver dados
    suficientes.
-   **RF-142:** Comparar períodos.
-   **RF-143:** Exportar dados conforme permissão.

### Critérios de aceite

-   Indicadores possuem definição documentada e período explícito.
-   Totais do relatório conciliam com as vendas consideradas na mesma
    regra.
-   Filtros de unidade, período e canal funcionam em conjunto.
-   Usuários não visualizam dados de unidades sem autorização.
-   Relatórios identificam quando valores são estimados.

## 18. Integrações externas

**Prioridade:** P2, com integrações escolhidas conforme demanda
comercial.

### Requisitos

-   **RF-144:** Criar camada de integração desacoplada por provedor.
-   **RF-145:** Integrar WhatsApp Business Platform/API, conforme
    aprovação e regras do provedor.
-   **RF-146:** Integrar marketplaces com API oficial e credenciais
    autorizadas.
-   **RF-147:** Integrar gateways/adquirentes de pagamento.
-   **RF-148:** Receber webhooks com validação de assinatura quando
    disponível.
-   **RF-149:** Registrar mensagens recebidas/enviadas e tentativas.
-   **RF-150:** Sincronizar catálogo e disponibilidade quando suportado.
-   **RF-151:** Tratar indisponibilidade, limite de requisições e
    retentativas.
-   **RF-152:** Disponibilizar painel de estado das integrações.

### Critérios de aceite

-   Cada integração possui credenciais armazenadas de forma segura.
-   Webhooks inválidos são rejeitados.
-   Eventos duplicados não geram pedidos ou pagamentos duplicados.
-   Falhas temporárias são retentadas com política limitada e backoff.
-   Erros permanentes são encaminhados para fila de análise.
-   A operação principal continua disponível quando um provedor externo
    está fora do ar, dentro das limitações do canal.

## 19. Fiscal brasileiro

**Prioridade:** módulo especializado; não presumir cobertura fiscal
universal.

### Requisitos

-   **RF-153:** Manter dados fiscais do estabelecimento e produtos.
-   **RF-154:** Integrar provedor ou biblioteca fiscal adequada ao
    estado e documento.
-   **RF-155:** Emitir NFC-e/NF-e conforme enquadramento e operação
    aplicável.
-   **RF-156:** Armazenar XML, protocolo e representação auxiliar.
-   **RF-157:** Tratar contingência, rejeições, cancelamentos e
    inutilizações conforme legislação.
-   **RF-158:** Registrar eventos e trilha de auditoria fiscal.

### Critérios de aceite

-   Emissão só é habilitada após configuração e homologação necessárias.
-   Rejeições fiscais são exibidas com código e orientação operacional.
-   Documentos autorizados e XML são preservados conforme exigências
    legais.
-   O sistema não marca venda como fiscalmente autorizada antes da
    confirmação do serviço fiscal.
-   Regras são validadas com contador/consultoria fiscal e documentação
    oficial atualizada.

## 20. Administração SaaS, planos e cobrança

**Prioridade:** P0 para gestão manual inicial; P1 para cobrança
automatizada.

### Requisitos

-   **RF-159:** Criar e administrar tenants.
-   **RF-160:** Definir planos e limites.
-   **RF-161:** Vincular assinatura a tenant.
-   **RF-162:** Controlar período de teste.
-   **RF-163:** Registrar pagamentos e inadimplência.
-   **RF-164:** Suspender ou limitar recursos conforme política
    contratual.
-   **RF-165:** Consultar uso e consumo por tenant.
-   **RF-166:** Administrar suporte e solicitações.
-   **RF-167:** Auditar ações de administradores da plataforma.

### Critérios de aceite

-   Limites de plano são validados no backend.
-   Um tenant não acessa recursos de outro tenant.
-   Suspensão respeita política de retenção, exportação e obrigações
    contratuais.
-   A inadimplência não elimina dados do cliente.
-   Ações administrativas são auditadas.

------------------------------------------------------------------------

# PARTE II --- REQUISITOS NÃO FUNCIONAIS

## 21. Desempenho e capacidade

-   **RNF-001:** Operações comuns do PDV devem responder rapidamente em
    condições normais; meta inicial sugerida: p95 inferior a 500 ms para
    operações internas simples, excluindo provedores externos.
-   **RNF-002:** Atualizações de pedidos devem chegar às telas
    conectadas em poucos segundos.
-   **RNF-003:** Consultas e relatórios pesados não devem bloquear o
    fluxo de venda.
-   **RNF-004:** O sistema deve suportar crescimento horizontal da API e
    dos workers.
-   **RNF-005:** Metas de usuários simultâneos e pedidos/minuto devem
    ser definidas por testes de carga antes da produção.

## 22. Disponibilidade e resiliência

-   **RNF-006:** Definir SLO de disponibilidade por plano.
-   **RNF-007:** Usar timeouts, retentativas limitadas e circuit breaker
    em chamadas externas.
-   **RNF-008:** Processamentos assíncronos devem ser recuperáveis após
    reinício.
-   **RNF-009:** Backups devem ser automatizados e testados por
    restauração.
-   **RNF-010:** Falhas de impressão ou marketplace não devem apagar
    pedidos confirmados.
-   **RNF-011:** Definir RPO e RTO de acordo com o impacto operacional e
    custo.

## 23. Segurança e privacidade

-   **RNF-012:** HTTPS obrigatório em produção.
-   **RNF-013:** Senhas armazenadas com algoritmo apropriado e salt.
-   **RNF-014:** Segredos fora do código-fonte e protegidos em ambiente
    de execução.
-   **RNF-015:** Autorização no backend em todas as operações
    protegidas.
-   **RNF-016:** Isolamento multi-tenant validado em consultas e
    comandos.
-   **RNF-017:** Proteção contra CSRF quando aplicável, XSS, SQL
    Injection, SSRF e abuso de API.
-   **RNF-018:** Rate limiting em autenticação, endpoints públicos e
    webhooks.
-   **RNF-019:** Logs não devem registrar senhas, tokens, dados
    completos de cartão ou informações pessoais desnecessárias.
-   **RNF-020:** Implementar políticas LGPD: finalidade, minimização,
    retenção, direitos do titular, consentimento quando aplicável e
    gestão de incidentes.
-   **RNF-021:** Pagamentos com cartão devem ser processados por
    provedor compatível; não armazenar dados sensíveis de cartão.

## 24. Usabilidade e acessibilidade

-   **RNF-022:** Interface de PDV deve priorizar ações frequentes e
    alvos de toque adequados.
-   **RNF-023:** Fluxos críticos devem exigir o mínimo de etapas.
-   **RNF-024:** Mensagens de erro devem explicar o problema e a ação
    possível.
-   **RNF-025:** Interface deve funcionar em resoluções desktop e
    tablet; celular deve ser suportado nos fluxos definidos.
-   **RNF-026:** Estados de carregamento, vazio, erro e desconexão devem
    ser explícitos.

## 25. Manutenibilidade e observabilidade

-   **RNF-027:** Código organizado por módulos e responsabilidades.
-   **RNF-028:** Testes automatizados para regras de negócio críticas.
-   **RNF-029:** Logs estruturados com correlação de requisições.
-   **RNF-030:** Métricas técnicas e operacionais.
-   **RNF-031:** Tracing distribuído quando a arquitetura exigir.
-   **RNF-032:** Documentação de API via OpenAPI.
-   **RNF-033:** Migrações de banco versionadas.
-   **RNF-034:** CI/CD com validação, testes e estratégia de rollback.

------------------------------------------------------------------------

# PARTE III --- REGRAS DE NEGÓCIO TRANSVERSAIS

## 26. Regras fundamentais

1.  **Tenant obrigatório:** todo dado operacional pertence a uma
    organização/tenant.
2.  **Unidade explícita:** vendas, caixas, estoque e pedidos pertencem a
    uma unidade quando aplicável.
3.  **Preço autoritativo:** o backend calcula preços, taxas, descontos e
    totais.
4.  **Snapshot de pedido:** o pedido preserva a descrição e os valores
    praticados na confirmação.
5.  **Sem exclusão financeira:** vendas, pagamentos, fechamentos e
    movimentos de estoque são corrigidos por estorno/ajuste auditável,
    não por exclusão física.
6.  **Idempotência:** operações de criação/finalização e webhooks
    aceitam chave de idempotência ou identificador único do provedor.
7.  **Transições válidas:** estados de pedidos, pagamentos, caixas e
    entregas mudam por regras explícitas.
8.  **Auditoria:** ações sensíveis registram ator, data, origem e
    motivo.
9.  **Concorrência:** estoque, fechamento de caixa e confirmação de
    pedidos devem tratar atualizações simultâneas.
10. **Tempo:** persistir instantes em UTC e apresentar no fuso
    configurado da unidade.
11. **Dinheiro:** usar `decimal` e armazenar moeda/casas decimais
    conforme política.
12. **Integração não é fonte única:** o sistema guarda seu próprio
    estado operacional e registra referências externas.

## 27. Matriz inicial de permissões

  ----------------------------------------------------------------------------------------
  Ação                Proprietário     Gerente      Caixa     Garçom    Cozinha    Estoque
  ----------------- -------------- ----------- ---------- ---------- ---------- ----------
  Configurar                   Sim    Limitado        Não        Não        Não        Não
  estabelecimento                                                               

  Gerenciar                    Sim    Conforme        Não        Não        Não        Não
  usuários                           permissão                                  

  Criar pedido                 Sim         Sim        Sim        Sim        Não        Não

  Aplicar desconto             Sim         Sim   Limitado        Não        Não        Não
  especial                                                                      

  Abrir/fechar                 Sim         Sim   Conforme        Não        Não        Não
  caixa                                            escala                       

  Alterar status de            Sim         Sim        Não   Limitado        Sim        Não
  cozinha                                                                       

  Ajustar estoque              Sim         Sim        Não        Não        Não        Sim

  Consultar                    Sim         Sim   Limitado        Não        Não        Não
  financeiro                                                                    
  ----------------------------------------------------------------------------------------

A matriz é inicial; o sistema deve permitir configuração de permissões
por papel.

------------------------------------------------------------------------

# PARTE IV --- ARQUITETURA TÉCNICA .NET

## 28. Decisão arquitetural

### Arquitetura recomendada

**Monólito modular com princípios de Clean Architecture, organização por
domínio/feature e processamento assíncrono quando necessário.**

Não iniciar com microsserviços. Um monólito modular permite deploy e
operação mais simples, mantendo fronteiras internas que podem ser
extraídas no futuro se houver necessidade real.

### Stack proposta

  -----------------------------------------------------------------------
  Área                                Tecnologia
  ----------------------------------- -----------------------------------
  Runtime                             .NET 10 / ASP.NET Core

  Linguagem                           C#

  API                                 ASP.NET Core Web API

  Banco principal                     PostgreSQL

  ORM                                 Entity Framework Core

  Tempo real                          SignalR

  Cache                               Redis, quando necessário

  Mensageria                          Inicialmente outbox + worker;
                                      broker dedicado quando justificado

  Tarefas agendadas                   Hangfire ou Quartz.NET

  Frontend                            React + TypeScript

  Contrato API                        OpenAPI

  Testes                              xUnit, FluentAssertions e
                                      ferramentas de integração

  Containers                          Docker

  Observabilidade                     OpenTelemetry e logs estruturados

  CI/CD                               GitHub Actions ou equivalente
  -----------------------------------------------------------------------

**Nota de versão:** validar a versão estável e o suporte de todos os
pacotes no momento de iniciar o projeto. Não adotar pacote apenas por
estar listado aqui.

## 29. Visão da solução

``` text
┌──────────────────────────────────────────────────────────┐
│                    CLIENTES / INTERFACES                  │
│                                                          │
│  Painel Admin   PDV   Cardápio Web   KDS   Entregador     │
└──────────────────────────┬───────────────────────────────┘
                           │ HTTPS / WebSocket
┌──────────────────────────▼───────────────────────────────┐
│                 ASP.NET CORE API (.NET 10)               │
│                                                          │
│ Auth / Tenant / Authorization / Validation / API         │
│                                                          │
│  Identity  Catalog  Sales  Orders  Cash  Kitchen         │
│  Tables   Delivery  Inventory  Customers  Finance        │
│  Reports  Integrations  Fiscal  Subscription             │
└──────────────────────────┬───────────────────────────────┘
                           │
              ┌────────────┴─────────────┐
              │                          │
┌─────────────▼────────────┐  ┌──────────▼───────────────┐
│       PostgreSQL         │  │ Redis (opcional)         │
│ Dados transacionais      │  │ Cache / presença /       │
│ Outbox / auditoria       │  │ coordenação temporária   │
└──────────────────────────┘  └──────────────────────────┘
              │
┌─────────────▼────────────────────────────────────────────┐
│ Background Workers / Outbox Dispatcher / Scheduled Jobs  │
└─────────────┬────────────────────────────────────────────┘
              │
┌─────────────▼────────────────────────────────────────────┐
│ Integrações: pagamentos, WhatsApp, marketplaces, fiscal, │
│ e-mail, impressão e notificações                         │
└──────────────────────────────────────────────────────────┘
```

## 30. Estrutura da solution

Estrutura sugerida para começar com uma solution e projetos separados
por responsabilidade. A divisão interna dos módulos deve ser mantida
mesmo que, no MVP, alguns projetos sejam consolidados para reduzir
complexidade.

``` text
RestaurantPlatform/
│
├── RestaurantPlatform.sln
│
├── src/
│   ├── Bootstrap/
│   │   └── RestaurantPlatform.Api/
│   │
│   ├── BuildingBlocks/
│   │   ├── BuildingBlocks.Domain/
│   │   ├── BuildingBlocks.Application/
│   │   ├── BuildingBlocks.Infrastructure/
│   │   └── BuildingBlocks.Contracts/
│   │
│   ├── Modules/
│   │   ├── Identity/
│   │   │   ├── Identity.Domain/
│   │   │   ├── Identity.Application/
│   │   │   └── Identity.Infrastructure/
│   │   ├── Tenancy/
│   │   ├── Catalog/
│   │   ├── Sales/
│   │   ├── CashRegister/
│   │   ├── Orders/
│   │   ├── Tables/
│   │   ├── Kitchen/
│   │   ├── Delivery/
│   │   ├── Inventory/
│   │   ├── Customers/
│   │   ├── Finance/
│   │   ├── Reports/
│   │   ├── Integrations/
│   │   ├── Fiscal/
│   │   └── Subscriptions/
│   │
│   └── Workers/
│       └── RestaurantPlatform.Worker/
│
├── tests/
│   ├── UnitTests/
│   ├── IntegrationTests/
│   ├── ArchitectureTests/
│   └── FunctionalTests/
│
├── docs/
│   ├── architecture/
│   ├── requirements/
│   ├── decisions/
│   └── runbooks/
│
├── deploy/
│   ├── docker/
│   └── compose/
│
├── .editorconfig
├── Directory.Build.props
├── Directory.Packages.props
├── .gitignore
├── README.md
└── docker-compose.yml
```

### Responsabilidade dos projetos

-   **Api:** composição da aplicação, endpoints, autenticação HTTP,
    middleware, SignalR e configuração.
-   **Domain:** entidades, objetos de valor, invariantes e eventos de
    domínio.
-   **Application:** casos de uso, comandos, consultas, validação e
    contratos de persistência.
-   **Infrastructure:** EF Core, repositórios quando necessários,
    serviços externos e implementação de contratos.
-   **BuildingBlocks:** abstrações pequenas e realmente compartilhadas;
    não deve virar um depósito de toda a aplicação.
-   **Worker:** outbox, notificações, integração, tarefas agendadas e
    processamento demorado.
-   **Tests:** testes unitários, integração, arquitetura e fluxos ponta
    a ponta.

Não é obrigatório criar três projetos por módulo desde o primeiro dia.
Se isso gerar excesso de cerimônia, começar com módulos em
pastas/projetos menores e separar assemblies quando houver benefício
claro. O importante é preservar dependências e fronteiras.

## 31. Organização interna de um módulo

Exemplo do módulo Orders:

``` text
Modules/
└── Orders/
    ├── Orders.Domain/
    │   ├── Entities/
    │   │   ├── Order.cs
    │   │   └── OrderItem.cs
    │   ├── Enums/
    │   ├── ValueObjects/
    │   ├── Events/
    │   └── Exceptions/
    │
    ├── Orders.Application/
    │   ├── Features/
    │   │   ├── CreateOrder/
    │   │   │   ├── CreateOrderCommand.cs
    │   │   │   ├── CreateOrderHandler.cs
    │   │   │   └── CreateOrderValidator.cs
    │   │   ├── ConfirmOrder/
    │   │   ├── CancelOrder/
    │   │   ├── ChangeOrderStatus/
    │   │   └── GetOrder/
    │   ├── Contracts/
    │   └── Abstractions/
    │
    └── Orders.Infrastructure/
        ├── Persistence/
        ├── Configurations/
        ├── Repositories/
        └── DependencyInjection.cs
```

Organizar por caso de uso/feature evita pastas genéricas enormes como
`Services`, `Helpers` e `Managers`.

## 32. Direção das dependências

A regra principal da Clean Architecture é manter as regras de negócio
independentes de frameworks, banco e provedores externos.

``` text
API ───────────────► Application ─────────► Domain
Infrastructure ────► Application/Domain
Worker ────────────► Application
```

-   Domain não referencia EF Core, ASP.NET Core, PostgreSQL ou SDK de
    marketplace.
-   Application depende de Domain e define contratos necessários aos
    casos de uso.
-   Infrastructure implementa persistência e integrações.
-   API faz composição e entrega HTTP; não deve conter regras de
    negócio.
-   Um módulo não deve acessar diretamente tabelas internas de outro
    módulo.

### Comunicação entre módulos

Preferir, nesta ordem:

1.  Contratos públicos pequenos e explícitos.
2.  Eventos de integração internos para reações assíncronas.
3.  Consultas por interfaces públicas do módulo proprietário.
4.  Evitar referências a entidades e DbSets internos de outros módulos.

Exemplo: `Orders` confirma um pedido e publica `OrderConfirmed`.
`Inventory` consome o evento e registra a baixa de insumos conforme a
política. A publicação deve ser confiável por meio de Outbox.

## 33. Estratégia de banco de dados e multi-tenancy

### Estratégia inicial

Começar com **um banco PostgreSQL compartilhado e isolamento lógico por
`TenantId`**, desde que todas as consultas e comandos apliquem o escopo
do tenant.

Tabelas operacionais devem conter `TenantId`; tabelas pertencentes a uma
unidade também devem conter `EstablishmentId` quando fizer sentido.

Exemplo conceitual:

``` text
Tenants
  └── Establishments
       ├── Users / Memberships
       ├── Products
       ├── Orders
       ├── CashSessions
       ├── InventoryMovements
       └── Customers
```

### Regras técnicas

-   Resolver o tenant a partir de contexto autenticado e validado, não
    confiar em `TenantId` enviado livremente pelo cliente.
-   Aplicar filtros globais do EF Core como defesa adicional, nunca como
    única barreira de segurança.
-   Validar autorização e escopo em cada caso de uso.
-   Criar índices compostos incluindo `TenantId` nas tabelas
    multi-tenant.
-   Considerar chaves únicas compostas por tenant.
-   Testar explicitamente tentativas de acesso cruzado.
-   Para clientes grandes, avaliar schema ou banco dedicado como
    evolução.
-   Nunca compartilhar credenciais de banco privilegiadas com o
    frontend.

### Transações e concorrência

-   Usar transações para operações que alterem pedido, pagamento e
    movimentos relacionados.
-   Usar tokens de concorrência ou atualizações condicionais para
    estoque e caixa.
-   Não manter transações abertas enquanto chama APIs externas.
-   Para integração externa, gravar a intenção localmente e processar
    fora da transação com Outbox.

## 34. Entidades de domínio iniciais

Lista conceitual, sujeita a refinamento durante modelagem:

  -----------------------------------------------------------------------
  Módulo                              Entidades/objetos principais
  ----------------------------------- -----------------------------------
  Tenancy                             Tenant, Establishment,
                                      EstablishmentSettings

  Identity                            User, Role, Permission, Membership

  Catalog                             Category, Product,
                                      ProductOptionGroup, ProductOption,
                                      Price

  Sales                               Sale, SaleItem, Discount,
                                      PaymentAllocation

  CashRegister                        CashSession, CashMovement,
                                      CashClosing

  Orders                              Order, OrderItem,
                                      OrderStatusHistory, OrderSource

  Tables                              DiningArea, Table, Tab/Comanda

  Kitchen                             KitchenStation, ProductionTicket,
                                      ProductionItem

  Delivery                            DeliveryZone, Delivery, Courier

  Inventory                           Ingredient, Stock, StockMovement,
                                      Recipe, RecipeItem, Supplier

  Customers                           Customer, Address, LoyaltyAccount,
                                      LoyaltyTransaction

  Finance                             Payable, Receivable,
                                      ExpenseCategory, Reconciliation

  Integrations                        IntegrationAccount, WebhookInbox,
                                      OutboxMessage, IntegrationAttempt

  Fiscal                              FiscalDocument, FiscalEvent

  Subscriptions                       Plan, Subscription,
                                      SubscriptionInvoice
  -----------------------------------------------------------------------

### Observações de modelagem

-   `Order` representa o pedido operacional; `Sale`/`Payment`
    representam a dimensão financeira conforme a regra definida. Não
    misturar todos os conceitos em uma única entidade.
-   Uma comanda pode acumular itens antes de gerar fechamento/venda.
-   Um pagamento pode ser dividido em várias alocações.
-   O status atual não substitui o histórico de status.
-   Estoque deve ser explicado por movimentos, não apenas por um campo
    editável de quantidade.
-   Definir claramente se cliente é global à organização ou isolado por
    unidade.

## 35. API e contratos

### Convenções

-   REST com recursos e verbos HTTP apropriados.
-   Versionamento de API quando houver contratos públicos.
-   DTOs de entrada e saída; não expor entidades EF Core.
-   Validação de entrada e regras de negócio no backend.
-   Respostas de erro padronizadas, preferencialmente Problem Details.
-   Paginação, ordenação e filtros explícitos.
-   OpenAPI para documentação.
-   Idempotency-Key em operações críticas de criação/finalização.
-   Correlation ID em requisições e logs.

### Exemplos de rotas

``` http
POST   /api/v1/orders
GET    /api/v1/orders/{orderId}
POST   /api/v1/orders/{orderId}/confirm
POST   /api/v1/orders/{orderId}/cancel
POST   /api/v1/orders/{orderId}/status

GET    /api/v1/catalog/products
POST   /api/v1/catalog/products
PUT    /api/v1/catalog/products/{productId}

POST   /api/v1/cash-sessions/open
POST   /api/v1/cash-sessions/{id}/movements
POST   /api/v1/cash-sessions/{id}/close

GET    /api/v1/kitchen/tickets
POST   /api/v1/kitchen/tickets/{id}/start
POST   /api/v1/kitchen/tickets/{id}/complete
```

As rotas são exemplos de contrato, não uma definição final. A API
pública do cardápio deve ter política de acesso e rate limiting
próprios.

## 36. Tempo real com SignalR

Usar SignalR para eventos de interface como:

-   Novo pedido recebido.
-   Alteração do status do pedido.
-   Pedido pronto.
-   Atualização de mesa/comanda.
-   Atualização de fila da cozinha.
-   Notificação de caixa ou operação relevante.

Regras:

-   O servidor determina os grupos/canais autorizados.
-   Um cliente não escolhe livremente o `TenantId` de um grupo.
-   A conexão deve ser autenticada e autorizada.
-   O cliente deve recuperar o estado via API após reconectar; SignalR
    não é armazenamento durável.
-   Eventos devem carregar identificador e versão/instante para tratar
    mensagens fora de ordem.

## 37. Processamento assíncrono e Outbox

Usar worker para tarefas que não precisam bloquear a resposta ao
operador:

-   Envio de notificações.
-   Integração com marketplace.
-   Envio de mensagens WhatsApp.
-   Processamento de webhooks.
-   Geração de relatórios.
-   Sincronização de cardápio.
-   Retentativas de impressão, se o agente de impressão suportar.

### Padrão Outbox

1.  A API executa a operação de negócio.
2.  Na mesma transação, grava os dados e uma mensagem na tabela Outbox.
3.  Um worker lê mensagens pendentes.
4.  O worker processa a mensagem e marca o resultado.
5.  Falhas transitórias são retentadas com backoff.
6.  Falhas persistentes vão para uma fila/tabela de análise.

Criar também Inbox ou registro de idempotência para webhooks recebidos.
O processamento deve ser idempotente.

## 38. Impressão e operação local

Impressoras térmicas podem exigir acesso à rede local, USB ou driver do
sistema operacional. Um navegador hospedado na nuvem normalmente não tem
acesso irrestrito a impressoras locais.

Opções de implementação:

-   Agente local instalado no computador do estabelecimento.
-   Serviço local que recebe trabalhos autenticados da nuvem.
-   Impressora de rede com protocolo compatível.
-   Impressão via diálogo do navegador, como alternativa inicial.

O agente local deve autenticar o estabelecimento/dispositivo, buscar
apenas trabalhos autorizados, registrar sucesso/falha e permitir
reenvio. Não expor impressoras diretamente à internet.

## 39. Estratégia offline/contingência

Não prometer operação offline completa sem desenhar e testar a
sincronização.

Escopo inicial recomendado:

-   Detectar perda de conexão.
-   Preservar dados temporários do carrinho no dispositivo.
-   Impedir confirmação online quando não houver garantia de
    persistência.
-   Informar claramente quais operações estão pendentes.
-   Na evolução, permitir fila local limitada para vendas presenciais
    com identificadores únicos e reconciliação.
-   Definir tratamento de conflito de estoque, preço, caixa e numeração.
-   Nunca assumir que duas operações offline concorrentes podem ser
    conciliadas sem regra.

## 40. Testes e qualidade

### Pirâmide de testes

-   **Unitários:** entidades, objetos de valor, políticas e regras de
    domínio.
-   **Aplicação:** handlers/casos de uso, autorização e validações.
-   **Integração:** PostgreSQL, EF Core, transações, Outbox e endpoints.
-   **Contrato:** integrações externas e webhooks.
-   **E2E:** fluxos críticos de venda, pedido, caixa e cozinha.
-   **Carga:** pico de pedidos, consultas de catálogo e atualização em
    tempo real.
-   **Arquitetura:** dependências permitidas e isolamento entre módulos.

### Casos críticos obrigatórios

1.  Dois operadores tentam vender o último item simultaneamente.
2.  O mesmo pedido é submetido duas vezes.
3.  O webhook de pagamento chega repetido.
4.  A API cai depois de gravar o pedido, antes de enviar notificação.
5.  A impressora está indisponível.
6.  O cliente perde conexão durante a confirmação.
7.  Um usuário tenta consultar pedido de outro tenant.
8.  Dois operadores tentam fechar o mesmo caixa.
9.  Um pedido é cancelado após baixa de estoque.
10. Um pagamento parcial é estornado.

## 41. Segurança, LGPD e auditoria

-   Definir controlador/operador e responsabilidades contratuais.
-   Mapear dados pessoais e finalidade de tratamento.
-   Coletar apenas dados necessários.
-   Definir retenção e descarte seguro.
-   Implementar atendimento a solicitações de titulares.
-   Controlar acesso por função e unidade.
-   Criptografar tráfego e proteger segredos.
-   Auditar ações administrativas e financeiras.
-   Criar plano de resposta a incidentes.
-   Fazer avaliação de fornecedores e subprocessadores.
-   Não armazenar dados completos de cartão.
-   Proteger logs, backups e exports.

A adequação deve ser revisada com assessoria jurídica/privacidade; este
documento não substitui parecer jurídico.

------------------------------------------------------------------------

# PARTE V --- PLANO DE IMPLEMENTAÇÃO

## 42. Sequência recomendada de desenvolvimento

### Etapa 0 --- Descoberta e decisões

-   Entrevistar proprietários, caixas, atendentes e cozinha.
-   Observar operação real em horário de pico.
-   Escolher um tipo de estabelecimento piloto.
-   Definir o fluxo de venda e cancelamento.
-   Definir regras de pagamento, caixa e pedido.
-   Criar protótipos de PDV, pedidos e cozinha.
-   Registrar decisões arquiteturais (ADRs).

**Saída:** escopo do MVP aprovado, fluxos desenhados e backlog
priorizado.

### Etapa 1 --- Fundação técnica

-   Criar repositório Git e solution .NET.
-   Configurar `Directory.Build.props` e gerenciamento central de
    pacotes.
-   Configurar PostgreSQL e migrations.
-   Criar middleware de erros e Problem Details.
-   Implementar autenticação e autorização.
-   Implementar contexto de tenant/unidade.
-   Configurar logs, health checks e OpenAPI.
-   Criar pipeline de build e testes.
-   Criar testes de isolamento multi-tenant.

**Saída:** API executável, segura e preparada para receber módulos.

### Etapa 2 --- Catálogo e operação básica

-   Implementar categorias e produtos.
-   Implementar adicionais e variações.
-   Criar endpoints e telas administrativas.
-   Implementar disponibilidade por canal.
-   Implementar testes de preço e seleção de adicionais.

**Saída:** estabelecimento consegue cadastrar seu cardápio.

### Etapa 3 --- PDV, caixa e pagamentos registrados

-   Implementar abertura de caixa.
-   Implementar carrinho e venda.
-   Implementar pagamentos registrados manualmente.
-   Implementar fechamento e divergências.
-   Implementar cancelamento e auditoria.
-   Testar concorrência e idempotência.

**Saída:** venda presencial completa com controle de caixa. Integração
de cartão/Pix online pode vir depois.

### Etapa 4 --- Pedidos e cardápio digital

-   Unificar modelo de pedido.
-   Implementar ciclo de status.
-   Criar cardápio público.
-   Implementar carrinho e cálculo server-side.
-   Implementar retirada e delivery básico.
-   Implementar atualizações em tempo real.

**Saída:** pedidos próprios entram no mesmo painel operacional.

### Etapa 5 --- Cozinha e impressão

-   Implementar fila de produção.
-   Criar estações.
-   Integrar SignalR.
-   Implementar impressão inicial.
-   Definir agente local se necessário.
-   Testar falha e reenvio.

**Saída:** cozinha recebe e acompanha pedidos.

### Etapa 6 --- Piloto e estabilização

-   Instalar em um estabelecimento piloto.
-   Treinar equipe.
-   Medir tempo de lançamento e fechamento de pedido.
-   Acompanhar falhas de impressão e conexão.
-   Validar relatórios e conciliação.
-   Corrigir problemas antes de ampliar o escopo.

**Saída:** MVP validado em operação real.

### Etapa 7 --- Módulos de expansão

Adicionar, conforme prioridade comercial:

1.  Mesas e comandas.
2.  Estoque e ficha técnica.
3.  Delivery com entregadores.
4.  CRM e fidelidade.
5.  Financeiro.
6.  Integrações com WhatsApp e marketplaces.
7.  Fiscal.
8.  Multiunidade avançado e BI.

## 43. Definição de pronto (Definition of Done)

Uma funcionalidade só é considerada concluída quando:

-   Requisitos e regras de negócio estão documentados.
-   Critérios de aceite foram atendidos.
-   Autorização e isolamento multi-tenant foram testados.
-   Validações ocorrem no servidor.
-   Erros são tratados e apresentados de forma consistente.
-   Logs e auditoria foram adicionados quando necessário.
-   Testes unitários e de integração relevantes passam.
-   Migrações de banco foram revisadas.
-   OpenAPI e documentação foram atualizadas.
-   Interface possui estados de carregamento, erro e vazio.
-   Não há segredos ou dados sensíveis no código/logs.
-   A funcionalidade foi validada no ambiente de homologação.

## 44. Indicadores para validar o MVP

-   Tempo médio para registrar um pedido no PDV.
-   Tempo entre recebimento e aceite do pedido.
-   Tempo de preparação.
-   Percentual de pedidos com erro ou cancelamento.
-   Falhas de impressão por quantidade de trabalhos.
-   Diferença de caixa por turno.
-   Pedidos duplicados (meta: zero).
-   Divergências de pagamento.
-   Disponibilidade do sistema.
-   Satisfação dos operadores e clientes.

## 45. Riscos e decisões em aberto

  -----------------------------------------------------------------------
  Tema                    Risco                   Decisão necessária
  ----------------------- ----------------------- -----------------------
  Fiscal                  Complexidade estadual e Escolher parceiro e
                          mudanças legais         validar enquadramento

  Marketplaces            APIs, contratos e       Priorizar integrações
                          homologação             com demanda comprovada

  Impressão               Navegador não acessa    Escolher agente local
                          livremente impressora   ou impressão simples
                          local                   

  Offline                 Conflitos de dados e    Definir escopo real de
                          duplicidade             contingência

  Multi-tenant            Vazamento entre         Testes e controles em
                          clientes                todas as camadas

  Estoque                 Baixas incorretas por   Definir momento de
                          ficha técnica           baixa e estorno

  Pagamentos              Webhooks duplicados ou  Idempotência e
                          atrasados               conciliação

  SaaS                    Inadimplência e         Política contratual e
                          cancelamento            retenção de dados
  -----------------------------------------------------------------------

## 46. Decisões que precisam ser tomadas antes de iniciar

1.  O primeiro cliente-alvo será lanchonete, restaurante com salão ou
    delivery?
2.  O MVP terá apenas pagamento registrado manualmente ou integração com
    gateway?
3.  O primeiro release emitirá documento fiscal ou usará integração
    posterior?
4.  O PDV precisa funcionar offline desde a primeira versão?
5.  A impressão será via navegador ou agente local?
6.  Qual marketplace será priorizado após validar o canal próprio?
7.  O cadastro de clientes será compartilhado entre unidades da mesma
    organização?
8.  O estoque será obrigatório no MVP ou ficará para a segunda fase?

------------------------------------------------------------------------

# ANEXO A --- Glossário

  -----------------------------------------------------------------------
  Termo                               Definição
  ----------------------------------- -----------------------------------
  PDV                                 Ponto de Venda; interface para
                                      registrar vendas

  SaaS                                Software disponibilizado como
                                      serviço por assinatura

  Tenant                              Organização cliente isolada
                                      logicamente na plataforma

  Unidade                             Estabelecimento físico pertencente
                                      a uma organização

  KDS                                 Kitchen Display System; painel de
                                      produção da cozinha

  Comanda                             Registro de consumo associado a
                                      mesa, cliente ou atendimento

  CMV                                 Custo da Mercadoria Vendida

  NFC-e                               Nota Fiscal de Consumidor
                                      Eletrônica

  NF-e                                Nota Fiscal Eletrônica

  Outbox                              Padrão para publicar eventos de
                                      forma confiável após persistência

  Idempotência                        Propriedade que evita efeitos
                                      duplicados ao repetir uma operação

  Snapshot                            Cópia dos dados comerciais
                                      relevantes no instante da operação

  RPO                                 Perda máxima de dados aceitável
                                      medida em tempo

  RTO                                 Tempo máximo desejado para
                                      recuperação do serviço
  -----------------------------------------------------------------------

# ANEXO B --- Referências técnicas para consulta

Consultar sempre a documentação atual e as versões suportadas:

-   ASP.NET Core: https://learn.microsoft.com/aspnet/core
-   .NET: https://learn.microsoft.com/dotnet
-   Entity Framework Core: https://learn.microsoft.com/ef/core
-   PostgreSQL: https://www.postgresql.org/docs/
-   SignalR: https://learn.microsoft.com/aspnet/core/signalr
-   OpenTelemetry .NET: https://opentelemetry.io/docs/languages/dotnet/
-   LGPD --- Lei nº 13.709/2018:
    https://www.planalto.gov.br/ccivil_03/\_ato2015-2018/2018/lei/l13709.htm
-   Portal Nacional da NFC-e: https://www.nfce.fazenda.gov.br/portal/
-   iFood para Parceiros: https://parceiros.ifood.com.br/

------------------------------------------------------------------------

**Fim do documento.**

Este documento deve evoluir junto com a descoberta do produto. Antes de
implementar cada módulo, transforme os requisitos correspondentes em
histórias menores, regras detalhadas, exemplos de entrada/saída e testes
automatizados.
