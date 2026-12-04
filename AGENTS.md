# WCam, regras de desenvolvimento

O WCam transforma a câmera do celular em webcam do PC sem fio, para quem precisa de câmera em Meet, Teams, Zoom e qualquer app: o PC roda um agente local, o celular abre uma página pelo QR code na mesma rede Wi-Fi e envia vídeo por WebRTC, e o agente publica os quadros numa câmera virtual do Windows. Projeto open source de portfólio, licença MIT.

Este arquivo vale para qualquer agente de IA e para qualquer pessoa que contribua. Ele é a base comum dos projetos do autor, preenchida com os dados do WCam. O que é próprio do WCam e do Claude Code fica no `CLAUDE.md`.

Fontes da verdade, nesta ordem:
1. Critérios de aceite da spec aprovada em `docs/specs/` e os critérios do produto (CA-1 a CA-4) em `docs/planejamento.md` §1.
2. ADRs aceitas em `docs/adr/`.
3. Contrato em `docs/contrato.md`.
4. Este arquivo.
5. O estilo já presente no código.

## 1. Como a IA trabalha aqui
- O autor é o desenvolvedor do projeto. A IA propõe, executa e revisa, mas quem decide escopo, arquitetura e trade-offs é o autor. Decisão relevante vira ADR aprovada por ele antes do código.
- Leia a spec ativa, as ADRs e o contrato antes de mexer em qualquer coisa. Sem spec aprovada, não há código.
- Pedido ambíguo, ou que contradiz a spec, o código ou uma ADR, para e pergunta. Nunca escolha sozinho e siga.
- Mudança não trivial começa com um plano curto: arquivos afetados, abordagem e como vai ser verificada.
- Faça só o que a spec pede. Nada de refatoração oportunista, generalização para o futuro, camada extra, configuração que ninguém pediu nem dependência nova sem justificativa na spec.
- Mudanças pequenas e revisáveis, uma unidade lógica por commit.
- Não invente API, flag, pacote ou comportamento de biblioteca. Confirme na documentação da versão em uso.
- Nunca declare pronto o que não foi verificado. Mostre a evidência, como a saída dos testes, o comando rodado ou o print da tela. O que não deu para verificar é dito explicitamente.
- Interface só é dada como pronta depois de vista no navegador, e no celular real quando for o `/cam`. No WCam há um tema só, o escuro (`docs/planejamento.md` §5.6).
- Não leia, não imprima e não copie segredos, `.env`, chaves, certificados ou tokens.
- Não altere contrato, schema, pipeline de CI nem este arquivo sem pedido explícito. O README e a vitrine só mudam no fechamento de spec, conforme a seção 2, ou com pedido explícito. Encontrou algo desatualizado, avise. No WCam, o orquestrador altera o contrato junto com a spec aprovada, antes do código.
- Em projeto com mais de um serviço, a sessão na raiz é a orquestradora. Ela escreve specs, handoffs em `docs/handoff-*.md` e revisa diffs, sem implementar. Cada sessão implementadora mexe só no seu escopo e fecha o trabalho em `docs/relatorio-*.md`.

## 2. Spec-Driven Development
Estrutura de `docs/` no WCam:

| Caminho | Conteúdo |
|---|---|
| `docs/planejamento.md` | Problema, escopo, critérios do produto, arquitetura, segurança (CA-4), interface, glossário (§5.7) e roteiro de versões (§6) |
| `docs/adr/` | `NNNN-titulo.md`, com contexto, decisão, alternativas descartadas e consequências |
| `docs/specs/` | `spec-vX.Y.Z.md`, uma por versão |
| `docs/contrato.md` | Contrato entre `web`, `agent` e `app`: rotas HTTP, eventos SSE, mensagens do DataChannel, variáveis de ambiente |
| `docs/backlog.md` | Ideias ainda não validadas, com os princípios e a validação de cada uma |
| `docs/handoff-*.md`, `docs/relatorio-*.md`, `docs/design-*.md` | Envio de trabalho às sessões, fechamento de cada sessão e decisões de design por versão |
| `docs/vitrine.md` | Ficha de divulgação do projeto, atualizada a cada spec entregue, base dos posts e do currículo |
| `docs/midia/` | Prints, GIFs e vídeos curtos usados no README e nos posts |

