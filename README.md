**English** | [Português](README.pt-BR.md)

# WCam

Turns your phone camera into a wireless webcam for your Windows PC, usable in Meet, Teams, Zoom and any other app.

[![ci](https://github.com/GustavoQ-Mateus/wcam/actions/workflows/ci.yml/badge.svg)](https://github.com/GustavoQ-Mateus/wcam/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![Release](https://img.shields.io/github/v/tag/GustavoQ-Mateus/wcam?label=release)](https://github.com/GustavoQ-Mateus/wcam/tags)

## Why it exists
A phone camera is usually much better than a laptop webcam, but the usual ways to use it need an app on the phone, a cable or an account in someone else's cloud. WCam needs none of that: the phone only opens a page in its browser by scanning a QR code on the same Wi-Fi, and the video never leaves your network.

## What it does today
- Pairing by QR code shown on the PC, with a confirmation code compared on both screens before any video is sent.
- Live video from the phone browser to the PC over WebRTC (H.264), with no app installed on the phone.
- A native Windows virtual camera called "WCam", built on Media Foundation, that apps see as a regular webcam.
- Resolution and frame rate chosen by the user among what the phone delivers and the PC sustains, from 1080p30 up to 2160p30 as best effort.
- A Windows app built with Avalonia: a main window with the QR code, connection state, preview, controls (pause, mirror, switch camera, disconnect) and the video library, a tray icon with a quick panel, an on screen shortcut (Win + Ctrl + W by default) and a floating preview.
- Settings chosen by the user: mirror, hide the WCam panels from screenshots and screen sharing, dim the preview when paused, and preview every frame or half of them to save CPU.
- When the phone drops without being disconnected, the camera keeps its last image instead of going blank, and the app shows what the camera is still sending next to the QR code, with a button to stop it.
- An installer that registers the camera, adds a firewall rule limited to the private network and removes everything on uninstall.
- A browser console at `http://127.0.0.1:8080/` with the same controls, kept for development.
- Videos from the PC as the camera source, edited on a timeline (order, trim, split) and played in a loop.
- Hardware video decoding for library videos, in a separate process, with automatic fallback to software.

## Demo
[![WCam 1.0.0 demo](docs/midia/wcam-v1.0.0-demo-en-capa.png)](docs/midia/wcam-v1.0.0-demo-en.mp4)

Click the image to watch the 1.0.0 demo ([`docs/midia/wcam-v1.0.0-demo-en.mp4`](docs/midia/wcam-v1.0.0-demo-en.mp4)).

## Getting started
**Install:** download `WCam-1.0.0-setup.exe` from the [releases page](https://github.com/GustavoQ-Mateus/wcam/releases) and run it. It asks for administrator permission once. Open WCam, scan the QR code with the phone on the same Wi-Fi, confirm the code shown on both screens and pick "WCam" as the camera in your meeting app. If something does not work, see the [troubleshooting guide](docs/solucao-de-problemas.md).

**From source.** Requirements: Windows 11, Python 3.13 with [uv](https://docs.astral.sh/uv/), Node 24, .NET 10 SDK, and phone and PC on the same Wi-Fi.

```bash
cd web && npm ci && npm run build
cd ../vcam && dotnet publish src/Wcam.VirtualCamera -r win-x64 -c Release
# once, in an administrator terminal: scripts/register-vcam.ps1
cd ../agent && uv sync
cd ../app && dotnet publish src/Wcam.App -r win-x64 -c Release
```

Run the published `WCam.exe`. From the repository it starts the agent with `uv run wcam`; set `WCAM_UV` to the full path of `uv` if it is not on the `PATH`. The agent alone also runs with `uv run wcam`, with the browser console at `http://127.0.0.1:8080/`.

Docker environment for development and CI (headless agent with a fake camera, web in dev mode and end to end tests):

```bash
docker compose up
docker compose --profile e2e up --build --exit-code-from e2e
```

**Configuration:** optional `WCAM_*` environment variables (ports, virtual camera backend, hardware decoding, data directory), documented in [`docs/contrato.md`](docs/contrato.md). The TLS certificate and local data live in `%LOCALAPPDATA%\wcam`, never in the repository.

## Architecture
```mermaid
flowchart LR
  user([User])
  subgraph phone[Phone]
    cam["/cam page in the browser"]
  end
  subgraph pc[Windows PC]
    app["WCam app, C#<br/>Avalonia, tray and shortcut"]
    console["Console / in the browser<br/>development"]
    agent["Agent, Python<br/>FastAPI, aiortc, PyAV"]
    decoder["Decoder process<br/>hardware video decoding"]
    vcam["WCam virtual camera, C#<br/>Media Foundation media source"]
    apps["Meet, Teams, Zoom, OBS"]
  end
  user --> cam
  user --> app
  app -- "starts as a child process<br/>HTTP and SSE 127.0.0.1:8080" --> agent
  vcam -. "same frames for the previews" .-> app
  cam -- "HTTPS :8443 on the LAN<br/>WebRTC video and DataChannel" --> agent
  console -- "HTTP and SSE<br/>127.0.0.1:8080" --> agent
  agent <--> decoder
  agent -- "frames in shared memory<br/>Local\WCamFrames" --> vcam
  vcam -- "Windows Camera Frame Server" --> apps
```
The WCam app starts the agent as a child process, talks to it over the local API and draws its previews from the same shared memory frames the camera uses. The agent serves both web surfaces: the phone page on the LAN over HTTPS with a self signed certificate, and the console only on localhost. After pairing, the phone sends video over WebRTC and controls over the DataChannel; the console follows the state in real time over SSE. The agent decodes the video, keeps the original size and color, and publishes NV12 frames to a shared memory section that the native media source, loaded by the Windows Camera Frame Server, hands to any app.

## Technical decisions
| Decision | Why | ADR |
|---|---|---|
| Monorepo with agent, web and native camera | One version and one CI for parts that change together | [0001](docs/adr/0001-monorepo.md) |
| Python agent with aiortc | WebRTC, video and the API in one local process | [0002](docs/adr/0002-agente-python-aiortc.md) |
| Single offer HTTP signaling, no STUN or TURN | Phone and PC are always on the same network | [0003](docs/adr/0003-webrtc-sinalizacao-http.md) |
| Self signed HTTPS on the LAN, console only on localhost | The phone browser needs HTTPS for the camera, the console never leaves the PC | [0004](docs/adr/0004-https-lan-console-localhost.md) |
| Authorization only by QR on the same subnet | No accounts: single use token in the URL fragment, stored as a hash | [0009](docs/adr/0009-autorizacao-qr-mesma-rede.md) |
| Confirmation code on both screens | Blocks a fake PC on the same network | [0010](docs/adr/0010-codigo-de-confirmacao.md) |
| Native camera on Media Foundation in C# Native AOT | Works in every app without the OBS driver | [0011](docs/adr/0011-camera-nativa-media-foundation.md) |
| H.264 kept as the codec | Measured against the alternatives in quality, CPU and phone heat | [0014](docs/adr/0014-codec-h264.md) |
| Hardware decoding in a separate process | Keeps the event loop and the GIL free | [0018](docs/adr/0018-decodificacao-na-placa-em-processo-separado.md) |
| 4K live as best effort | 1080p30 is guaranteed, 2160p30 depends on the PC | [0021](docs/adr/0021-4k-ao-vivo-como-melhor-esforco.md) |
| Windows app in C# with the agent as a child process | One app with tray and installer, with the agent tied to its lifetime | [0022](docs/adr/0022-app-windows-em-csharp.md) |
| App interface in Avalonia | Its own visual identity, Native AOT, and the same code ready for Linux and macOS | [0025](docs/adr/0025-interface-do-app-em-avalonia.md) |

## Stack
| Layer | Technologies |
|---|---|
| Agent | Python 3.13, uv, FastAPI, uvicorn, aiortc, PyAV, numpy, Pydantic Settings |
| Web | React 19, Vite 8, TypeScript 6, SCSS, Vitest 5, Playwright 1.64 |
| Virtual camera | C# on .NET 10, Native AOT, CsWin32, Media Foundation, xUnit |
| Windows app | C# on .NET 10, Native AOT, Avalonia 12, CsWin32, xUnit |
| Installer | Inno Setup 6 |
| Development and CI | Docker Compose, GitHub Actions, Renovate |

## Quality
- Preview cost in the 1.0.0 app at 1080p30: 11.8% of a core for the main window with every frame and 9.2% with half of them; 0.9% with no preview open ([spec v1.0.0](docs/specs/spec-v1.0.0.md)).
- Tests at the 0.10.0 release: 571 pytest tests, 217 Vitest tests and 33 Playwright end to end tests, all green ([spec v0.10.0](docs/specs/spec-v0.10.0.md)).
- CI on every pull request: ruff, pyright strict, pytest on Ubuntu and Windows, ESLint, TypeScript build, Vitest, end to end tests in Docker Compose, `dotnet format`, `dotnet test` and Native AOT publish without warnings, pip-audit and npm audit, plus CodeQL, gitleaks and Trivy.
- Image fidelity measured by SSIM between the reference image and the frames delivered to the camera: 0.984 in the end to end test of 0.10.0, with 0.98 as the minimum.
- Performance measured in real meetings: in 1080p30, p95 of 11.5 ms per frame with 29.7 fps delivered; in 2160p30, p95 of 30.5 ms with 28.9 fps. Decoding a 4K library video on the GPU cut CPU from 198.9% to 51.6% of a core ([spec v0.10.0](docs/specs/spec-v0.10.0.md)).
- A 44 minute meeting in the new Teams with the phone live at 1920x1080, 29.9 fps on average and 10% agent CPU ([spec v0.5.0](docs/specs/spec-v0.5.0.md)).

## Roadmap
| Version | Name | Status |
|---|---|---|
| 0.1.0 | Foundation | Delivered |
| 0.2.0 | Phone capture | Delivered |
| 0.3.0 | Pairing and WebRTC | Delivered |
| 0.4.0 | Virtual camera | Delivered |
| 0.5.0 | Native Windows camera | Delivered |
| 0.6.0 | Image fidelity | Delivered |
| 0.7.0 | Resolution and fps | Delivered |
| 0.8.0 | Console | Delivered |
| 0.9.0 | Video as camera | Delivered |
| 0.10.0 | Performance | Delivered |
| 1.0.0 | Windows app | Delivered |
| 1.1.0 | Zoom, framing and recording | Planned |
| 1.2.0 | Persistence | Planned |
| 1.3.0 | Robustness | Planned |
| 1.4.0 | Front end polish | Planned |
| 1.5.0 | Engineering and observability | Planned |

## License
MIT. Made by Gustavo Queiroz Mateus, [LinkedIn](https://www.linkedin.com/in/gustavo-queiroz-mateus-935255283/).
