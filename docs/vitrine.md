# Vitrine, WCam

Ficha de divulgação. Atualizada ao fechar cada spec, é a base dos posts no LinkedIn e das frases de currículo. Só fatos que existem no código, com o arquivo que comprova quando for afirmação técnica.

## Estado atual
- **Em uma frase:** a câmera do celular vira webcam sem fio do PC com Windows, reconhecida pelo Meet, pelo Teams e por qualquer app, sem instalar nada no celular.
- **Última spec entregue:** v1.0.0, App Windows, em 08/12/2026.
- **Próxima spec:** v1.1.0, Zoom, enquadramento e gravação.
- **Situação do projeto:** ativo.

## O que mudou na última spec
O WCam virou um app de Windows de verdade, com instalador. Antes era um console aberto no navegador. Agora tem janela própria em Avalonia com identidade visual, ícone na bandeja com painel rápido, atalho na tela (Win + Ctrl + W) e prévia flutuante, todos escondidos de prints e do compartilhamento de tela. O instalador registra a câmera, cria a regra de firewall só para a rede privada e remove tudo na desinstalação. Quando o celular cai sem querer, a câmera fica com a última imagem em vez de apagar, e o app mostra ao lado do QR o que a reunião ainda está vendo, com um botão para parar.

## O que dá para mostrar agora
| Mídia | Arquivo | O que mostra |
|---|---|---|
| Print | `docs/midia/v0.9.0-icones-antes-depois.png` | Ícones do celular e do console antes e depois da troca para lucide |
| Vídeo | `docs/midia/wcam-v1.0.0-demo.mp4` | Demonstração da 1.0.0 em português, com capa em `docs/midia/wcam-v1.0.0-demo-capa.png` |
| Vídeo | `docs/midia/wcam-v1.0.0-demo-en.mp4` | Demonstração da 1.0.0 em inglês, com capa em `docs/midia/wcam-v1.0.0-demo-en-capa.png` |

## Números medidos
| Medida | Valor | Onde foi medido |
|---|---|---|
| SSIM entre a referência e o quadro entregue à câmera | 0,984, com mínimo exigido de 0,98 | `docs/specs/spec-v0.10.0.md`, CA 4, e2e no Docker Compose |
| p95 por quadro em 1080p30 numa reunião | 11,5 ms, com 29,7 fps entregues | `docs/specs/spec-v0.10.0.md`, CA 1 |
| p95 por quadro em 2160p30 numa reunião | 30,5 ms, antes 53,4 ms, com 28,9 fps | `docs/specs/spec-v0.10.0.md`, CA 1 |
| Processador para tocar um vídeo 4K da biblioteca | de 198,9% para 51,6% de um núcleo | `docs/specs/spec-v0.10.0.md`, CA 2 |
| Reunião no novo Teams com o celular ao vivo | 44 min, 1920x1080, média de 29,9 fps e 10% de CPU do agente | `docs/specs/spec-v0.5.0.md`, CA 2 |
| Mudança de formato vista nos dois lados | menos de 300 ms | `docs/specs/spec-v0.7.0.md`, CA 3, e2e |
| Testes na entrega da 0.10.0 | 571 pytest, 217 Vitest e 33 e2e | `docs/specs/spec-v0.10.0.md`, CA 8 |
| Prévia do app em 1080p30, janela principal | 11,8% de um núcleo com todos os quadros, 9,2% com metade, 0,9% sem prévia | `docs/specs/spec-v1.0.0.md`, changelog |

## Stack atual
- Agente: Python 3.13, uv, FastAPI, uvicorn, aiortc, PyAV, numpy e Pydantic Settings, em `agent/pyproject.toml`.
- Web: React 19, Vite 8, TypeScript 6, SCSS, Vitest 5 e Playwright 1.64, em `web/package.json`.
- Câmera virtual: C# no .NET 10 com Native AOT, CsWin32 e Media Foundation, testes em xUnit, em `vcam/`.
- App Windows: C# no .NET 10 com Native AOT, Avalonia 12 e CsWin32, testes em xUnit, em `app/`.
- Instalador: Inno Setup 6, em `installer/`.
- Desenvolvimento e CI: Docker Compose, GitHub Actions com CodeQL, gitleaks e Trivy, Renovate.

**Removido ou substituído:** OBS Virtual Camera como câmera principal, trocada pela câmera nativa na ADR 0011, e o pyvirtualcam ficou só como alternativa. Dependabot, trocado pelo Renovate. Na 1.0.0 saem o pystray e a ideia de WinUI com WebView2, trocados pelo app em Avalonia da ADR 0025.

## Partes mais difíceis
- **Câmera virtual nativa sem driver.** A media source roda dentro do processo do Windows Camera Frame Server, como `LOCAL SERVICE`, e recebe os quadros do agente por memória compartilhada. Foi feita em C# com Native AOT e COM gerado em tempo de compilação, sem reflection. Ver `vcam/src/Wcam.VirtualCamera/FrameTransport.cs` e a ADR 0011.
- **Imagem sem perda do celular até o app.** Nada é redimensionado, e a cor é traduzida com a matriz declarada. A fidelidade é provada por SSIM num teste ponta a ponta em cada PR. Ver `docs/contrato.md`, seção Qualidade, e a spec v0.6.0.
- **Desempenho em 4K com Python.** A tradução de cor prendia o GIL e disputava processador com o Meet. A solução foi levar o quadro interno para NV12 e decodificar na placa num processo separado com volta automática para software. Ver `agent/src/wcam/decoding/` e as ADRs 0018, 0019 e 0021.
- **App nativo com Native AOT e Avalonia.** A janela, a bandeja, o atalho na tela e a prévia flutuante desenham os quadros direto da memória compartilhada da câmera, sem navegador, e o agente Python roda como processo filho preso ao app. Ver `app/src/Wcam.App/` e as ADRs 0022 e 0025.
- **Segurança sem conta.** Autorização só pelo QR, com token de uso único guardado como hash, restrito à sub-rede e com limite de tentativas, mais um código de confirmação nas duas telas contra um PC falso. Ver `agent/src/wcam/pairing/` e as ADRs 0009 e 0010.

## Para o currículo e o LinkedIn
- **Competências do LinkedIn,** com a mais forte primeiro: Python, C#, WebRTC, React, TypeScript, .NET, FastAPI, Docker.
- **Frases de currículo:**
  1. Desenvolvi uma câmera virtual nativa do Windows em C# com .NET 10 Native AOT e Media Foundation, reconhecida por Teams, Meet e Chrome sem depender do driver do OBS.
  2. Construí um pipeline de vídeo WebRTC em Python com aiortc e PyAV que entrega 1080p30 com p95 de 11,5 ms por quadro e SSIM de 0,984 entre o celular e a câmera virtual.
  3. Reduzi o uso de processador ao tocar vídeo 4K de 198,9% para 51,6% de um núcleo com decodificação na placa de vídeo num processo separado e volta automática para software.

## Divulgação
| Spec | Classificação | Post | Data | Link |
|---|---|---|---|---|
| 0.1.0 a 0.10.0 | Post | Abertura do projeto, do QR à imagem do celular no Meet | a publicar | |
| 1.0.0 | Post | App Windows com instalador, com vídeo de demonstração | a publicar | |
| 1.1.0 | Post | Zoom, enquadramento e gravação | | |
| 1.2.0 | Agrupa | Persistência, junto com a 1.3.0 | | |
| 1.3.0 | Agrupa | Robustez, junto com a 1.2.0 | | |
| 1.4.0 | Interno | | | |
| 1.5.0 | Post | Engenharia e observabilidade | | |