Regras:
- Fluxo da spec: `Status: Draft`, o autor aprova e passa para `Aprovada`, vem o código, e ela fecha como `Entregue` com changelog e o resultado da verificação de cada critério.
- SemVer: MAJOR quebra contrato ou arquitetura, MINOR adiciona escopo compatível, PATCH corrige detalhe. Cada versão é um arquivo novo. Spec entregue nunca é reescrita.
- Critérios de aceite são dominantes. Código que diverge da spec é corrigido, ou a spec ganha versão nova antes. Nunca o contrário em silêncio.
- Toda spec traz, na medida do que ela toca: critérios de aceite testáveis, impacto em contrato e schema, impacto em segurança e como verificar.
- Contrato primeiro. Mudou rota, evento ou mensagem, muda o `docs/contrato.md` na mesma spec, antes do código.
- ADR aceita trava a decisão. Mudar exige ADR nova que substitua a anterior.
- Toda spec marca, no cabeçalho, a classificação de divulgação: `Post` quando entrega algo visível, `Agrupa` quando vira post junto com a próxima e `Interno` quando não vira post.
- Spec só fecha como `Entregue` com a documentação pública em dia:
  - `README.md` em inglês e `README.pt-BR.md` em português, com a mesma estrutura, atualizados com o que a spec mudou.
  - `docs/vitrine.md` atualizado.
  - Mídias novas salvas em `docs/midia/`, nunca soltas na raiz.
- README e vitrine só afirmam o que existe no código. Número só entra se foi medido em teste, benchmark ou documento do repositório.

## 3. Arquitetura
- O estilo do WCam é um monorepo (ADR 0001) com um agente local modular por domínio (ADR 0002), um front React com duas superfícies (ADR 0007), a câmera nativa em C# (ADR 0011) e o app Windows em C#.
- Regra de dependência: o domínio não conhece framework, banco, rede nem sistema operacional. Quem conhece tecnologia é a borda, por meio de portas e adaptadores. No agente, integração com hardware ou SO fica atrás de `Protocol`, com implementação falsa para teste.
- DDD tático só onde há regra de negócio de verdade. Módulo que é só cadastro fica simples, sem cerimônia.
- CQRS, Event Sourcing, Saga e mensageria entram quando o problema pede e uma ADR justifica. Padrão sem necessidade é o canhão para matar formiga. No WCam, app local de um usuário, nenhum deles se aplica hoje.
- A linguagem do domínio e os termos de interface estão em `docs/planejamento.md` §5.7. Nomes vêm do glossário.
- Estrutura de pastas por funcionalidade ou domínio, não por tipo técnico.
- As regras de dependência devem ser verificadas por teste de arquitetura no CI. No WCam isso ainda não existe (backlog, E2).

## 4. Código
- KISS e YAGNI acima de tudo. Resolva o problema atual, nunca o hipotético.
- Clean Code e SOLID na medida da necessidade.
- Sem comentários e sem docstrings. Nomes claros explicam o código, e trecho que pediria comentário vira função com nome. Exceções: comentário curto para algo genuinamente não óbvio, e anotações que geram documentação de API (`summary` e `description` das rotas FastAPI).
- Código, nomes, testes e mensagens de log em inglês. Texto de interface em português do Brasil e inglês, sempre por arquivo de tradução (`locales/`), nunca escrito no código.
- Retorno antecipado em vez de `if` aninhado, no máximo dois níveis.
- Funções curtas com uma responsabilidade.
- Sem número mágico. Limite de regra vem de constante com nome ou de configuração.
- Nomes descritivos, sem abreviação.
- Ordem dos membros: constantes, campos, construtor, propriedades, métodos públicos, métodos privados.
- Linha até cerca de 120 colunas. Passou disso, um argumento por linha.
- Sem linha em branco entre declarações do mesmo tipo em sequência. Linha em branco só separa blocos diferentes.
- Não alinhe colunas com espaços extras. Um espaço só entre os elementos, exceto o que o formatador alinha sozinho.
- Nunca use travessão em nada gerado, seja código, documento, commit ou texto de interface.
- Siga o estilo já presente no módulo. Não reformate código existente sem pedido.
- Erro é tratado onde há o que fazer com ele. Nunca engolir exceção nem fazer `catch` genérico sem relançar ou registrar.

