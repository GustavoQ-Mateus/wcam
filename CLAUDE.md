@AGENTS.md

# WCam, o que é próprio do projeto e do Claude Code

A linha `@AGENTS.md` acima importa as regras gerais para toda sessão do Claude Code, seja a orquestradora ou a implementadora. O `AGENTS.md` fica separado porque é o padrão aberto que outras ferramentas e pessoas também leem. Aqui fica só o que é próprio do WCam e do Claude Code.

## Critérios de aceitação do produto
Detalhados em `docs/planejamento.md` e dominantes sobre qualquer spec:
- CA-1: a câmera é reconhecida por Meet, Teams, Zoom, Discord, OBS e sites com `getUserMedia`.
- CA-2: sem perda de qualidade entre o celular e a câmera virtual: mesma resolução e fps da captura (1080p30), sem redimensionar nem converter cor, SSIM de pelo menos 0,98.
- CA-3: pareamento por QR mostrado no PC e lido pelo celular; console (`/`) e celular (`/cam`) são interfaces totalmente diferentes, nenhuma é versão responsiva da outra.
- CA-4: segurança mínima das portas abertas: console só em localhost, porta da LAN só com o agente ativo, firewall restrito à rede privada local. Autorização só pelo QR: token de uso único no fragmento da URL, guardado como hash, válido só na janela do QR e só para IP da mesma sub-rede, com limite de tentativas. Nada no celular é instalado e nenhum aparelho fica lembrado.

## Repositório
Monorepo único, conta `GustavoQ-Mateus` no GitHub.

| Pasta | Stack | Papel |
|---|---|---|
| `agent` | Python 3.13, uv, FastAPI + uvicorn, aiortc, PyAV, pyvirtualcam, SQLite, PyInstaller, pytest | Servidor local: HTTPS na LAN, pareamento, WebRTC, câmera virtual, API e eventos |
| `web` | React + Vite + TypeScript + SCSS, Vitest, Playwright | Duas superfícies: `/cam` (celular, captura) e `/` (console no PC) |
| `docs` | Markdown | Planejamento, specs, ADRs |
| `vcam` | C# com .NET 10 Native AOT, CsWin32, xUnit | Câmera virtual nativa do Windows (media source Media Foundation) |
| `app` | C# com .NET 10 Native AOT, Avalonia UI, CsWin32, xUnit | App Windows: janela principal, bandeja, atalho na tela, ciclo de vida do agente (spec v1.0.0, ADR 0025) |
| `installer` | Inno Setup | Instalador Windows e regra de firewall |
| raiz | Docker Compose | Ambiente de desenvolvimento e CI |

## Papéis das sessões
- A sessão aberta na raiz, no checkout principal, é o **orquestrador**: define escopo e contrato, escreve planejamento, specs, ADRs e handoffs na worktree dela, revisa diffs contra a spec, contra o `AGENTS.md` e contra este arquivo, e roda a revisão antes do PR. Não implementa código.
- As sessões **implementadoras** são abertas pelo usuário, cada uma dentro da própria worktree e no seu escopo, e só mexem nele. O orquestrador envia o trabalho por `docs/handoff-*.md`, com a branch e a pasta, e recebe o fechamento por `docs/relatorio-*.md`.
- Mudança que atravessa escopos (contrato, chave de idioma compartilhada, porta, variável de ambiente) é decidida pelo orquestrador e registrada na spec e no handoff antes do código.
- O contrato entre `web` e `agent` (rotas HTTP, mensagens do DataChannel, eventos SSE) vive em `docs/contrato.md`.

