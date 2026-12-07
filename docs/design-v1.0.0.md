# Design v1.0.0, app

Registro das decisões de interface da sessão app na v1.0.0, com a skill que guiou cada uma (CLAUDE.md, seção Front). Tokens de `docs/planejamento.md` §5.6.

## Identidade visual (ADR 0025)

Etapa 1 do adendo de 2026-12-04. A rodada de perguntas do `impeccable shape` foi substituída pela spec v1.0.0 (emenda de 2026-11-23), pela ADR 0025 e pela crítica do usuário à primeira versão ("parece uma página com partes soltas, sem marca"), como no design v0.8.0. Suposições marcadas com (S); o usuário valida no protótipo da etapa 2.

### Brief (`impeccable shape`)

1. **Quem e quando.** Uma pessoa antes e durante uma reunião, no PC, olhando o WCam de relance: "o celular está saindo como câmera?". Modo Operate: ler o estado em menos de um segundo e agir em um clique. Uso longo só na biblioteca de vídeo.
2. **Resultado.** O app parece um produto, não um console embutido: tem marca, uma moldura própria e as mesmas formas em todo lugar (janela, bandeja, atalho, instalador).
3. **O que é só do WCam.** O celular vira a lente do PC. A marca é a lente; o tally "ao vivo" é o único ponto de cor. Nenhum concorrente usa a combinação lente branca em preto absoluto com um ponto verde de câmera em uso.
4. **Anti-objetivos.** Nada de cara de página (cards soltos, rolagem de documento), nada de visual do Windows padrão, nada de cor na moldura, sombras, gradientes, vidro ou ícone em quadrado colorido.
5. **Fora desta etapa.** Telas finais, textos novos (pedidos ao orquestrador antes) e movimento fino do atalho (etapa 4).

### Direção (`taste-skill`, telas de app)