## 5. Back-end e APIs
- REST com recursos no plural, verbos HTTP corretos e status codes corretos.
- Erros no formato Problem Details da RFC 9457, com um `code` estável. O cliente decide pelo `code`, nunca pela mensagem. No WCam, o formato atual é `{"error":{"code","message"}}` até a spec MAJOR que migra para a RFC 9457 (backlog); até lá, rota nova segue o formato atual.
- Validação de entrada na borda, com schema. O domínio recebe dado já válido e continua garantindo as próprias invariantes.
- Operação que cria recurso ou dispara efeito externo aceita `Idempotency-Key`.
- Listagem paginada por cursor, com limite máximo.
- Versão da API na rota. Mudança incompatível é MAJOR na spec. No WCam, a API é local (console em `127.0.0.1` e celular na LAN) e versionada pelo contrato, sem versão na rota.
- Toda chamada externa tem timeout. Retentativa só em operação idempotente, com backoff exponencial e jitter.
- Configuração por variável de ambiente, validada na subida. A aplicação não sobe com configuração inválida.
- Assíncrono de ponta a ponta no caminho de I/O. Tarefa em segundo plano tem dono e cancelamento explícito.
- No WCam não há fila, banco externo nem serviço de terceiros: outbox, fila de mensagens mortas e circuit breaker não se aplicam hoje.

## 6. Banco de dados
- Schema muda só por migration nova e versionada. Migration aplicada nunca é editada. No WCam, o banco é SQLite local (ADR 0006) e as migrations ficam em `agent/src/wcam/persistence/migrations/`.
- Tabelas e colunas em `snake_case`, tabelas no plural.
- Integridade no banco: chave primária, chave estrangeira, `not null`, `unique` e `check` onde a regra existe.
- Índice só com consulta que justifique.
- Consultas sempre parametrizadas, sem `select *`, uma coluna por linha.
- SQL com palavras-chave em minúsculo e scripts idempotentes.
- Transações curtas. Nada de chamada de rede dentro de transação.
- Data e hora em UTC com fuso.

## 7. Segurança
- Seguro por padrão. Recurso de demonstração ou de desenvolvimento fica atrás de flag desligada (no WCam, `WCAM_DEV_TOOLS`).
- Autorização checada no servidor em cada operação, negando por padrão. Esconder botão na tela não é autorização.
- No WCam não há conta, senha nem login: a autorização é só pelo QR, com token de uso único guardado como hash, válido na janela do QR e só para a mesma sub-rede, com limite de tentativas (CA-4). O console só responde em `127.0.0.1`, e a porta da LAN só existe com o agente ativo e o firewall restrito à rede privada.
- Headers de segurança e rate limiting nas rotas expostas.
- Segredos nunca no repositório, em log, em mensagem de erro ou em imagem Docker. Certificado e banco ficam em `%LOCALAPPDATA%\wcam`. Configuração de dev só em `.env.example`.
- Upload com tipo e tamanho validados.
- Log sem segredo e sem dado pessoal. O WCam não coleta dado pessoal: vídeo e imagem ficam no PC.
- Mudou a superfície de ataque, atualiza a análise de segurança na mesma spec.
- Dependências com versão fixada e lockfile commitado, atualizadas pelo Renovate.

## 8. Testes
- Mudança de comportamento vem com teste. Bug corrigido vem com o teste que o reproduz.
- Pirâmide: muitos testes de unidade no domínio, integração com as peças reais (WebRTC real, câmera falsa, SQLite), poucos testes ponta a ponta no fluxo crítico (Playwright com a câmera falsa do Chromium, pelo Docker Compose).
- Nome do teste no formato cenário e resultado, um comportamento por teste, com preparação, ação e verificação separadas por linha em branco.
- Não use mock no que não é seu. Integração com hardware ou SO é testada pela porta, com um falso controlado.
- Teste instável é bug. Corrige ou remove, nunca ignora.
- Cobertura é sinal, não meta.
- Dados de teste sintéticos, gerados no próprio teste. Nunca dado real de pessoa.

## 9. Observabilidade e operação
- Logs com nível correto e sem ruído.
- Health check em `GET /api/health`.
- Desligamento gracioso, terminando o trabalho em andamento.
- No WCam, as métricas de tempo real ficam no console do desenvolvedor (`/dev`); OpenTelemetry está planejado na spec v1.5.0.

## 10. Front-end
- Componente funcional, um por arquivo, TypeScript estrito, sem `any`.
- Dados e chamadas de API em hooks ou módulos de dados, fora do JSX.
- Todo estado de tela tratado: carregando, vazio, erro e sucesso.
- Acessibilidade WCAG 2.2 AA: navegação por teclado, foco visível, contraste e rótulos. Cor nunca é o único sinal de estado.
- Tokens de design em variáveis CSS. Nada de cor ou espaçamento solto.
- Texto de interface fala a língua de quem usa, não a da arquitetura.
- Sem cara de gerado por IA: sem gradiente roxo, glassmorphism decorativo, grade de cards genérica, emoji como ícone ou texto de marketing vazio. Cada elemento visual tem função.

