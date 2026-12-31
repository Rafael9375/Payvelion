# 🔗 CorrelationId

Decisão registrada na ADR [0002](adr/0002-correlation-id-middleware.md).

## 🎯 Objetivo

Identificar uma requisição HTTP de ponta a ponta: o mesmo identificador aparece na resposta enviada ao cliente e em todos os logs gerados durante o processamento. Quando um cliente relata um problema, basta o valor do header `X-Correlation-ID` da resposta para encontrar os logs correspondentes.

## 🏷️ Convenção do header `X-Correlation-ID`

| Header recebido | Resultado |
|---|---|
| Um único GUID válido (ex.: `3f2b8c1e-9a4d-4e7b-8c21-5d6f7a8b9c0d`) | Reutilizado |
| Ausente | Novo `Guid.NewGuid()` |
| Inválido ou vazio (`abc`, `""`) | Novo `Guid.NewGuid()` |
| `00000000-0000-0000-0000-000000000000` (`Guid.Empty`) | Novo `Guid.NewGuid()` |
| Múltiplos valores (header repetido ou separado por vírgula) | Novo `Guid.NewGuid()` |

- A resposta **sempre** contém `X-Correlation-ID`, no formato `D` (minúsculo, com hífens), inclusive em respostas 404 e de erro.
- Os formatos aceitos são os de `Guid.TryParse` (`D`, `N`, `B`, `P`). O valor é normalizado para `D` na resposta.

## 🧪 Swagger

O header aparece como parâmetro opcional `X-Correlation-ID` (`string`, formato `uuid`) na seção **Parameters** de todas as operações, inclusive as que forem criadas depois. Quem o adiciona é o `CorrelationIdOperationTransformer` (`Infrastructure/Correlation/`), registrado em `AddOpenApi()` no `Setup.cs`. Não é preciso declarar `[FromHeader]` nos Controllers.

- Campo vazio: o Swagger não envia o header e a API gera um novo GUID.
- GUID informado: a resposta devolve o mesmo valor em `X-Correlation-ID` (visível em **Response headers**).
- Se uma operação já documentar `X-Correlation-ID` no header, o transformer não adiciona outro.

## ⚙️ Funcionamento do middleware

`Infrastructure/Correlation/CorrelationIdMiddleware.cs`, primeiro componente de `Setup.UseApplicationPipeline()`:

1. Lê o header `X-Correlation-ID` e decide entre reutilizar o valor ou gerar um novo.
2. Inicializa o `CorrelationContext` da requisição, que não pode ser alterado depois.
3. Registra, com `Response.OnStarting`, a escrita do header na resposta. Por ser aplicado quando a resposta começa, o header sobrevive à limpeza feita por tratadores de exceção.
4. Abre o escopo de logging `CorrelationId` e executa o restante do pipeline dentro dele.

```
Cliente ──► CorrelationIdMiddleware ──► Swagger (Dev) ──► HTTPS ──► Authorization ──► Controller
              │ resolve o Guid                                                         │
              │ CorrelationContext.Initialize(id)               ICorrelationContext ◄──┘ (DI)
              │ logger.BeginScope(CorrelationId)  ── logs seguintes incluem o id ──►
              ▼
Cliente ◄── resposta + X-Correlation-ID
```

## 🧬 Por que Scoped

- O ASP.NET Core cria um escopo de DI por requisição: uma instância Scoped é exclusiva daquela requisição e descartada ao fim dela. Isso garante o isolamento entre requisições simultâneas sem estado estático.
- A classe concreta é registrada uma única vez, e a interface resolve essa mesma instância (`Setup.AddCorrelation()`). O middleware inicializa o objeto que os consumidores leem.
- O middleware convencional é criado uma única vez (é singleton na prática). Por isso, o `CorrelationContext` é recebido no `InvokeAsync`, e não no construtor, o que evita capturar a instância da primeira requisição.

## 💉 Exemplo de uso

```csharp
using Payvelion.Infrastructure.Correlation;

public sealed class PaymentService(ICorrelationContext correlationContext, ILogger<PaymentService> logger) : IPaymentService
{
    public PaymentResponse Process(PaymentRequest request)
    {
        // Não é preciso informar o CorrelationId no log: o escopo já o inclui.
        logger.LogInformation("Processando pagamento");

        // Uso explícito, quando necessário (ex.: gravar junto com uma entidade).
        var correlationId = correlationContext.CorrelationId;
        ...
    }
}
```

`ICorrelationContext` só permite leitura. Lê-lo fora de uma requisição HTTP lança `InvalidOperationException`.

## 📜 Logs

- `appsettings.json` configura o console com `FormatterName: simple` e `IncludeScopes: true`. Sem `FormatterName`, o console logger ignora as `FormatterOptions` e não exibe escopos.
- Exemplo de saída:

```
info: Microsoft.AspNetCore.Routing.EndpointMiddleware[0]
      => SpanId:99bc…, TraceId:984b…, ParentId:0000… => ConnectionId:0HNR… => RequestPath:/api/home RequestId:0HNR…:00000001 => CorrelationId: 3f2b8c1e-9a4d-4e7b-8c21-5d6f7a8b9c0d
      Executing endpoint 'Payvelion.Features.Home.Controllers.HomeController.Get (Payvelion)'
```

- Os logs de início e fim da requisição (`Microsoft.AspNetCore.Hosting.Diagnostics`) são escritos antes do middleware e não incluem o CorrelationId; use o `RequestId` ou o `TraceId` para relacioná-los.

## 🆚 CorrelationId, TraceId e IdempotencyKey

| | CorrelationId | TraceId | IdempotencyKey |
|---|---|---|---|
| Finalidade | Correlacionar logs e respostas de uma operação | Rastreamento distribuído (W3C Trace Context / OpenTelemetry) | Evitar que a mesma operação seja executada duas vezes |
| Origem | Cliente (`X-Correlation-ID`) ou gerado pela API | Gerado pelo runtime (`Activity`) ou recebido em `traceparent` | Cliente, por operação de negócio |
| Escopo | Uma requisição (propagável a outros serviços) | Um trace e seus spans | Uma operação de negócio, inclusive entre tentativas |
| Muda em um retry? | Pode mudar | Muda | **Não** muda |
| Uso no Payvelion | `ICorrelationContext` e escopo de log | Mantido pelo ASP.NET Core; não é sobrescrito | Ainda não implementado |

O CorrelationId nunca deve ser usado como chave de idempotência: o cliente pode reenviar o mesmo valor em operações diferentes ou gerar um novo a cada tentativa.

## 🔭 Evolução futura: propagação entre serviços

Hoje o Payvelion não faz chamadas HTTP de saída, por isso nenhuma infraestrutura de propagação foi criada. Quando houver uma integração (ex.: BFF → APIs), a abordagem prevista é:

- Usar `IHttpClientFactory` com um `DelegatingHandler` que adicione `X-Correlation-ID` às requisições de saída, removendo um valor existente antes para evitar duplicidade e sem gerar um novo identificador.
- Os handlers do `IHttpClientFactory` são reaproveitados e criados em um escopo de DI próprio, diferente do escopo da requisição. Por isso, o handler **não** deve receber `ICorrelationContext` pelo construtor: obteria uma instância não inicializada ou a de outra requisição. Ele deve ler o valor no momento do envio, a partir da requisição atual (ex.: `IHttpContextAccessor.HttpContext.RequestServices.GetRequiredService<ICorrelationContext>()`).
- Cobrir com testes a presença de um único header e o isolamento entre requisições concorrentes.
