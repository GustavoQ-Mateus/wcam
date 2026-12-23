**Português** | [English](README.en.md)

# WCam

Transforma a câmera do celular em webcam sem fio do PC com Windows, para usar no Meet, no Teams, no Zoom e em qualquer outro app.

[![ci](https://github.com/GustavoQ-Mateus/wcam/actions/workflows/ci.yml/badge.svg)](https://github.com/GustavoQ-Mateus/wcam/actions/workflows/ci.yml)
[![Licença: MIT](https://img.shields.io/badge/licen%C3%A7a-MIT-blue.svg)](LICENSE)
[![Versão](https://img.shields.io/github/v/tag/GustavoQ-Mateus/wcam?label=vers%C3%A3o)](https://github.com/GustavoQ-Mateus/wcam/tags)

## Por que existe
A câmera do celular costuma ser muito melhor que a webcam do notebook, mas os jeitos comuns de usá-la pedem app no celular, cabo ou conta na nuvem de alguém. O WCam não pede nada disso. O celular só abre uma página no navegador ao ler um QR code na mesma rede Wi-Fi, e o vídeo nunca sai da sua rede.

## O que faz hoje
- Pareamento por QR code mostrado no PC, com um código de confirmação comparado nas duas telas antes de qualquer vídeo.
- Vídeo ao vivo do navegador do celular para o PC por WebRTC em H.264, sem instalar nada no celular.
- Câmera virtual nativa do Windows chamada "WCam", feita sobre o Media Foundation, que os apps enxergam como uma webcam comum.
- Resolução e fps escolhidos pelo usuário entre o que o celular entrega e o PC sustenta, de 1080p30 até 2160p30 como melhor esforço.
- App do Windows feito em Avalonia: janela principal com o QR code, o estado da conexão, a prévia, os controles de pausar, espelhar, trocar câmera e desconectar e a biblioteca de vídeos, ícone na bandeja com um painel rápido, atalho na tela (Win + Ctrl + W por padrão) e prévia flutuante.
- Ajustes escolhidos pelo usuário: espelhar, esconder os painéis do WCam em prints e no compartilhamento de tela, escurecer a prévia ao pausar e mostrar a prévia com todos os quadros ou com metade, para gastar menos processador.
- Quando o celular cai sem ter sido desconectado, a câmera fica com a última imagem em vez de apagar, e o app mostra, ao lado do QR code, o que a câmera ainda está enviando, com um botão para parar.
- Instalador que registra a câmera, cria uma regra de firewall só para a rede privada e remove tudo na desinstalação.
- Console no navegador em `http://127.0.0.1:8080/`, com os mesmos controles, mantido para desenvolvimento.
- Vídeos do PC como origem da câmera, montados numa linha do tempo com ordem, corte e divisão, e tocados em repetição.
- Decodificação dos vídeos da biblioteca na placa de vídeo, num processo separado, com volta automática para o processador.

## Demonstração
[![Demonstração do WCam 1.0.0](docs/midia/wcam-v1.0.0-demo-capa.png)](docs/midia/wcam-v1.0.0-demo.mp4)

Clique na imagem para ver a demonstração da 1.0.0 ([`docs/midia/wcam-v1.0.0-demo.mp4`](docs/midia/wcam-v1.0.0-demo.mp4)).

## Como rodar
**Instalar:** baixe o `WCam-1.0.0-setup.exe` na [página de versões](https://github.com/GustavoQ-Mateus/wcam/releases) e execute. Ele pede permissão de administrador uma vez. Abra o WCam, leia o QR code com o celular na mesma rede Wi-Fi, confira o código que aparece nas duas telas e escolha "WCam" como câmera no app da reunião. Se algo não funcionar, veja o [guia de solução de problemas](docs/solucao-de-problemas.md).

**A partir do código.** Pré-requisitos: Windows 11, Python 3.13 com [uv](https://docs.astral.sh/uv/), Node 24, SDK do .NET 10, e celular e PC na mesma rede Wi-Fi.

```bash
cd web && npm ci && npm run build
cd ../vcam && dotnet publish src/Wcam.VirtualCamera -r win-x64 -c Release
# uma vez, num terminal de administrador: scripts/register-vcam.ps1
cd ../agent && uv sync
cd ../app && dotnet publish src/Wcam.App -r win-x64 -c Release
```

Rode o `WCam.exe` publicado. A partir do repositório, ele sobe o agente com `uv run wcam`; defina `WCAM_UV` com o caminho completo do `uv` se ele não estiver no `PATH`. O agente sozinho também roda com `uv run wcam`, com o console no navegador em `http://127.0.0.1:8080/`.

Ambiente Docker para desenvolvimento e CI, com o agente sem tela e câmera falsa, o web em modo dev e os testes ponta a ponta:

```bash
docker compose up
docker compose --profile e2e up --build --exit-code-from e2e
```

**Configuração:** variáveis `WCAM_*` opcionais para portas, câmera virtual, decodificação na placa e pasta de dados, descritas em [`docs/contrato.md`](docs/contrato.md). O certificado TLS e os dados locais ficam em `%LOCALAPPDATA%\wcam`, nunca no repositório.

## Arquitetura
```mermaid
flowchart LR
  user([Usuário])
  subgraph phone[Celular]
    cam["Página /cam no navegador"]
  end
  subgraph pc[PC com Windows]
    app["App WCam em C#<br/>Avalonia, bandeja e atalho"]
    console["Console / no navegador<br/>desenvolvimento"]
    agent["Agente em Python<br/>FastAPI, aiortc, PyAV"]
    decoder["Processo de decodificação<br/>na placa de vídeo"]
    vcam["Câmera virtual WCam em C#<br/>media source do Media Foundation"]
    apps["Meet, Teams, Zoom, OBS"]
  end
  user --> cam
  user --> app
  app -- "sobe como processo filho<br/>HTTP e SSE 127.0.0.1:8080" --> agent
  vcam -. "os mesmos quadros nas prévias" .-> app
  cam -- "HTTPS :8443 na rede local<br/>vídeo WebRTC e DataChannel" --> agent
  console -- "HTTP e SSE<br/>127.0.0.1:8080" --> agent
  agent <--> decoder
  agent -- "quadros em memória compartilhada<br/>Local\WCamFrames" --> vcam
  vcam -- "Windows Camera Frame Server" --> apps
```
O app WCam sobe o agente como processo filho, conversa com ele pela API local e desenha as prévias a partir dos mesmos quadros em memória compartilhada que a câmera usa. O agente serve as duas superfícies web. A página do celular fica na rede local, por HTTPS com certificado autoassinado, e o console só responde no próprio PC. Depois do pareamento, o celular manda o vídeo por WebRTC e os controles pelo DataChannel, e o console acompanha o estado em tempo real por SSE. O agente decodifica o vídeo, mantém o tamanho e a cor originais e publica quadros NV12 numa memória compartilhada, que a media source nativa, carregada pelo Windows Camera Frame Server, entrega a qualquer app.

## Decisões técnicas
| Decisão | Por quê | ADR |
|---|---|---|
| Monorepo com agente, web e câmera nativa | Uma versão e um CI para partes que mudam juntas | [0001](docs/adr/0001-monorepo.md) |
| Agente em Python com aiortc | WebRTC, vídeo e API num processo local só | [0002](docs/adr/0002-agente-python-aiortc.md) |
| Sinalização HTTP de oferta única, sem STUN nem TURN | Celular e PC estão sempre na mesma rede | [0003](docs/adr/0003-webrtc-sinalizacao-http.md) |
| HTTPS autoassinado na rede local e console só no PC | O navegador do celular exige HTTPS para a câmera, e o console nunca sai do PC | [0004](docs/adr/0004-https-lan-console-localhost.md) |
| Autorização só pelo QR na mesma sub-rede | Sem contas, com token de uso único no fragmento da URL guardado como hash | [0009](docs/adr/0009-autorizacao-qr-mesma-rede.md) |
| Código de confirmação nas duas telas | Bloqueia um PC falso na mesma rede | [0010](docs/adr/0010-codigo-de-confirmacao.md) |
| Câmera nativa no Media Foundation em C# com Native AOT | Funciona em todos os apps sem o driver do OBS | [0011](docs/adr/0011-camera-nativa-media-foundation.md) |
| H.264 mantido como codec | Medido contra as alternativas em qualidade, CPU e aquecimento do celular | [0014](docs/adr/0014-codec-h264.md) |
| Decodificação na placa em processo separado | Deixa o event loop e o GIL livres | [0018](docs/adr/0018-decodificacao-na-placa-em-processo-separado.md) |
| 4K ao vivo como melhor esforço | 1080p30 é garantido, e 2160p30 depende do PC | [0021](docs/adr/0021-4k-ao-vivo-como-melhor-esforco.md) |
| App Windows em C# com o agente como processo filho | Um app só com bandeja e instalador, e o agente preso ao tempo de vida dele | [0022](docs/adr/0022-app-windows-em-csharp.md) |
| Interface do app em Avalonia | Identidade visual própria, Native AOT e o mesmo código pronto para Linux e macOS | [0025](docs/adr/0025-interface-do-app-em-avalonia.md) |

## Stack
| Camada | Tecnologias |
|---|---|
| Agente | Python 3.13, uv, FastAPI, uvicorn, aiortc, PyAV, numpy, Pydantic Settings |
| Web | React 19, Vite 8, TypeScript 6, SCSS, Vitest 5, Playwright 1.64 |
| Câmera virtual | C# no .NET 10, Native AOT, CsWin32, Media Foundation, xUnit |
| App Windows | C# no .NET 10, Native AOT, Avalonia 12, CsWin32, xUnit |
| Instalador | Inno Setup 6 |
| Desenvolvimento e CI | Docker Compose, GitHub Actions, Renovate |

## Qualidade
- Custo da prévia no app da 1.0.0 em 1080p30: 11,8% de um núcleo na janela principal com todos os quadros e 9,2% com metade; 0,9% sem prévia aberta ([spec v1.0.0](docs/specs/spec-v1.0.0.md)).
- Testes na entrega da 0.10.0, todos verdes: 571 do pytest, 217 do Vitest e 33 ponta a ponta no Playwright ([spec v0.10.0](docs/specs/spec-v0.10.0.md)).
- CI em todo pull request com ruff, pyright estrito, pytest no Ubuntu e no Windows, ESLint, build do TypeScript, Vitest, testes ponta a ponta no Docker Compose, `dotnet format`, `dotnet test`, publish Native AOT sem avisos, pip-audit e npm audit, além de CodeQL, gitleaks e Trivy.
- Fidelidade de imagem medida por SSIM entre a imagem de referência e os quadros entregues à câmera. Deu 0,984 no teste ponta a ponta da 0.10.0, com mínimo exigido de 0,98.
- Desempenho medido em reuniões reais. Em 1080p30, p95 de 11,5 ms por quadro com 29,7 fps entregues. Em 2160p30, p95 de 30,5 ms com 28,9 fps. Decodificar um vídeo 4K da biblioteca na placa de vídeo baixou o uso de 198,9% para 51,6% de um núcleo ([spec v0.10.0](docs/specs/spec-v0.10.0.md)).
- Reunião de 44 minutos no novo Teams com o celular ao vivo em 1920x1080, média de 29,9 fps e 10% de CPU do agente ([spec v0.5.0](docs/specs/spec-v0.5.0.md)).

## Roteiro
| Versão | Nome | Situação |
|---|---|---|
| 0.1.0 | Fundação | Entregue |
| 0.2.0 | Captura no celular | Entregue |
| 0.3.0 | Pareamento e WebRTC | Entregue |
| 0.4.0 | Câmera virtual | Entregue |
| 0.5.0 | Câmera nativa do Windows | Entregue |
| 0.6.0 | Fidelidade de imagem | Entregue |
| 0.7.0 | Resolução e fps | Entregue |
| 0.8.0 | Console | Entregue |
| 0.9.0 | Vídeo como câmera | Entregue |
| 0.10.0 | Desempenho | Entregue |
| 1.0.0 | App Windows | Entregue |
| 1.1.0 | Zoom, enquadramento e gravação | Planejada |
| 1.2.0 | Persistência | Planejada |
| 1.3.0 | Robustez | Planejada |
| 1.4.0 | Polimento do front | Planejada |
| 1.5.0 | Engenharia e observabilidade | Planejada |

## Licença
MIT. Feito por Gustavo Queiroz Mateus, [LinkedIn](https://www.linkedin.com/in/gustavo-queiroz-mateus-935255283/).