Sorteio `draw.mjs --app --kind devtools --theme dark`, semente 1383414487, entre `achromatic-ledger`, `data-terminal` e `framed-sheet` mais o estilo pedido pelo planejamento. Escolhido **`true-black-flat`**, porque é o estilo já fixado em §5.6 e porque o WCam é consultado de relance no escuro de uma reunião. O movimento do estilo: elevação só por luminosidade (`--ground` #000, `--surface` #111, `--raised` #2a2a2a), sem borda nem sombra, item ativo da navegação marcado só pelo texto indo de `--muted` a `--ink`, ação principal por inversão (pílula branca de 36 px com texto preto).

Troca em relação à folha sorteada, por causa da paleta do projeto: o verde-limão sorteado (#c6f24e) sai e fica `--data` #3ecf8e, que já é a tally e o positivo em §5.6. Orçamento de cor da folha mantido: no máximo 3% da tela, e o verde nunca em botão, aba ou navegação.

**Rosto do produto** (a folha exige um): a prévia da câmera é o elemento principal da janela, grande, sem moldura, com a tally em `--data` sobre ela. É o que só o WCam tem.

### Marca

- **Símbolo:** quadrado de cantos arredondados (raio de 25% do lado) em `--surface`, com uma lente: anel branco (`--ink`) de espessura 1/20 do lado, miolo `--ground` e pupila `--raised`. No canto superior direito, o ponto de tally em `--data`, no lugar do flash dos ícones de câmera de celular, sem copiar o de nenhuma marca. Arquivos em `docs/marca/wcam-icone.svg` (256 px) e `docs/marca/wcam-icone-16.svg` (desenho próprio para 16 e 20 px: quadrado em `--raised`, que some menos na barra de tarefas escura, sem pupila, anel de 1,5 px).
- **Logotipo:** símbolo mais "WCam" em Inter 600, espaçamento -0,03 em, sempre em `--ink` sobre `--ground` (`docs/marca/wcam-logotipo.svg`). O símbolo sozinho é a marca em espaço pequeno.
- **Variações de estado** (bandeja e atalho na tela): o ponto do canto troca pelas formas de estado de §5.4, nunca só pela cor: círculo cheio `--data` ao vivo, quadrado `--ink` congelada, duas barras `--warning` câmera desligada, círculo vazado `--muted` sem celular, triângulo `--negative` problema, triângulo de reprodução `--ink` vídeo.
- **Onde aparece:** `.ico` do app e da barra de tarefas (16, 20, 24, 32, 48, 256), bandeja (16 e 20 com o estado), atalho na tela, instalador (imagem pequena do assistente) e barra de título da janela. Gerados a partir dos SVG na etapa 2.

### Tipografia

- **Inter** (OFL), embutida no app pelo Avalonia (`avares://`), pesos 400, 500 e 600. Fallback Segoe UI Variable. Uma família só.
- Escala (px a 100%): título 20/600, seção 16/600, número de destaque 24/600, corpo 14/400, apoio 12/400. Nada acima de 600; sem caixa alta espaçada; tabulares (`tnum`) em todo número que muda (tempo, fps, tamanhos).
- Texto corrido em `--ink`; `--muted` para rótulos, `--faint` para terciário e indisponível.

### Grade e moldura

- **Janela:** sem moldura do sistema. Barra de título própria de 48 px em `--ground` com o símbolo (20 px), o nome do celular conectado ou o estado em texto, e os botões de janela à direita. Navegação lateral de 210 px no mesmo `--ground`, separada por filete `--rule` de 1 px; itens com 34 px de passo, ícone de 16 px mais rótulo: Câmera, Vídeo (biblioteca e linha do tempo), Detalhes e Ajustes (S).
- **Área de trabalho:** unidade de 4 px; espaço único de 14 px entre blocos e 22 px de respiro interno; painéis em `--surface` com raio de 20 px, aninhados em `--raised` com raio 12 px. Margem de 28 px até a navegação e a borda.
- **Tela Câmera:** a prévia ocupa a largura útil em 16:9, como peça principal; ao lado ou abaixo (conforme a largura), a coluna de controles e o estado. Sem celular conectado, o QR toma o lugar da prévia, no mesmo tamanho, para a tela não mudar de forma.
- Tamanho mínimo da janela 960x600 (S); abaixo de 1200 de largura a coluna de controles desce para baixo da prévia.

### Componentes

- **Botão principal:** pílula `--ink` com texto `--ground`, 36 px, uma por tela. **Secundário:** pílula `--raised` com texto `--ink`. **Desabilitado:** texto `--faint`, sem fundo extra.
- **Botão de controle** (pausar, congelar, trocar câmera, vídeo): quadrado de 64 px em `--raised`, raio 16, ícone de 20 px e rótulo curto de 12 px embaixo. Estado aceso por inversão (fundo `--ink`, ícone e texto `--ground`), não por cor. O mesmo componente no painel do atalho.
- **Pílula de estado:** 24 px, texto 12/500, com a forma de estado antes do texto, sobre o tint correspondente (`--positive-tint`, `--warning-tint`, `--negative-tint`) ou `--raised` no neutro.
- **Ícones:** traço de 1,5 px, cantos arredondados, desenhados em grade de 20 px como geometria do Avalonia (sem fonte de ícones de terceiros) (S).
- **Foco:** anel `--focus` de 2 px com 2 px de afastamento, em tudo que recebe teclado.
- **Sobre o vídeo:** só `--scrim` como fundo de texto e controle.

### Movimento

- Duração curta, com função: troca de tela da navegação 120 ms (opacidade), botão aceso 90 ms, painel do atalho 160 ms na entrada e 110 ms na saída, saindo do ícone (escala de 0,96 a 1 e opacidade) com ease-out. Nada em laço, nada decorativo; a tally não pisca.
- Com "Efeitos de animação" desligado no Windows, tudo instantâneo.
- Detalhes do atalho ficam para a etapa 4 (`emil-design-eng`, `animate`, `review-animations`).

### Etapa 2, segunda rodada: três direções da tela principal (2026-12-04)

O usuário reprovou o primeiro protótipo Avalonia (`app/src/Wcam.Prototype`, mantido): estrutura de painel genérico com menu lateral, cards e pílulas, botões sem personalidade. Esta rodada é feita em mockup estático (HTML renderizado para PNG pelo Edge sem janela), sem código Avalonia até a escolha. Arquivos em `docs/capturas/v1.0.0-direcoes/`. A foto da prévia é CC0, "Free close view man working", via rawpixel.

| Decisão | Skill |
|---|---|
| Descartar menu lateral, cards e pílulas; uma estrutura própria por direção, a partir de referências de apps de câmera e de vídeo (Halide e o app de câmera da Blackmagic; mesa ATEM e Stream Deck; Teenage Engineering e Opal Composer) | `taste-skill` (telas de app, folha `true-black-flat`) |
| Três direções: A "Visor" (prévia de ponta a ponta, faixa de teclas com o botão de desligar no centro, como um obturador), B "Mesa de corte" (monitor de programa com moldura de tally, fileira de fontes, painel de teclas), C "Lente" (estado em tipografia de 64 px e controles em anel, ecoando o anel da marca) | `taste-skill` |
| Crítica de cada direção: avaliação de design numa sessão isolada mais o detector. A Inter, marcada como "fonte batida", foi ignorada por ser a identidade aprovada | `impeccable critique` |
| Correções da crítica: em A, o botão central fica neutro (o verde é só estado) e os rótulos não se sobrepõem mais; em B, as barrinhas sem sentido saem, os controles ficam ao lado do topo do monitor e mostram o estado em texto ("Congelada, toque para soltar"), e a câmera frontal ganha ícone de câmera; em C, o anel ativo vira disco preenchido, a fileira fica com cinco anéis numa linha e o conteúdo fica centralizado na vertical | `impeccable critique` |

Notas da crítica, antes das correções: A 22/40, B 26/40, C 25/40. A crítica apontou a B como a mais forte. Depois da escolha do usuário entram `emil-design-eng` e o código.

### Etapa 3: tela principal em Avalonia (2026-12-05)

Referência: o protótipo clicável aprovado pelo usuário (adendo de 2026-12-05 do handoff). As direções A, B e C acima e o `app/src/Wcam.Prototype` ficam superados.

| Decisão | Origem |
|---|---|
| Estrutura, textos, escala de cantos (12 px painel, 8 px botão, 0 na prévia), ícones Lucide (Camera, User, Film, Snowflake, VideoOff, Unplug, Info, Settings) e indicador que muda de forma (círculo verde, quadrado branco, anel cinza, anel tracejado) | Protótipo aprovado (orquestrador e usuário) |
| Troca do indicador em 2026-12-05, a pedido do usuário (o quadrado branco parecia estranho): ao vivo continua o círculo verde; congelada vira o Snowflake branco e câmera desligada o VideoOff em `--faint`, os dois com 18 px e traço 2; esperando e abrindo continuam com o anel tracejado. Caixa fixa de 18 px, para o texto não mudar de lugar entre estados | Usuário, pelo orquestrador |
| Ícones desenhados como traço de 1,75 sobre a grade de 24 do Lucide, no próprio Avalonia, sem fonte de ícones | `impeccable` (craft floor: ícones de uma família só) |
| Confirmação do código no lugar da prévia, com o código grande, "É igual" e "É diferente" de 44 px e a dica; depois de confirmar no PC, "Celular: Aguardando" | Decisão do orquestrador (CA-3) |
| QR renovado sozinho ao vencer, com a contagem embaixo | Decisão do orquestrador |
| A prévia acompanha a largura da coluna, mas a altura é limitada ao espaço da janela, para não haver rolagem no tamanho padrão; sem controles, a prévia usa a largura toda | `impeccable` (layout: a peça principal cabe na primeira tela) |
| Abaixo de 820 px de largura, os controles descem para baixo da prévia | `impeccable` (adapt) |
| "Ajustes" abre por enquanto um menu com "Iniciar com o Windows", até a tela de ajustes existir | Proposta da sessão app, a confirmar |
| A prévia desenha o NV12 da seção `Local\WCamFrames` com um shader do Skia (BT.709, faixa limitada, como a câmera declara), lida no ritmo da tela | ADR 0025 |

Animação de Congelar e Desligar câmera e a linha do tempo de editor ficam para as próximas rodadas (`emil-design-eng`, `animate` e proposta própria da linha do tempo).

### Linha do tempo: proposta (2026-12-05, aguardando aprovação)

Desenho em `docs/capturas/v1.0.0-linha-do-tempo/linha-do-tempo.png` (fonte HTML ao lado; fotos CC0 do rawpixel). Forma de editor de vídeo, com o Clipchamp só como referência de forma; visual da identidade do WCam. Nada programado antes da aprovação.

- Lugar: embaixo da prévia, na mesma coluna, quando a origem é Vídeos. A prévia encolhe para a janela caber sem rolagem.
- Barra: pausar e continuar (o `frozen` do contrato, que para a posição com o vídeo ativo), posição "0:24 de 1:32", Dividir, Excluir trecho, zoom (botões e controle deslizante) e Adicionar vídeo.
- Faixa (painel de 12 px): régua com marcas maiores e menores que se ajustam ao zoom; trechos como tiras de miniaturas (`GET /api/videos/{id}/filmstrip`) com nome e duração; trecho selecionado com contorno branco e alças brancas nas pontas; cursor verde (`--data`, é posição de dado) com alça na régua.
- Gestos: arrastar o trecho reordena; arrastar as alças corta (mínimo de 0,5 s, como o contrato); clicar na régua ou arrastar a alça do cursor muda a posição (`PUT /api/video-source/position`); Ctrl e roda aproximam. Teclado: Espaço pausa, S divide no cursor, Delete exclui, setas movem o cursor. Toda mudança de trechos vira um `PUT /api/timeline`.
- Estados: vazia (arrastar ou "Escolher vídeo"), enviando (trecho novo no fim com o progresso em `--data`), biblioteca no "Adicionar vídeo" (clique põe no fim, arrastar põe onde soltar; "Na linha" marca os que já estão na linha do tempo).
- Sem rota nova no contrato. Textos novos a pedir depois da aprovação: a linha de atalhos, "Escolher vídeo do computador", "Vídeos guardados" e "Na linha".

### Etapa 3, rodada de 2026-12-06: layout do protótipo e acabamento

| Decisão | Origem |
|---|---|
| Prévia com largura max(520, min(janela − 312, (altura − 330) × 16/9)), bloco centralizado com a prévia + 312, mesma posição em Câmera e Vídeos; coluna de 240; Origem em 34 px; linha abaixo da prévia em 30 px; título 17 e frase 13; linha do tempo com barra de 28, trechos de 44 e régua de 18 | Protótipo aprovado (usuário e orquestrador) |
| Indicador em caixa de 24: Radio verde com ondas pulsando, CirclePause, CircleSlash e CircleDashed girando; parados com "reduzir movimento" | Protótipo e `emil-design-eng` |
| Troca de estado com fade e subida de 4 px em 220 ms (curva 0.23, 1, 0.32, 1); fundo dos botões em 180 ms; escala 0,97 ao apertar em 140 ms; câmera desligada entra com fade; prévia escurece em 240 ms com a imagem pausada; com "reduzir movimento" fica só o fade | `emil-design-eng` |
| Biblioteca abre num menu flutuante acima de "Adicionar vídeo" e a linha do tempo vazia tem a altura da faixa, para a tela não rolar nem mexer | `impeccable` (critique) sobre a tela real em 1366x768 |
| Nome do trecho termina em reticências e a duração some quando não cabe; "Desconectar" alinhado à borda da coluna | `impeccable` (audit) |
| Controle de zoom mantido (lupas e trilho fino com bolinha), só menor | Pedido do usuário |

### Etapa 4: atalho na tela e painel da bandeja em Avalonia (2026-12-06)

| Decisão | Origem |
|---|---|
| Ícone de 40 px em `#1a1a1a`, cantos de 8, 8 px para dentro da borda, por padrão no topo e no meio; indicador de 20 px com as formas do console (Radio pulsando, CirclePause, CircleSlash, CircleDashed) | Protótipo "Atalho na tela" e decisão B do orquestrador |
| O ícone aparece com Ctrl e o mouse a até 48 px dele, ou pelo atalho; continua visível enquanto o mouse está sobre ele, mesmo soltando o Ctrl, para dar tempo do clique | Protótipo e `impeccable` (audit) |
| Painel de 300 px (atalho) e 320 px (bandeja) com o mesmo controle; com o celular, estado e "Conectado há", miniatura 16:9, Pausar e Desligar em 30 px, Origem segmentada em 28 px, Prévia flutuante e Abrir o WCam; sem celular, CircleDashed, a frase do código e o botão branco Mostrar o código | Protótipos "Atalho na tela" e "Painel da bandeja" |
| Painel do atalho abre abaixo do ícone no topo e para dentro da tela nas outras bordas; painel da bandeja no canto inferior direito da área de trabalho do monitor do cursor, 12 px acima da barra | Decisão B e adendo de 2026-12-06 |
| Entradas: ícone com fade e 16 px vindo da borda em 200 ms; painel com fade, 8 px e escala 0,97 a partir do lado do ícone em 220 ms; prévia flutuante com fade em 200 ms. Saídas mais curtas, em 150 ms. Entrada e saída continuam do ponto em que estavam quando interrompidas. Grudar na borda desliza em 200 ms. Curva 0.23, 1, 0.32, 1 e tudo instantâneo com "reduzir movimento" | Protótipo e `emil-design-eng` |
| Nada de dica flutuante (tooltip) nas janelas do atalho, porque ela abre numa janela própria que apareceria no compartilhamento de tela | `impeccable` (audit) |
| O painel do atalho não recebe foco (para não tirar a reunião do foco); o da bandeja recebe, fecha com Esc, clique fora ou perda de foco | Handoff da etapa 4 e adendo de 2026-12-06 |
| Selos da bandeja de 8 px sobre a marca: círculo verde, quadrado branco, círculo cinza e anel tracejado; o estado de problema usa o anel tracejado e a dica do ícone diz o estado | Adendo de 2026-12-06 |

## Atalho na tela: brief do `impeccable shape`

> Superado pela ADR 0025 e pela emenda da spec de 2026-11-23 (ícone quadrado com lente, escondido até o Ctrl, painel de botões com ícone). Mantido como histórico; o novo brief do atalho entra na etapa 4.


A rodada de perguntas da skill foi substituída pela spec v1.0.0 §1.1 e pelo planejamento §5, como no design v0.8.0; o brief foi aprovado pelo orquestrador em 2026-11-23. Suposições marcadas com (S). Pela ADR 0024, o desenho passou para páginas React do `web`; o comportamento de janela abaixo continua com o app.

1. **Tarefa.** A pessoa está numa reunião, com outra janela em foco, e quer ver de relance se a câmera está saindo e agir em dois gestos (Ctrl e mouse, depois um clique) sem sair do app da reunião. Modo Operate. Nada rouba o foco no uso pelo mouse nem aparece no compartilhamento de tela.
2. **Ícone.** Círculo de 36 px a 100% de escala (S) em `--surface`, glifo de câmera em `--ink` e marca de estado no canto com as formas da bandeja e do console: círculo cheio `--data` ao vivo, quadrado congelada, duas barras `--warning` câmera desligada, círculo vazado `--muted` sem celular, triângulo `--negative` problema, triângulo de reprodução vídeo. Fica 6 px para dentro da borda escolhida. Ctrl e arrastar move; ao soltar, gruda na borda mais próxima, e os cantos atraem a 5% deles.
3. **Painel.** Fundo `--surface`, sem sombra nem borda, ao lado do ícone, abrindo para dentro da tela, ~248 px de largura (S). Topo: estado em texto ("Ao vivo · Câmera traseira"). Ações: Congelar ou Descongelar ("travar"), Desligar ou Ligar câmera ("pausar"), Trocar câmera, Usar vídeo ou Voltar à câmera; depois Mostrar ou Esconder prévia flutuante, Abrir console, Esconder atalho na tela. Rodapé em `--faint`: a ajuda do Ctrl e o atalho de teclado. Ação indisponível em `--faint`, desabilitada.
4. **Foco.** Pelo Ctrl e mouse, o painel abre sem foco e fecha quando o mouse sai de painel e ícone por 400 ms. Pelo atalho global (padrão Win+Alt+W, configurável no arquivo de ajustes), o painel recebe o foco: Tab e setas navegam, Esc fecha e devolve o foco à janela anterior, clique fora ou uma ação fecham.
5. **Prévia flutuante.** Janela 16:9 sem moldura, 320x180 ao nascer, ao lado do ícone (S); arrasta por qualquer ponto e redimensiona pelas bordas entre 160x90 e 960x540 (S). Com o mouse em cima, um × em `--scrim` no canto. Sem quadro novo, o estado de espera.
6. **Movimento.** Painel abre em 120 ms (opacidade e 4 px vindo do lado do ícone) e fecha em 90 ms; o ícone desliza até a borda em 160 ms com ease-out. Com "Efeitos de animação" desligado no Windows, tudo é instantâneo. Troca de estado do ícone sem animação.

## Decisões do orquestrador (2026-11-23)

- "Pausar" é desligar a câmera (`cameraOff`) e "travar" é congelar (`frozen`); sem contrato novo.
- Atalho padrão Win+Alt+W: Ctrl+Alt+W colide com AltGr+W ("?") em parte dos teclados ABNT2. A Xbox Game Bar usa Win+Alt+R, G, B, K e PrtScn.
- O ícone e a prévia nativos (Win32 e D3D11) deram lugar a páginas React (ADR 0024) depois que o usuário viu a primeira versão.