## 11. Docker
- O WCam não usa nuvem: é um app local. Não há Terraform nem recurso em nuvem.
- Desenvolvimento e CI sobem com um comando, por Docker Compose.
- Imagens Docker multi-stage, usuário não root e imagem base com versão fixada.

## 12. Git e entrega
O mesmo rigor vale para projeto público e privado.

- `main` é a linha estável e protegida. Cada spec tem sua branch `feature/<nome-curto>` criada a partir de `origin/main`, com PR para `main`. Correção urgente usa `fix/<nome-curto>`. Nunca commit direto na `main` e nunca force push.
- Todo trabalho entra por PR, mesmo com uma pessoa só no projeto. O PR é o registro do que mudou, por que mudou e como foi verificado.
- Merge só por squash, com o título do PR em Conventional Commits. A branch é apagada depois do merge.
- CI obrigatório no PR: build, lint, formatação, testes, CodeQL, gitleaks e Trivy. Falhou um, não faz merge.
- Proteção da `main` configurada com `scripts/configurar-repo.sh <dono>/<repositorio>`, que exige PR, checks verdes, conversas resolvidas e histórico linear, e proíbe force push e apagar a branch.
- O corpo do PR segue `.github/pull_request_template.md`, com a spec, a descrição, o que foi feito e a verificação de cada critério de aceite.
- Dependências atualizadas pelo Renovate, com `renovate.json` na raiz. Atualização menor vem agrupada toda segunda, major vem em PR próprio e alerta de vulnerabilidade vem na hora. PR do Renovate passa pelo mesmo CI e é revisado como qualquer outro.
- Spec entregue gera tag `vX.Y.Z` no merge, changelog e release no GitHub.
- Conta do GitHub: `GustavoQ-Mateus`. Confira com `gh auth status` antes de push ou PR, porque a máquina tem uma segunda conta logada.

## 13. Commits
- Conventional Commits em uma linha: `tipo(escopo): descrição`.
- Tipos: feat, fix, refactor, test, docs, chore, build, ci, perf.
- Escopos: `agent`, `web`, `vcam`, `app`, `installer`, `docs`, `ci`.
- Descrição no imperativo, minúscula e sem ponto final.
- Um commit por unidade lógica de mudança.
- Nunca incluir `Co-Authored-By` de IA, a linha "Generated with" nem qualquer referência a Claude, Anthropic, Codex ou OpenAI, seja em commit, PR, código ou documento.

## 14. Regras por linguagem

C# (`vcam` e `app`)
- `PascalCase` para tipos, métodos, propriedades e constantes, `camelCase` para locais e parâmetros, `_camelCase` para campos privados, prefixo `I` em interface e sufixo `Async` em método assíncrono.
- `Nullable` habilitado e build sem avisos.
- `var` só quando o tipo é óbvio. Corpo `=>` só em membro de uma linha. Sem `#region`. DTO como `record` imutável.
- Assíncrono até o fim, sem `.Result` nem `.Wait()`, com `CancellationToken` em todo I/O.
- `dotnet format` limpo.

Python (`agent`)
- `ruff check` e `ruff format` limpos, `pyright` em modo strict, type hints em toda assinatura.
- `snake_case` para funções, variáveis e módulos, `PascalCase` para classes, `UPPER_SNAKE_CASE` para constantes.
- DTO como `dataclass(frozen=True, slots=True)` ou modelo Pydantic na borda.
- Dependências com `uv` e lockfile. Trabalho pesado de CPU fora do event loop.

TypeScript (`web`)
- `strict` ligado e ESLint limpo.
- Arquivos em `kebab-case`, componentes e tipos em `PascalCase`, hooks `useAlgo`, constantes de módulo em `UPPER_SNAKE_CASE`.
- Funções puras de dados testadas com Vitest.

## 15. Verificação
Antes de commitar, a partir de cada pasta:
- `agent`: `uv run ruff check`, `uv run ruff format --check`, `uv run pyright` e `uv run pytest`.
- `web`: `npm run build` (inclui `tsc -b`) sem avisos, `npm run lint` e `npm test`.
- `vcam`: `dotnet build` sem avisos, `dotnet test` e `dotnet publish -r win-x64 -c Release` sem avisos de trimming ou AOT.
- `app`: os mesmos três comandos do `vcam`.

Antes de abrir PR, no estado final da branch, depois de `git merge origin/main`:
- A verificação completa acima.
- Os testes ponta a ponta: `npm run test:e2e`.
- O fluxo real descrito na spec, com o resultado de cada critério de aceite registrado no changelog da spec. Falhou um critério, não abre PR.

## 16. Comunicação
- Responder sempre em português do Brasil.
