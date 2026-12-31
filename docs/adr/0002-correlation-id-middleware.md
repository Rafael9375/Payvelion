# 0002 — CorrelationId por requisição com middleware e contexto Scoped

- **Data:** 2026-12-31
- **Status:** Aceita

## Contexto e problema

O Payvelion não tinha um identificador para correlacionar os logs e as respostas de uma mesma requisição HTTP. Sem ele, não é possível relacionar o erro relatado por um cliente aos logs da API nem, no futuro, rastrear uma operação que passe por mais de um serviço.

O identificador precisa estar disponível por injeção de dependência para qualquer serviço, aparecer nos logs sem ser informado manualmente em cada chamada e ser isolado entre requisições simultâneas.

## Estrutura anterior

- Todo o código de aplicação ficava em `Features/<Servico>/` (Vertical Slice Architecture); não havia pasta para componentes transversais.
- O pipeline HTTP em `Setup.UseApplicationPipeline()` não tinha middlewares próprios.
- O console logger usava a configuração padrão, sem exibir os escopos de logging.

## Decisão e descrição da alteração

1. **Nova pasta `Infrastructure/`** para componentes transversais, que não pertencem a uma fatia. O CorrelationId fica em `Infrastructure/Correlation/` (namespace `Payvelion.Infrastructure.Correlation`):
   - `ICorrelationContext`: leitura do `Guid CorrelationId`, sem dependência do ASP.NET Core.
   - `CorrelationContext`: implementação `sealed` que só pode ser inicializada uma vez, com um GUID diferente de `Guid.Empty`.
   - `CorrelationIdMiddleware`: middleware convencional (`RequestDelegate`, `InvokeAsync`).
2. **Header `X-Correlation-ID`:** reutilizado quando contém um único GUID válido e diferente de `Guid.Empty`; nos demais casos (ausente, inválido, vazio ou com múltiplos valores) é gerado um novo `Guid.NewGuid()`. O valor é sempre devolvido no header da resposta, no formato `D`.
3. **Ciclo de vida Scoped**, registrado em `Setup.AddCorrelation()`: a classe concreta é registrada com `AddScoped`, e a interface resolve essa mesma instância por fábrica. O middleware recebe a dependência no `InvokeAsync`, e não no construtor.
4. **Header da resposta via `Response.OnStarting`:** o header é aplicado no momento em que a resposta começa, o que o preserva mesmo quando um tratador de exceções limpa a resposta antes de escrever o erro.
5. **Logging:** `ILogger.BeginScope` com a propriedade estruturada `CorrelationId`, ativo durante toda a execução dos componentes seguintes. O console logger passa a usar `FormatterName: simple` com `IncludeScopes: true` em `appsettings.json`.
6. **Posição no pipeline:** primeiro componente registrado em `UseApplicationPipeline()`.
7. **Documentação OpenAPI:** o `CorrelationIdOperationTransformer` (Operation Transformer do `Microsoft.AspNetCore.OpenApi`, gerador do documento usado pelo projeto) adiciona o header opcional `X-Correlation-ID` (`string`/`uuid`) a todas as operações, sem duplicá-lo. Os Controllers não declaram o header.
8. **Propagação HTTP:** não implementada, pois o projeto ainda não faz chamadas HTTP de saída. A abordagem futura está descrita em `docs/correlation-id.md`.

## Motivação técnica

- O Scoped já oferece uma instância por requisição e o isolamento entre requisições, sem estado estático nem `AsyncLocal` próprio.
- Com um único registro da classe concreta, middleware e consumidores compartilham o mesmo objeto, sem o risco de duas instâncias por requisição.
- Expor apenas leitura na interface impede que um consumidor altere o identificador.
- O escopo de logging adiciona o CorrelationId a todos os logs da requisição, inclusive os do framework, sem alterar `Activity.TraceId` nem `HttpContext.TraceIdentifier`.

## Alternativas consideradas

- **Usar `HttpContext.TraceIdentifier` ou `Activity.TraceId`:** descartado. São identificadores técnicos do servidor e do rastreamento distribuído e não devem ser sobrescritos com um valor recebido do cliente.
- **`IHttpContextAccessor` nos consumidores:** descartado. Acoplaria Services e BusinessRules ao ASP.NET Core.
- **Propriedade estática ou `AsyncLocal` próprio:** descartado. O contêiner de DI já resolve o isolamento por requisição.
- **Pacote de terceiros (ex.: CorrelationId, Serilog enrichers):** descartado. A implementação é pequena e o projeto evita novas dependências.
- **Colocar o componente em `Features/`:** descartado. `Features/` contém fatias de negócio com Controllers, Services e BusinessRules, e o CorrelationId é transversal.

## Consequências

**Benefícios**

- Toda resposta HTTP (inclusive 404 e erros) devolve `X-Correlation-ID`.
- Qualquer classe obtém o identificador injetando `ICorrelationContext`.
- Os logs da requisição trazem o CorrelationId como propriedade estruturada.

**Riscos e impactos**

- Nova convenção estrutural: componentes transversais em `Infrastructure/<Assunto>/`.
- Ler `ICorrelationContext.CorrelationId` fora de uma requisição HTTP (ex.: tarefas em segundo plano) lança `InvalidOperationException`, porque o contexto não foi inicializado.
- Logs escritos antes do middleware não têm o CorrelationId: o início e o fim da requisição, registrados pelo `Microsoft.AspNetCore.Hosting`, e a página de exceção de desenvolvimento, que o ASP.NET Core insere automaticamente antes dos middlewares da aplicação. O header da resposta é mantido nesses casos.
- O valor recebido do cliente é confiável apenas como identificador de correlação, nunca como dado de segurança ou de idempotência.