## Regras próprias do WCam
- Texto de interface: para o usuário existem "o WCam no computador" e "o celular"; nunca "agente", "servidor", "sessão", "token", "pareamento", "requisição", "interface" ou nomes de protocolo. Métricas técnicas (fps, bitrate, codec, CPU) só numa área de detalhes, nunca na mensagem principal. Glossário em `docs/planejamento.md` §5.7.
- Textos em `locales/en.json` e `locales/pt-BR.json`, usados pelo web e pela bandeja. Chave nova entra nos dois arquivos no mesmo commit.
- Python: pacotes por domínio em `agent/src/wcam/<dominio>` (`pairing`, `media`, `virtualcam`, `persistence`, `api`, `network`). Domínio não importa FastAPI nem aiortc. Integração com hardware ou SO atrás de `Protocol` (`VirtualCameraSink`, por exemplo). Nada de `create_task` solto.
- C#: Native AOT sem avisos: nada de reflection, COM só por `[GeneratedComInterface]`/`[GeneratedComClass]`, P/Invoke e interfaces Win32 só pelo CsWin32. Código que roda no processo do Frame Server nunca deixa exceção escapar de um método COM: converte em `HRESULT`.
- TypeScript: APIs de navegador (getUserMedia, RTCPeerConnection, Wake Lock) encapsuladas em hooks ou módulos em `media/`, nunca chamadas direto no componente. Arquivos como `pairing-qr.tsx`.
- Testes no formato cenário e resultado, como `test_expired_pairing_token_is_rejected`.

## Front
- Regras anti AI slop do `AGENTS.md`, mais: sem sombra e borda arredondada em tudo.
- Duas superfícies com papéis diferentes: `/cam` é um visor de câmera em tela cheia, operado com uma mão; `/` é o console do PC (QR, estado da conexão, prévia, métricas, controles). Sem login, cadastro ou landing page dentro do app.
- Tempo real do console por SSE; controles do celular pelo DataChannel do WebRTC.
- Controles nos dois lados: pausar, desconectar e trocar câmera existem na bandeja, no console e no celular, e qualquer mudança aparece nos três em menos de 300 ms (tabela em `docs/planejamento.md` §5.4).
- Tokens de cor de `docs/planejamento.md` §5.6, estilo `true-black-flat`: elevação só por luminosidade, cor só em dado e estado, tally "ao vivo" em `--data`. Cor nunca é o único sinal de estado.

## Verificação antes de abrir PR
Além do `AGENTS.md` §15: o fluxo real é `uv run wcam`, escanear o QR com o celular, ver a imagem no console e conferir a câmera virtual nos apps do CA-1 que a spec tocar.

## Git flow do WCam
- Vale o fluxo do `AGENTS.md` §12, sem branch de integração. Cada sessão implementadora trabalha em `feature/<nome-curto>-<sessão>`, como `-agent` ou `-web`, criada a partir de `origin/main` em `.worktrees/<nome-curto>-<sessão>`, com PR direto para a `main`.
- O que é compartilhado, como handoffs, `docs/contrato.md` e `locales/`, entra na `main` pelo PR de documentação do orquestrador, antes do código.
- `.worktrees/` fica fora do git, do contexto Docker e da busca do editor.
- Antes do PR para a `main`, `version` em `agent/pyproject.toml` e em `web/package.json` fica igual à versão da spec, mesmo que um dos lados não tenha outro trabalho nela.

## Ambiente
- Produto: app Windows nativo em C# com Avalonia (janela principal, bandeja e atalho na tela; ADR 0022 e 0025), com o agente Python como processo filho, porque a câmera virtual depende do SO. No celular, só o navegador. Linux (v4l2loopback) e macOS ficam para depois.
- Desenvolvimento e CI: `docker compose up` sobe agente headless com câmera falsa, web e Playwright. A câmera virtual real só é testada fora do Docker, no Windows.
- Portas: console `127.0.0.1:8080` (HTTP, só local), celular `0.0.0.0:8443` (HTTPS na LAN), Vite em dev `5173`.
- O certificado TLS autoassinado e o banco SQLite ficam no diretório de dados do usuário (`%LOCALAPPDATA%\wcam`), nunca no repositório.

## Específico do Claude Code
- Mudança que atravessa mais de um módulo, contexto ou repositório começa em modo de planejamento, e o plano é aprovado antes de editar.
- Revisão antes do PR com `/code-review` sobre o diff da branch, comparando com a spec e com o `AGENTS.md`.
- Documentação de biblioteca consultada pelo Context7 na versão em uso, antes de escrever código que dependa dela.

