# 💳 Payvelion

API REST em ASP.NET Core (.NET 9). No momento, expõe um único serviço de exemplo (`Home`), que serve de referência para os próximos serviços.

## 🏛️ Arquitetura

**Vertical Slice Architecture**: o código é organizado por funcionalidade (serviço), e não por camada técnica global.

- Cada serviço fica em uma pasta própria dentro de `Features/` e contém todas as camadas de que precisa.
- Dentro de um serviço, as dependências seguem um único sentido:

```
Controllers  ──►  Service  ──►  BusinessRules
     │               │
     └──── Contracts (Requests / Responses) ────┘
```

| Camada | Responsabilidade |
|---|---|
| `Controllers` | Expõe os endpoints HTTP e delega para a Service. Não contém regra de negócio. |
| `Service` | Orquestra a operação e monta os contratos de resposta. |
| `BusinessRules` | Concentra as regras de negócio do serviço. |
| `Contracts` | Modelos de entrada (`Requests`) e saída (`Responses`) da API. |

As camadas `Service` e `BusinessRules` são expostas por interfaces (`I<Nome>Service`, `I<Nome>BusinessRules`) e injetadas via construtor.

Componentes transversais, que não pertencem a uma fatia, ficam em `Infrastructure/<Assunto>/` (ADR [0002](docs/adr/0002-correlation-id-middleware.md)).

### 🔗 CorrelationId

Toda requisição recebe um CorrelationId: o valor do header `X-Correlation-ID`, quando é um único GUID válido, ou um novo GUID. Ele é devolvido no header `X-Correlation-ID` da resposta, aparece nos logs da requisição e pode ser lido por injeção de `ICorrelationContext`. Detalhes em [docs/correlation-id.md](docs/correlation-id.md).

## 🧰 Tecnologias

| Uso | Tecnologia |
|---|---|
| Plataforma | .NET 9 / ASP.NET Core (Controllers) |
| Documentação da API | `Microsoft.AspNetCore.OpenApi` (documento OpenAPI) + `Swashbuckle.AspNetCore.SwaggerUI` (interface Swagger) |
| Testes | xUnit, NSubstitute, coverlet |

## 📁 Estrutura do repositório

```
Payvelion/
├── .github/
│   ├── workflows/
│   │   └── ci-cd.yml                  # Pipeline manual de CI/CD (GitHub Actions)
│   └── pull_request_template.md       # Template de descrição das Pull Requests
├── deploy/
│   └── start.cmd                      # Executa a API publicada (incluído no artefato)
├── docs/
│   ├── adr/                           # Decisões arquiteturais (ADRs)
│   └── correlation-id.md              # Funcionamento e uso do CorrelationId
├── Features/                          # Um diretório por serviço (vertical slices)
│   └── Home/
│       ├── BusinessRules/             # Regras de negócio (interface + implementação)
│       ├── Contracts/
│       │   ├── Requests/              # Modelos de entrada (vazio por enquanto)
│       │   └── Responses/             # Modelos de saída
│       ├── Controllers/               # Endpoints HTTP
│       └── Service/                   # Orquestração (interface + implementação)
├── Infrastructure/                    # Componentes transversais (fora das fatias)
│   └── Correlation/                   # CorrelationId: contexto Scoped e middleware
├── Payvelion.Tests/                   # Projeto de testes unitários
│   ├── Features/
│   │   └── Home/                      # Espelha Features/Home: um teste por camada
│   │       ├── BusinessRules/
│   │       ├── Controllers/
│   │       └── Service/
│   ├── Infrastructure/
│   │   └── Correlation/               # Testes do contexto e do middleware de CorrelationId
│   ├── Setup/                         # Testes da classe Setup (DI e ciclo de vida do Swagger)
│   └── Payvelion.Tests.csproj         # Dependências de teste
├── Properties/
│   └── launchSettings.json            # Perfis de execução local (http / https)
├── appsettings.json                   # Configurações gerais
├── appsettings.Development.json       # Sobrescritas para o ambiente Development
├── Payvelion.csproj                   # Projeto da API e suas dependências
├── Payvelion.http                     # Requisições de exemplo para testar os endpoints
├── Payvelion.sln                      # Solução (API + testes)
├── Program.cs                         # Ponto de entrada: apenas chama o Setup
├── Setup.cs                           # Configuração central: DI, pipeline HTTP e Swagger
└── .gitattributes                     # Força quebras de linha CRLF nos scripts .cmd
```

## ⚙️ Onde ficam as configurações

| O quê | Onde |
|---|---|
| Injeção de dependências | `Setup.cs` → `AddApplicationServices()` (serviços da aplicação), `AddCorrelation()` (contexto do CorrelationId) e `AddFeatures()` (dependências de cada serviço) |
| Pipeline HTTP (CorrelationId, HTTPS, autorização, controllers) | `Setup.cs` → `UseApplicationPipeline()` |
| Logs (níveis e escopos no console) | `appsettings.json` → seção `Logging` |
| Swagger / OpenAPI | `Setup.cs` → ativo apenas em `Development`; header `X-Correlation-ID` documentado em todas as operações pelo `CorrelationIdOperationTransformer` |
| Configurações por ambiente | `appsettings.json` e `appsettings.{Ambiente}.json` |
| Perfis de execução (URLs, ambiente) | `Properties/launchSettings.json` |
| Pacotes NuGet | `Payvelion.csproj` (API) e `Payvelion.Tests/Payvelion.Tests.csproj` (testes) |

## ▶️ Executando localmente

**Pré-requisitos:** .NET SDK 9 e o certificado HTTPS de desenvolvimento confiável:

```bash
dotnet dev-certs https --trust
```

**Executar a API** (ou F5 no Visual Studio):

```bash
dotnet run --launch-profile https
```

| Perfil | Endereços |
|---|---|
| `https` | `https://localhost:7220` e `http://localhost:5033` |
| `http` | `http://localhost:5033` |

Em `Development`, o Swagger abre automaticamente no navegador (`/swagger`). Ao fechar a última aba do Swagger, a API é encerrada após alguns segundos.

**Executar os testes:**

```bash
dotnet test
```

## 🌿 Fluxo de desenvolvimento

| Branch | Finalidade |
|---|---|
| `main` | Versão estável do projeto. |
| `develop` | Integração e validação das implementações. |

Não há commits diretos na `main` nem na `develop`:

1. Toda alteração começa em uma branch criada a partir da `main` atualizada (nunca da `develop`).
2. A branch é nomeada como `<tipo>/<descricao-em-kebab-case>`, em inglês e minúsculas. Tipos: `feat`, `fix`, `refactor`, `config`, `test`, `docs`, `perf`, `infra`, `chore`, `ci`. Exemplos: `feat/payment-idempotency`, `fix/payment-validation`.
3. Os commits seguem o padrão Conventional Commits (`feat(payment): implement idempotency`).
4. Após as validações e os testes, a branch é publicada e uma Pull Request é aberta para a `develop`, com a descrição do template `.github/pull_request_template.md` e as labels aplicáveis.
5. O merge só ocorre após a aprovação do responsável.
6. A promoção da `develop` para a `main` é feita por uma Pull Request específica, com uma versão de release aprovada, mediante autorização.

As regras completas estão em `CLAUDE.md`, na seção "Versionamento e Pull Requests".

## 🚀 CI/CD

### 🎯 Objetivo

Compilar, testar e publicar a API de forma padronizada (CI) e implantar exatamente o artefato gerado no ambiente local (CD), somente para versões de release da `main`.

### 🔄 Fluxo

```
Run workflow (main)
   │
   ▼
🧱 CI · GitHub (Ubuntu)                         🚚 CD · runner local (payvelion-deploy)
   🏷️ valida tag vX.Y.Z ─► 📦 restore ─► 🔨 build    ⬇️ baixa o artefato
   ─► 🧪 testes ─► 📁 publish ─► ⬆️ artefato  ──────►  🚀 substitui C:\PayvelionServer\Deploy
                                                     🔍 valida arquivos ─► 📋 resumo
```

- Workflow: `.github/workflows/ci-cd.yml`, acionado **somente manualmente**.
- O CD só roda se a CI terminar com sucesso, não recompila e não inicia a API.
- Se o commit da `main` não tiver uma tag de release válida, a execução é interrompida.

### ▶️ Executar o workflow

1. Inicie o Self-Hosted Runner (abaixo).
2. No GitHub: **Actions** → **🚀 Payvelion CI/CD** → **Run workflow** → branch `main` → **Run workflow**.
3. Acompanhe o resumo da execução (versão, commit, build, testes, artefato e deploy).

### 🖥️ Self-Hosted Runner

O runner `payvelion-local` fica em `C:\PayvelionServer\Runner\actions-runner` e é controlado manualmente:

```powershell
cd C:\PayvelionServer\Runner\actions-runner
.\run.cmd          # inicia (aguarda jobs enquanto a janela estiver aberta)
                   # Ctrl+C encerra
```

**Pré-requisito:** PowerShell 7 (`pwsh`) instalado e acessível no PATH do usuário que executa o runner (os steps do CD usam `shell: pwsh`). Verifique com `pwsh -v`.

### 📦 Artefatos

- Na execução do workflow, seção **Artifacts**: `payvelion-vX.Y.Z-<commit>` (mantido por 7 dias).
- Após o deploy: `C:\PayvelionServer\Deploy` (o conteúdo anterior é substituído).

### 🚀 Executar a aplicação publicada

A API deve estar parada durante o deploy. Para executá-la:

```powershell
C:\PayvelionServer\Deploy\start.cmd
```

### 🌐 Swagger

Abre automaticamente em <http://localhost:8080/swagger>. Ao fechar a última aba, a API é encerrada.

### 🏷️ Versionamento das releases

[Semantic Versioning](https://semver.org/lang/pt-BR/) com tags Git anotadas `vMAJOR.MINOR.PATCH` (ex.: `v0.1.0`, `v1.2.3`):

| Parte | Quando incrementar |
|---|---|
| `MAJOR` | Alterações incompatíveis com versões anteriores |
| `MINOR` | Novas funcionalidades retrocompatíveis |
| `PATCH` | Correções e melhorias retrocompatíveis |

A versão é aprovada na Pull Request de promoção `develop` → `main`, e a tag é criada no commit de merge da `main`. Criar a tag não dispara a pipeline.

### 🔐 Segurança

- Sem gatilhos automáticos: o runner local só recebe jobs executados manualmente a partir da `main` versionada.
- O job de CD não faz checkout do código e usa permissões mínimas (`contents: read`).
- Actions externas fixadas por SHA completo.
- Mantenha o runner desligado quando não estiver em uso. Em repositório público, é recomendado exigir aprovação para workflows de forks (Settings → Actions → General).

## 📝 Decisões arquiteturais (ADRs)

| ADR | Decisão |
|---|---|
| [0001](docs/adr/0001-manual-ci-cd-and-semantic-versioning.md) | CI/CD manual com runner local e versionamento semântico de releases |
| [0002](docs/adr/0002-correlation-id-middleware.md) | CorrelationId por requisição com middleware e contexto Scoped |
