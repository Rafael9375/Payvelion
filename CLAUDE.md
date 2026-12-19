# CLAUDE.md

Instruções persistentes para implementações neste repositório. Visão geral, estrutura e execução: ver `README.md`. Decisões arquiteturais: ver `docs/adr/`.

## Antes de alterar qualquer coisa

- Leia este arquivo e as ADRs relevantes em `docs/adr/`.
- Siga os padrões existentes. Não introduza novos padrões arquiteturais, tecnologias ou pacotes NuGet sem autorização explícita.
- Não implemente nada fora do escopo pedido e evite abstrações desnecessárias.
- Em caso de conflito ou ambiguidade entre padrões existentes, peça esclarecimento.
- Se identificar uma inconsistência na estrutura existente, não a replique: comunique-a antes de propor alterações no padrão.
- Toda alteração segue o fluxo de versionamento descrito em "Versionamento e Pull Requests".

## Versionamento e Pull Requests

Regras obrigatórias, aplicadas automaticamente a toda implementação, correção, refatoração ou alteração solicitada.

### Branches principais

- `main`: versão estável do projeto.
- `develop`: branch de integração e validação das implementações.
- Nunca faça commits diretamente na `main` ou na `develop`.
- Nunca faça merges sem autorização explícita do desenvolvedor.
- Nunca use force push, não descarte alterações locais e não configure regras de proteção de branches sem autorização.

### Fluxo obrigatório

1. Verifique se há alterações locais pendentes (`git status`). Se houver, não as descarte nem sobrescreva: peça orientação.
2. Atualize a `main` com a versão remota.
3. Crie a branch de trabalho a partir da `main` atualizada, nunca da `develop`.
4. Nomeie a branch conforme o padrão abaixo.
5. Implemente respeitando as regras deste arquivo.
6. Execute as validações e testes aplicáveis (`dotnet build`, `dotnet test`).
7. Faça o commit na branch de trabalho.
8. Publique a branch no repositório remoto.
9. Abra uma Pull Request direcionada à `develop`.
10. Preencha a descrição (template em `.github/pull_request_template.md`) e atribua as labels aplicáveis.
11. Informe o link da Pull Request ao desenvolvedor e aguarde a aprovação.

A promoção da `develop` para a `main` ocorre somente por uma Pull Request específica, mediante solicitação ou autorização explícita do desenvolvedor, e sempre com uma versão de release definida (ver "Releases e versionamento semântico").

Se uma operação remota não puder ser realizada (autenticação, permissões ou ferramentas), informe o impedimento e não simule a execução.

### Nomenclatura de branches

Padrão: `<tipo>/<descricao-em-kebab-case>`.

- Somente letras minúsculas, em inglês, com hífens separando as palavras.
- Descrições curtas, objetivas e identificáveis. Evite nomes genéricos (`feat/update`, `fix/changes`, `feat/new-service`).
- Sem datas ou identificadores numéricos desnecessários.

| Prefixo | Finalidade |
|---|---|
| `feat` | Nova funcionalidade |
| `fix` | Correção de bug |
| `refactor` | Refatoração de código |
| `config` | Alteração de configuração |
| `test` | Implementação ou alteração de testes |
| `docs` | Documentação |
| `perf` | Otimização de desempenho |
| `infra` | Infraestrutura |
| `chore` | Manutenção técnica |
| `ci` | CI/CD |

Exemplos: `feat/payment-idempotency`, `fix/payment-validation`, `refactor/service-registration`, `infra/sql-server-setup`.

### Commits

Conventional Commits: `<tipo>(<escopo>): <descricao>`, com escopo opcional e descrição curta e objetiva em inglês.

Exemplos: `feat(payment): implement idempotency`, `fix(payment): prevent invalid amounts`, `refactor(setup): simplify service registration`, `docs: update development workflow`.

### Pull Requests

- Título objetivo, preferencialmente no padrão Conventional Commits.
- Descrição em português, concisa, seguindo o template `.github/pull_request_template.md`:
  - **Objetivo**: finalidade da implementação e problema que resolve.
  - **Alterações realizadas**: principais alterações.
  - **Impactos** (quando aplicável): contratos e retrocompatibilidade, configuração, novas dependências, banco de dados, integrações externas, arquitetura, riscos ou impedimentos.
  - **Validação**: testes e validações efetivamente executados, resultados e limitações.
  - **ADRs**: ADRs relacionadas, quando existirem.
- Não invente resultados de testes, impactos ou validações. Use apenas informações verificadas.

### Labels

Atribua à Pull Request todas as labels pertinentes às alterações efetivamente realizadas, e nenhuma sem justificativa. Preserve as labels existentes no repositório.

| Label | Uso |
|---|---|
| `feature` | Nova funcionalidade |
| `backward-compatible` | Alteração de contrato cuja retrocompatibilidade foi avaliada e preservada |
| `breaking-change` | Quebra de compatibilidade |
| `contract` | Alteração de contratos |
| `config` | Alteração de configuração |
| `bug` | Correção de bug |
| `blocked` | Somente quando houver impedimento real ainda não resolvido |
| `refactor` | Refatoração de código |
| `integration` | Integração com API externa |
| `database` | Banco de dados e persistência |
| `security` | Segurança |
| `performance` | Otimização de desempenho |
| `observability` | Logs, métricas e rastreamento |
| `tests` | Testes automatizados |
| `documentation` | Documentação |
| `architecture` | Alteração arquitetural |
| `dependencies` | Alteração de dependências |
| `ci-cd` | Automação de build e deploy |
| `infrastructure` | Infraestrutura |

