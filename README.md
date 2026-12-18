# Payvelion

API REST em ASP.NET Core (.NET 9). No momento, expõe um único serviço de exemplo (`Home`), que serve de referência para os próximos serviços.

## Arquitetura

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

## Tecnologias

| Uso | Tecnologia |
|---|---|
| Plataforma | .NET 9 / ASP.NET Core (Controllers) |
| Documentação da API | `Microsoft.AspNetCore.OpenApi` (documento OpenAPI) + `Swashbuckle.AspNetCore.SwaggerUI` (interface Swagger) |
| Testes | xUnit, NSubstitute, coverlet |

## Estrutura do repositório

```
Payvelion/
├── Features/                          # Um diretório por serviço (vertical slices)
│   └── Home/
│       ├── BusinessRules/             # Regras de negócio (interface + implementação)
│       ├── Contracts/
│       │   ├── Requests/              # Modelos de entrada (vazio por enquanto)
│       │   └── Responses/             # Modelos de saída
│       ├── Controllers/               # Endpoints HTTP
│       └── Service/                   # Orquestração (interface + implementação)
├── Payvelion.Tests/                   # Projeto de testes unitários
│   ├── Features/
│   │   └── Home/                      # Espelha Features/Home: um teste por camada
│   │       ├── BusinessRules/
│   │       ├── Controllers/
│   │       └── Service/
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
└── Setup.cs                           # Configuração central: DI, pipeline HTTP e Swagger
```

## Onde ficam as configurações

| O quê | Onde |
|---|---|
| Injeção de dependências | `Setup.cs` → `AddApplicationServices()` (serviços da aplicação) e `AddFeatures()` (dependências de cada serviço) |
| Pipeline HTTP (HTTPS, autorização, controllers) | `Setup.cs` → `UseApplicationPipeline()` |
| Swagger / OpenAPI | `Setup.cs` → ativo apenas em `Development` |
| Configurações por ambiente | `appsettings.json` e `appsettings.{Ambiente}.json` |
| Perfis de execução (URLs, ambiente) | `Properties/launchSettings.json` |
| Pacotes NuGet | `Payvelion.csproj` (API) e `Payvelion.Tests/Payvelion.Tests.csproj` (testes) |

## Executando localmente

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

## Decisões arquiteturais (ADRs)

Ainda não há ADRs registradas. Quando houver, ficarão em `docs/adr/`.
