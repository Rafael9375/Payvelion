# 0001 — CI/CD manual com runner local e versionamento semântico de releases

- **Data:** 2026-12-19
- **Status:** Aceita

## Contexto e problema

O Payvelion não possuía pipeline de integração ou entrega contínua nem um padrão de versionamento de releases. Os builds, testes e publicações eram feitos apenas manualmente na máquina do desenvolvedor, sem rastreabilidade entre o código da `main` e o que era executado no ambiente local.

O projeto tem finalidade didática, o repositório é público e o ambiente de destino é o próprio computador do desenvolvedor (Windows, .NET 9), onde há um Self-Hosted Runner do GitHub Actions iniciado e encerrado manualmente.

## Estrutura anterior

- Nenhum workflow em `.github/workflows/`.
- Nenhuma tag de versão no repositório; a promoção da `develop` para a `main` ocorria por Pull Request, sem versão associada.
- Execução da API apenas via `dotnet run` / Visual Studio.

## Decisão e descrição da alteração

1. **Pipeline única e manual** (`.github/workflows/ci-cd.yml`), acionada exclusivamente por `workflow_dispatch`, com dois jobs:
   - **CI**, em runner hospedado pelo GitHub (Ubuntu): valida a release, restaura, compila em Release, executa os testes, publica a API (framework-dependent, sem apphost) e envia o resultado como artefato `payvelion-vX.Y.Z-<sha>`.
   - **CD**, no Self-Hosted Runner com a label `payvelion-deploy`, somente após o sucesso da CI: baixa o artefato, substitui o conteúdo de `C:\PayvelionServer\Deploy` e valida os arquivos essenciais. Não recompila e não inicia a aplicação.
2. **Restrição de origem:** a pipeline só prossegue a partir da `main` e quando o commit possui uma tag anotada `vMAJOR.MINOR.PATCH`.
3. **Semantic Versioning** por tags Git anotadas, criadas no commit de merge da `main` após a autorização da versão pelo desenvolvedor. A primeira release é `v0.1.0`.
4. **Execução manual** da versão implantada por `start.cmd` (versionado em `deploy/` e incluído no artefato), em `http://localhost:8080` e ambiente `Development`.

## Motivação técnica

- Ensinar CI/CD com um fluxo simples, legível e controlado pelo desenvolvedor.
- Garantir que o que é implantado é exatamente o que foi compilado e testado (artefato único) e que cada deploy é rastreável a uma versão e a um commit.
- Reduzir a exposição do runner local: sem gatilhos automáticos, nenhum evento externo dispara execuções nele por meio deste workflow.

## Alternativas consideradas

- **Gatilhos automáticos (push na `main` ou criação de tag):** descartados; disparariam o runner local sem intervenção do desenvolvedor, que nem sempre está com ele ativo.
- **CD em runner hospedado / nuvem:** fora do escopo; o objetivo é implantar no ambiente local.
- **Compilar no runner local:** descartado; duplicaria o build e quebraria a garantia de implantar o artefato testado.
- **Versão definida no `.csproj`:** descartada; exigiria commits de versão e poderia divergir da tag. A versão é injetada no build a partir da tag.
- **Criar uma GitHub Release por versão:** adiado; a tag anotada é suficiente neste momento.

## Consequências

**Benefícios**

- Deploys reproduzíveis, versionados e rastreáveis (versão, commit e artefato no resumo da execução).
- Separação clara entre integração (GitHub) e entrega (máquina local).

**Riscos e impactos**

- Toda promoção da `develop` para a `main` passa a exigir uma versão aprovada e a criação da tag antes da execução da pipeline.
- O deploy depende de o runner local estar registrado e em execução.
- Repositório público com runner local: uma Pull Request de fork pode conter um workflow próprio que solicite o runner `payvelion-deploy`. A mitigação recomendada é exigir aprovação para workflows de forks nas configurações de Actions do repositório.
- O deploy remove o conteúdo anterior de `C:\PayvelionServer\Deploy`; se a API estiver em execução, o deploy falha por arquivos em uso e a versão anterior pode ficar parcialmente removida. Não há rollback automático.
