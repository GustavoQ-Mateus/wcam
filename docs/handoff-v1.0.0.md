# Handoff v1.0.0, sessões app, agent e web

De: orquestrador
Spec: `docs/specs/spec-v1.0.0.md` (Aprovada em 2026-11-23, com o atalho na tela da §1.1)
ADR: `docs/adr/0022-app-windows-em-csharp.md` (app em C#, agente Python como processo filho)
Contrato: sem mudança prevista (§7 da spec). Precisou de rota ou variável nova, me peça antes do código.
CLAUDE.md: nova pasta `app` e a verificação dela.

| Sessão | Worktree | Branch |
|---|---|---|
| app (C#, inclui o instalador) | `.worktrees/app-windows` | `feature/windows-app-app` |
| agent | `.worktrees/agent-windows` | `feature/windows-app-agent` |
| web | `.worktrees/web-windows` | `feature/windows-app-web` |

Todas a partir de `origin/feature/windows-app`. Antes de começar e antes do relatório, `git merge origin/feature/windows-app`. O WCam do usuário roda pelo terminal `wcam1.0.0`; nada nas portas 8080 e 8443 nem na câmera do usuário sem combinar comigo.

## Textos

Na integração: `tray.start_with_windows`, `tray.agent_restarting`, `tray.agent_stopped`, `tray.show_overlay`, `overlay.*` (ícone, painel, prévia flutuante, ajuda do Ctrl, atalho de teclado, esconder). O título da janela usa `app.name`; os controles do painel reusam `controls.*` e `tray.*`. Textos do instalador: a sessão app propõe como o Inno Setup lê os textos (de `locales/` ou gerados a partir dele) e me pede as chaves.

## Ordem

1. **Spikes primeiro, números para mim antes do código** (spec §0):
   - app: WinUI com Native AOT, bandeja e janela WebView2 (tamanho, abertura, memória, publish sem avisos); a prévia em qualidade total na janela e a prévia flutuante (caminhos e CPU em 1080p30 e 2160p30, com o Meet aberto); a exclusão de captura de tela no ícone, no painel e na prévia flutuante.
   - agent: PyInstaller em pasta, com o processo filho de decodificação da ADR 0018 funcionando dentro do executável, e o modo filho (sem bandeja, encerra quando o pai morre).
2. Eu escrevo a ADR da prévia com os números e emendo o contrato se precisar.
3. Implementação em paralelo: app (bandeja, janela, atalho na tela, ciclo de vida, prioridade do agente, instalador), agent (modo filho, empacotamento, saída do `pystray`), web (console dentro do app).
4. Medições com o usuário pelo `wcam1.0.0`: reunião de 15 min em 2160p30 com a prioridade do agente; instalação limpa; `nmap`; Meet, Teams, Zoom, Discord, OBS e um site com `getUserMedia`.

## Sessão app

Skills para o atalho na tela e a janela: `impeccable` (`shape` antes, `audit` e `polish` depois), `emil-design-eng`, `animate` e `review-animations`, registradas em `docs/design-v1.0.0.md`. Regras anti slop e tokens de §5.6. Regras de C# do CLAUDE.md, iguais às do `vcam`.

1. Spike (§0) e números.
2. App (§1): uma instância só; agente como processo filho com saúde por `GET /api/health`, nova tentativa com limite, encerramento junto; bandeja com os controles de hoje e "Iniciar com o Windows"; janela WebView2 do console com tamanho e posição lembrados.
3. Atalho na tela (§1.1): ícone preso na borda escolhida (Ctrl para arrastar), painel pelo Ctrl com o mouse e por atalho global, prévia flutuante arrastável e redimensionável, exclusão de captura, estado sem depender só de cor.
4. Prioridade do agente: acima do normal, sem EcoQoS, MMCSS de captura nas threads de decodificação e entrega (o agent expõe o que for preciso); medida em reunião.
5. Instalador (§4) em `installer`: um pedido de administrador, registro da câmera, regra de firewall só 8443, rede privada e sub-rede local, desinstalação completa com a pergunta dos dados. Sem assinatura de código nesta versão.
6. Testes xUnit da spec. `version` 1.0.0.

## Sessão agent

1. Spike (§0) e números.
2. Modo filho (§2): sem bandeja nem navegador, encerra limpo quando o app pede ou o pai morre; `pystray` removido do produto e da dependência se nada mais usar.
3. Empacotamento PyInstaller em pasta com `web/dist`, `locales` e o FFmpeg do PyAV.
4. O que a prioridade do app precisar das threads de decodificação e entrega.
5. Testes da spec. `version` 1.0.0.

## Sessão web

1. Console dentro do app (§3): esconder o que não faz sentido na janela, pelo sinal que o app passa.
2. Prévia em qualidade total, se a ADR pedir algo do web.
3. Vitest e e2e de sempre. `version` 1.0.0.

## Fechamento

Relatórios em `docs/relatorio-v1.0.0-app.md`, `docs/relatorio-v1.0.0-agent.md` e `docs/relatorio-v1.0.0-web.md`, com cada CA tocado, o que foi medido e o que não foi verificado. Verificação completa do CLAUDE.md antes. PR de cada branch de sessão para `feature/windows-app`. O usuário confere o visual; avisem só quando terminar ou quando precisarem dele.

## Adendo de 2026-11-23 (levantamento da sessão web)

- Nada no console precisa ser escondido dentro do app: não há "abrir em nova aba", e o link para o `/dev` fica (é útil e só de leitura). Por isso não há sinal do app para o web nem mudança de contrato; a §3 da spec fica só com a prévia, se a ADR pedir.
- Para a sessão app, na WebView2:
  - liberar a câmera (`PermissionRequested`) só para a origem `http://127.0.0.1:8080`;
  - manter downloads (CSV e PNG) e `<input type=file>` funcionando;
  - `IsZoomControlEnabled = false`, para o zoom da página não disputar com o Ctrl+roda do editor;
  - decidir o menu de contexto padrão, as teclas do navegador (F5, Ctrl+P) e as DevTools: desligados no build de Release.

## Adendo de 2026-12-04 (interface em Avalonia, ADR 0025)

A ADR 0025 substitui a ADR 0024 e a parte de WinUI e WebView2 da ADR 0022. Na sessão app valem agora as regras abaixo, e os itens 2 e 3 da "Sessão app" e o adendo da WebView2 deixam de valer.

- Terminal da sessão app: `app1.0.0`. O WCam do usuário não roda mais pelo `wcam1.0.0`; antes de usar as portas 8080 e 8443 ou a câmera, fale comigo.
- Em `feature/windows-app-app`, a interface em WinUI 3 e a WebView2 saem. Ficam o ciclo de vida do agente (processo filho, Job Object, `--child`, `GET /api/health`), a prioridade e o instalador.
- As páginas React do atalho em `feature/windows-app-web` são descartadas e não entram na integração. A sessão web não tem trabalho nesta versão além do `version` 1.0.0.

Ordem da sessão app, cada etapa entregue ao usuário antes da seguinte:

1. **Identidade visual** em `docs/design-v1.0.0.md`: marca e logo, ícone do app (bandeja, barra de tarefas e instalador), tipografia, grade, componentes e movimento, a partir dos tokens de §5.6. Skill `taste-skill` para a direção e `impeccable` (`shape`) para as telas.
2. **Protótipo Avalonia executável** (12.x, versão confirmada no Context7) que o usuário abre com um comando: janela com barra de título própria, navegação e a tela principal com dados falsos. No spike, confirmar o Native AOT e o publish sem avisos e me mandar os números.
3. **Telas finais** ligadas à API do console (HTTP e SSE em `127.0.0.1:8080`): QR, estado da conexão, prévia pela seção `Local\WCamFrames` (ADR 0023), controles, biblioteca e linha do tempo. Bandeja em Avalonia, com "Iniciar com o Windows".
4. **Atalho na tela**: ícone de câmera pequeno e quadrado que só aparece com o Ctrl pressionado e o mouse perto da borda; painel moderno com animação de entrada e saída e um ícone em cada botão; prévia flutuante; exclusão de captura de tela. Skills `emil-design-eng`, `animate` e `review-animations`.

Textos novos sempre por `locales/` e com as chaves pedidas a mim antes. Contrato sem mudança: se a janela precisar de algo que a API do console não tem, me peça primeiro.

## Adendo de 2026-12-05 (tela principal aprovada)

O usuário reprovou o protótipo e as três direções da etapa 2. Ele aprovou a tela principal desenhada pelo orquestrador no protótipo clicável https://claude.ai/artifact/3HiSTYyucdfzK8kg1qtHHV. Essa tela é a referência da etapa 3. As direções A, B e C de `docs/capturas/v1.0.0-direcoes/` ficam superadas.

Estrutura:
- Barra de título de 48 px com a marca à esquerda, "Ajustes" à direita e os botões da janela. Não há abas. Os vídeos não têm tela própria.
- Faixa de estado no topo, com o indicador, o título do estado e uma frase. O "Desconectar" fica fixo à direita dessa faixa, e nada embaixo o empurra.
- Prévia grande à esquerda, reta e sem cantos arredondados. Sem celular conectado, ela vira o QR com a instrução.
- Coluna de controles à direita, com até 300 px e sem caixas em volta:
  - "Origem" com Câmera traseira, Câmera frontal e Vídeos, uma opção por linha;
  - "Imagem" com Congelar e Desligar câmera;
  - "Detalhes" recolhido no fim, e só ali aparecem as métricas e "iPhone, Safari" (o `deviceName`).
- Ao escolher Vídeos, a linha do tempo aparece embaixo da prévia, na mesma tela.

Regras:
- Escala de cantos: 12 px em painéis, 8 px em botões e 0 na prévia.
- Ícones só do Lucide: Camera, User, Film, Snowflake, VideoOff, Unplug, Info e Settings.
- Botões de 44 px de altura com rótulo numa linha. Opção ligada em branco com texto preto, desligada em `--surface`.
- O indicador de estado muda de forma, não só de cor: círculo verde ao vivo, quadrado branco congelada, anel cinza desligada e anel tracejado esperando.
- Texto sem nome de app de reunião: só "os apps". O celular aparece como "celular" e a marca só em Detalhes.

Pedidos do usuário para a etapa de acabamento:
- Congelar e Desligar câmera com animação ao ligar e desligar (`emil-design-eng` e `animate`).
- A linha do tempo no formato de editor de vídeo, com o Clipchamp como referência de forma, sem copiar o visual: régua de tempo, clipes com miniaturas em sequência, alças de corte nas pontas, cursor de reprodução com alça, zoom da linha e arrastar para reordenar. O protótipo atual da linha do tempo é só um lugar marcado.

## Adendo de 2026-12-06 (atalho na tela e painel da bandeja aprovados)

O usuário aprovou no mesmo protótipo clicável os quadros "Atalho na tela" e "Painel da bandeja". Os dois são a referência da etapa 4.

Painel da bandeja:
- Clique comum no ícone da bandeja abre e fecha um painel do WCam no canto inferior direito, logo acima da barra de tarefas, com 320 px de largura, canto de 12 px e entrada de baixo para cima (8 px, escala 0,97, 220 ms, sem animação com "reduzir movimento"). Clicar fora fecha.
- Com o celular conectado, o conteúdo é o mesmo do painel do atalho na tela: estado com ícone e tempo de conexão, miniatura 16:9, Pausar imagem e Desligar câmera, Origem segmentada (Traseira, Frontal, Vídeos), Prévia flutuante e Abrir o WCam.
- Sem celular: ícone CircleDashed girando devagar, "Esperando o celular", a frase de leitura do código e o botão branco "Mostrar o código" (QrCode), que abre a janela no QR. Embaixo, só Abrir o WCam.
- Botão direito abre o menu nativo do Windows, sem estilo nosso: Abrir o WCam, Mostrar atalho na tela (marcável), Iniciar com o Windows (marcável), separador e Sair.
- O ícone da bandeja leva um selo de 8 px que muda de forma, não só de cor: círculo verde ao vivo, quadrado branco pausada, círculo cinza desligada e anel tracejado esperando. A dica do ícone diz o estado.
- O painel entra na exclusão de captura de tela, como o painel do atalho.

Textos: chave nova `app.show_code`. O resto reaproveita `app.status_*`, `app.open_window`, `app.floating_preview`, `tray.show_overlay`, `tray.start_with_windows`, `tray.quit` e `tray.tooltip`.

Decisões do usuário sobre a etapa 4 (2026-12-06):
- O atalho de teclado padrão passa a ser Win + Ctrl + W. Win + Alt + W já era usado por outro programa na máquina de teste. Se a combinação estiver ocupada, o app mantém o aviso `app.hotkey_taken` e a troca em Ajustes.
- A fluidez da prévia é escolha do usuário, não um limite fixo. Em Ajustes entra "Prévia no computador" (`app.preview_rate`, com a frase `app.preview_rate_hint`), com duas opções: `app.preview_rate_full` (padrão, todos os quadros da câmera) e `app.preview_rate_half` (metade dos quadros). Vale para a prévia da janela, a prévia flutuante e a miniatura dos painéis, e fica guardada como os outros ajustes do app. Só muda o que o PC desenha: o que vai para a câmera virtual não muda. O custo medido de cada opção entra no changelog da spec.
- O pulso do indicador "ao vivo" fica como está, redesenhado a cada atualização da tela, por decisão do usuário. O custo medido (cerca de 5 pontos de um núcleo por janela aberta) entra no changelog da spec junto com o da prévia.

Ajustes do teste real do usuário (2026-12-07):
- Painel do atalho aprovado sem mudanças.
- O botão `app.show_code` passa a dizer "Mostrar QR code" e mostra o QR dentro do próprio painel (bandeja e atalho), no lugar da miniatura, com a contagem de validade e a renovação automática. Não abre a janela. "Abrir o WCam" continua abrindo a janela.
- Tela de espera da janela: o bloco do QR fica centralizado na janela e sem o fundo cinza `--surface`, direto sobre o preto. Entra com animação: fade e 4 px em 220 ms na entrada, troca do QR renovado com fade cruzado de 180 ms, curva cubic-bezier(.23,1,.32,1), tudo desligado com "reduzir movimento".
- Ajuste "Esconder em prints e compartilhamento" (`app.hide_from_capture`, frase `app.hide_from_capture_hint`), ligado por padrão, em Ajustes. Desligado, o atalho, o painel da bandeja e a prévia flutuante deixam de usar a exclusão de captura. Pedido do usuário em 2026-12-07.
- ~~Item "Console de desenvolvedor" em Ajustes~~: retirado em 2026-12-07 por decisão do usuário (no PC não se usa navegador). O console vira tela do app na spec v1.5.0 §6.
- Ajuste "Escurecer a prévia ao pausar" (`app.dim_paused_preview`, frase `app.dim_paused_preview_hint`), ligado por padrão. Desligado, a prévia pausada aparece sem o véu cinza na janela, na prévia flutuante e na miniatura. Pedido do usuário em 2026-12-07.

## Adendo de 2026-12-08 (última imagem depois que o celular sai)

Spec v1.0.0, emenda de 2026-12-08, e critério 11. Contrato: `virtualCamera.source` `last_frame` e `DELETE /api/virtual-camera/last-frame`.

Sessão agent:
- Sessão encerrada por `connection_failed` com a câmera mostrando o celular (`phone`, `frozen` ou `held`): a câmera continua repetindo o último quadro entregue, com o espelho aplicado, e `source` vira `last_frame`. Com `cameraOff`, vídeo ativo ou outras razões, nada muda.
- A imagem sai com um celular novo entregando quadros em `live`, com a rota nova (volta o quadro de espera, `204` também sem imagem) ou ao reiniciar. Sem gravar em disco. A prévia do console mostra a última imagem, porque mostra o quadro entregue.
- Mensagem `leave` do celular (contrato, DataChannel): só com ela o encerramento é `disconnected_by_phone`; canal fechado, `closed` ou `failed` sem `leave` antes é `connection_failed`. Medição da sessão agent: o iPhone congelado chega como `closed`, sem `failed`.
- Testes no formato cenário e resultado para cada regra.

Sessão web:
- No `/cam`, ao tocar em Desconectar em `live`, enviar `{"type": "leave"}` pelo DataChannel e só então fechar a conexão. Montagem da mensagem em `data/`, com Vitest.

Sessão app:
- Na tela de espera da janela, ao lado do QR, um aviso com a miniatura da prévia (a mesma prévia do quadro entregue), sem fundo de cartão, no estilo da tela:
  - `source` `last_frame`: `app.last_frame_title`, `app.last_frame_text` e o botão `app.last_frame_clear` ("Parar"), que chama a rota nova e volta ao quadro de espera;
  - vídeo ativo sem celular: `app.video_running_title`, `app.video_running_text` e os botões `app.pause_picture`/`app.resume_picture` (`controls.frozen`) e `app.video_running_stop` ("Parar", `PUT /api/video-source` com `active: false`). Nada de trocar ou remover o vídeo.
- Decisão do usuário em 2026-12-08: com o vídeo ativo e sem celular, o app mostra a tela de espera com esse aviso, no lugar da tela do vídeo. Espelhar sai desse estado e volta quando um celular conecta. Os testes que fixavam a tela do vídeo sem celular mudam junto.
- O aviso some quando a câmera volta ao quadro de espera ou quando um celular conecta. Entrada com a mesma animação da tela de espera, desligada com "reduzir movimento". O painel da bandeja e o atalho ficam como estão.