## Skills de design
Trabalho de interface usa as skills instaladas, nesta ordem, e a spec do front registra qual skill guiou cada decisão.

| Momento | Skill | Para quê |
|---|---|---|
| Direção visual | `taste-skill` | Direção de arte, composição, tipografia e paleta a partir de referências reais, sem cara de template |
| Desenho e revisão da tela | `impeccable:impeccable` | `shape` para desenhar, `critique` e `audit` para revisar hierarquia, acessibilidade e estados, `polish` para fechar |
| Acabamento | `emil-design-eng` | Detalhes de componente, microinteração e o polimento que faz a interface parecer bem feita |
| Dados extremos | `break-ui` | Testa a tela com nome longo, lista vazia, número enorme e texto em outra língua |
| Celular | `mobile-native` | Ajustes para a web parecer app no celular, como área segura, toque e teclado (o `/cam`) |
| Movimento | `animate`, `review-animations`, `improve-animations` e `animation-performance` | Animação com propósito, revisão do movimento existente e desempenho sem perder quadro |

## Hooks
Configurados em `.claude/settings.json`, com os scripts em `.claude/hooks/`. Eles garantem as regras mecânicas, para não depender da memória do agente. Precisam de Python 3.11 ou mais novo no PATH.

| Evento | Script | O que faz |
|---|---|---|
| `PreToolUse` em `Bash` e `PowerShell` | `guard_bash.py` | Bloqueia commit e push na `main`, troca e criação de branch no checkout principal, worktree criada fora de `.worktrees/` ou com `--force`, commit e push com `--no-verify`, troca do `core.hooksPath`, commit, PR e release com `Co-Authored-By` ou linha de IA, force push, `git add`, leitura e cópia de arquivo sensível, como `.env`, chave, certificado, `~/.aws`, tfstate, tfvars e tfplan, comandos que mostram, criam ou gravam credencial, como `aws configure get`, `export-credentials`, `create-access-key`, `terraform state pull` e `env`, e credencial escrita no comando |
| `PreToolUse` em `Edit` e `Write` | `guard_write.py` | Bloqueia escrita em arquivo sensível, conteúdo com chave da AWS, de provedor de LLM, token do GitHub ou chave privada, e conteúdo com travessão |
| `PostToolUse` em `Edit` e `Write` | `format_file.py` | Roda o formatador do arquivo alterado, como `ruff format`, `dotnet format whitespace` ou o `prettier` do projeto. Ferramenta ausente é ignorada |
| `Stop` | `quick_check.py` | Roda lint e testes de unidade dos projetos .NET, Python e Node com arquivo alterado, e devolve a falha ao agente, no máximo três vezes seguidas por sessão. `QUICK_CHECK=0` desliga |
| `SessionStart` | `active_spec.py` | Mostra a branch de cada repositório, a última spec e o status dela, se a sessão está no checkout principal ou numa worktree, as outras worktrees ativas, worktree fora de `.worktrees/` e se a conta ativa do `gh` é a errada |

Os testes de integração e ponta a ponta ficam fora do `Stop` e rodam no CI. Em .NET eles levam o trait `Category` com `Integration` ou `E2E`, e em Python os marcadores `integration` ou `e2e`.

Os scripts leem o JSON do evento pela entrada padrão e saem com código 2 para bloquear, explicando o motivo na saída de erro.

Os hooks do agente valem só para o Claude Code. Para o Codex, para outras ferramentas e para commit feito à mão, a barreira são os hooks de git em `.githooks/`, ligados por `git config core.hooksPath .githooks`. O `pre-commit` recusa commit na `main`, arquivo sensível, arquivo acima de 10 MB e credencial. O `commit-msg` recusa crédito a ferramenta de IA. O `pre-push` recusa push na `main` e credencial. O uso de worktree não tem como ser barrado por hook de git, então nessas ferramentas ele depende do handoff, que traz a pasta e o comando de conferência.
