# CLAUDE.md

Instruções persistentes para implementações neste repositório. Visão geral, estrutura e execução: ver `README.md`. Decisões arquiteturais: ver `docs/adr/`.

## Antes de alterar qualquer coisa

- Leia este arquivo e as ADRs relevantes em `docs/adr/`.
- Siga os padrões existentes. Não introduza novos padrões arquiteturais, tecnologias ou pacotes NuGet sem autorização explícita.
- Não implemente nada fora do escopo pedido e evite abstrações desnecessárias.
- Em caso de conflito ou ambiguidade entre padrões existentes, peça esclarecimento.
- Se identificar uma inconsistência na estrutura existente, não a replique: comunique-a antes de propor alterações no padrão.

## Arquitetura

- Vertical Slice Architecture: cada serviço fica em `Features/<Servico>/`.
- Fluxo de dependências dentro de um serviço (somente neste sentido):
  `Controllers` → `I<Servico>Service` → `I<Servico>BusinessRules`.
- `Controllers`: apenas recebem a requisição, chamam a Service e retornam o resultado HTTP. Sem regra de negócio.
- `Service`: orquestra a operação e monta os objetos de `Contracts/Responses`.
- `BusinessRules`: concentra as regras de negócio e os valores definidos pelo negócio.
- `Contracts/Requests` e `Contracts/Responses`: modelos de entrada e saída da API.
- Um serviço não referencia classes internas de outro serviço.

## Estrutura obrigatória de um serviço

```
Features/<Servico>/
├── BusinessRules/   I<Servico>BusinessRules.cs, <Servico>BusinessRules.cs
├── Contracts/
│   ├── Requests/    <Servico>Request.cs  (ou .gitkeep se ainda não houver request)
│   └── Responses/   <Servico>Response.cs
├── Controllers/     <Servico>Controller.cs
└── Service/         I<Servico>Service.cs, <Servico>Service.cs
```

## Convenções de código

- Identificadores (classes, métodos, namespaces) em inglês. Comentários, mensagens de log e descrições de testes em português.
- Namespace segue a pasta: `Payvelion.Features.<Servico>.<Camada>` (ex.: `Payvelion.Features.Home.Service`).
- Classes concretas são `sealed`. Dependências são recebidas por primary constructor.
- Contratos (`Requests`/`Responses`) são `sealed record`.
- Controllers: `[ApiController]`, rota explícita em minúsculas `[Route("api/<servico>")]`, herdam `ControllerBase`, declaram `[ProducesResponseType<T>]` e retornam `ActionResult<T>`.
- Nullable reference types e implicit usings estão habilitados; mantenha o código sem avisos de compilação.

## Configuração e injeção de dependências

- `Program.cs` permanece mínimo: apenas chama `AddApplicationServices()` e `UseApplicationPipeline()`.
- Toda configuração (DI, pipeline, Swagger, infraestrutura) fica centralizada em `Setup.cs`.
- Dependências de serviços são registradas em `Setup.AddFeatures()`, agrupadas por serviço com um comentário `// <Servico>`, como `AddScoped<IInterface, Implementacao>()`.
- Configurações por ambiente ficam em `appsettings.json` / `appsettings.{Ambiente}.json`. Nunca registre credenciais ou segredos em arquivos versionados.
- Recursos exclusivos de desenvolvimento (Swagger, abertura do navegador, encerramento ao fechar o Swagger) ficam restritos a `app.Environment.IsDevelopment()`.
- Pacotes NuGet são declarados diretamente em cada `.csproj` (não há gerenciamento centralizado de pacotes).

## Testes

- Projeto `Payvelion.Tests` (xUnit + NSubstitute), com pastas espelhando o projeto: `Payvelion.Tests/Features/<Servico>/<Camada>/<Classe>Tests.cs`.
- Apenas testes unitários. Cada camada é testada isoladamente, substituindo a camada seguinte com `Substitute.For<T>()`:
  - `Controllers`: verificar que a Service é chamada corretamente e que o resultado HTTP contém o retorno dela.
  - `Service`: verificar que a BusinessRules é chamada corretamente e que o response é montado com o retorno dela.
  - `BusinessRules`: verificar os valores e regras definidos pelo negócio.
  - `Setup`: ao criar um serviço, adicionar seus pares interface/implementação ao `[InlineData]` de `SetupTests`.
- Todo teste termina com uma asserção do xUnit (`Assert.*`). Para verificar chamadas, use `Assert.Single`/`Assert.DoesNotContain` sobre `substituto.ReceivedCalls()`, e não `Received()`/`DidNotReceive()` como verificação final.
- Todo teste tem `DisplayName` no formato `"[MetodoTestado] Deve <resultado> quando <condição>"`, ou `"[MetodoTestado] Deve <resultado>"` quando não houver condição. Para verificações negativas, use `"Não deve ..."`.
- Nome do método de teste em português: `<MetodoTestado>_Deve<Resultado>[Quando<Condicao>]`.
- Execute `dotnet test` após qualquer alteração e garanta que todos os testes passam.

## Criação de novos serviços

- A estrutura do serviço `Home` é a referência obrigatória. Antes de criar um serviço, analise os serviços existentes e identifique os padrões reutilizáveis.
- Replique estrutura, convenções e mecanismos de configuração; adapte somente o que for específico do domínio do novo serviço.
- Não replique regras de negócio, credenciais ou configurações específicas de outros serviços.
- Checklist ao criar um serviço:
  1. Criar `Features/<Servico>/` com todas as camadas acima.
  2. Registrar as dependências em `Setup.AddFeatures()`.
  3. Criar os testes de cada camada em `Payvelion.Tests/Features/<Servico>/` e atualizar `SetupTests`.
  4. Adicionar as requisições de exemplo em `Payvelion.http`.
  5. Compilar sem avisos e executar `dotnet test`.
- Se a solicitação tiver todas as informações necessárias, crie o serviço sem pedir confirmações redundantes. Se faltar informação essencial, pergunte antes.
- Criar um serviço seguindo este padrão não exige ADR.

## Alterações arquiteturais e ADRs

Quando uma solicitação alterar a estrutura ou a arquitetura estabelecida:

1. Identifique explicitamente o que será alterado.
2. Explique a motivação técnica.
3. Apresente os impactos esperados e os padrões existentes afetados.
4. Antes de implementar, pergunte se o desenvolvedor deseja registrar uma ADR. Não pergunte se a solicitação já pedir a ADR. Se a alteração for autorizada sem ADR, prossiga sem gerar o documento.

Formato das ADRs (MADR simplificado):

- Local: `docs/adr/`. Nome sequencial e descritivo: `NNNN-titulo-em-kebab-case.md` (ex.: `0001-centralize-package-management.md`).
- Seções: Título · Data · Status · Contexto e problema · Estrutura/arquitetura anterior · Decisão e descrição da alteração · Motivação técnica · Alternativas consideradas (quando aplicável) · Consequências (benefícios, riscos e impactos).
- Nunca apague ou reescreva ADRs existentes. Quando uma decisão for substituída, crie uma nova ADR e marque a anterior com o status `Substituída por NNNN`, preservando o conteúdo.

## Manutenção da documentação

- Atualize o `README.md` quando mudar a estrutura do repositório, a arquitetura ou a localização das configurações.
- Atualize este `CLAUDE.md` somente quando uma mudança de padrão for explicitamente aprovada pelo desenvolvedor, refletindo as ADRs aprovadas.