## Releases e versionamento semântico

Decisão registrada na ADR `0001-manual-ci-cd-and-semantic-versioning`.

- Padrão: Semantic Versioning com tags Git **anotadas** no formato `vMAJOR.MINOR.PATCH` (ex.: `v0.1.0`).
  - `MAJOR`: alterações incompatíveis. `MINOR`: funcionalidades retrocompatíveis. `PATCH`: correções e melhorias retrocompatíveis.
- O versionamento de releases é independente das versões arquiteturais do planejamento de estudos.
- Toda Pull Request de promoção `develop` → `main` possui uma versão de release:
  1. Antes do merge, informe a versão atual (última tag), a versão proposta e a justificativa do incremento.
  2. Solicite a autorização do desenvolvedor para a versão proposta.
  3. Informe a versão no título ou na descrição da Pull Request de promoção.
  4. Após o merge autorizado, crie a tag anotada exatamente no commit de merge da `main` (`git tag -a vX.Y.Z <sha> -m "Release vX.Y.Z"`) e envie-a ao remoto (`git push origin vX.Y.Z`).
- Nunca crie tags de release em branches de implementação ou na `develop`.
- Nunca sobrescreva, mova ou apague tags existentes.
- Tags Git de versão não se confundem com labels de Pull Request.
- Não crie GitHub Releases sem autorização.
- A criação da tag não dispara a pipeline.

## CI/CD

- Pipeline única em `.github/workflows/ci-cd.yml`, acionada **exclusivamente** por `workflow_dispatch` (execução manual). Não adicione gatilhos automáticos (push, pull request, merge, tags ou agendamentos).
- Não execute o workflow nem o deploy real sem autorização explícita do desenvolvedor.
- Separação de responsabilidades:
  - **CI** (runner hospedado pelo GitHub, Ubuntu): valida a release, restaura, compila em Release, testa, publica somente a API (framework-dependent, `UseAppHost=false`) e envia o artefato `payvelion-vX.Y.Z-<sha>`.
  - **CD** (Self-Hosted Runner `payvelion-local`, label `payvelion-deploy`): depende da CI (`needs`), usa exatamente o artefato da CI, não faz checkout nem recompila, substitui o conteúdo de `C:\PayvelionServer\Deploy`, valida os arquivos essenciais e não inicia a aplicação.
- A pipeline só prossegue a partir da `main` e de um commit com tag de release válida.
- A execução manual da versão implantada é feita por `deploy/start.cmd` (incluído no artefato): ambiente `Development`, `http://localhost:8080`, Swagger em `/swagger`.
- Não configure IIS, Docker, Windows Service, Agendador de Tarefas, health checks ou estratégias de rollback sem autorização.

### Segurança do Self-Hosted Runner

O repositório é público e o runner fica no computador do desenvolvedor:

- Nunca execute código de Pull Requests (principalmente de forks) no runner local; o job de CD não faz checkout do repositório.
- Permissões mínimas para o `GITHUB_TOKEN` (`contents: read`), declaradas no workflow.
- Nenhum token, credencial ou informação sensível no YAML.
- Actions externas referenciadas por SHA completo, com a versão correspondente em comentário (ex.: `uses: actions/checkout@<sha> # v7.0.1`).
- Não execute scripts de fontes externas não confiáveis nem comandos com privilégios administrativos.
- Não reinstale ou reconfigure o runner e não altere configurações de segurança do repositório ou da máquina sem autorização.
- Operações de deploy em PowerShell validam o diretório de destino antes de remover arquivos e nunca removem nada fora de `C:\PayvelionServer\Deploy`.

### Organização dos workflows

- Emojis nos nomes do workflow, dos jobs e dos steps, com títulos curtos e intuitivos.
- Identificadores técnicos (ids, variáveis, jobs) em inglês; comentários explicativos em português.
- Cada seção relevante (gatilhos, permissões, variáveis, concorrência, validação da release, CI, CD, artefatos, validação do deploy) é precedida por um bloco de comentário separador com uma breve descrição. Evite comentários redundantes.
- Resumo da execução via `GITHUB_STEP_SUMMARY`, sem apresentar sucesso para etapas que falharam ou não foram executadas.
- O resumo é apenas informativo: somente ele usa `continue-on-error: true`. Etapas de build, testes, deploy e validação nunca usam `continue-on-error`.
- Steps no runner Windows usam `shell: pwsh` (PowerShell 7). Não use `shell: powershell` (Windows PowerShell 5.1): ele lê os scripts gerados pelo runner (UTF-8 sem BOM) como ANSI e corrompe emojis e acentos, podendo quebrar a interpretação do script.
- Grave o `GITHUB_STEP_SUMMARY` em UTF-8 sem BOM.
- Valide o YAML antes do commit.
- Ao alterar a pipeline, atualize a seção "CI/CD" do `README.md`, este arquivo e, se a decisão mudar, registre uma nova ADR.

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
