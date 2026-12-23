# Referências públicas

Origem de cada tecnologia, técnica, algoritmo, modelo, dataset e mídia de terceiros usada no projeto, conforme a seção 17 do `AGENTS.md`. Uma linha entra junto com a spec ou a ADR que passa a usar o item, nunca depois.

| Item | Onde é usado | Referência pública | Licença | Consultado em |
|---|---|---|---|---|
| aiortc | agente, WebRTC, ADR 0002 | https://github.com/aiortc/aiortc | BSD-3-Clause | 2026-12-23 |
| PyAV | agente, vídeo, ADR 0002 | https://github.com/PyAV-Org/PyAV | BSD-3-Clause | 2026-12-23 |
| FFmpeg, incluído no PyAV | agente, decodificação, ADR 0018 | https://ffmpeg.org/legal.html | LGPL ou GPL, conforme a compilação | 2026-12-23 |
| FastAPI | agente, API | https://github.com/fastapi/fastapi | MIT | 2026-12-23 |
| Uvicorn | agente, servidor HTTP | https://github.com/Kludex/uvicorn | BSD-3-Clause | 2026-12-23 |
| Pydantic Settings | agente, configuração | https://github.com/pydantic/pydantic-settings | MIT | 2026-12-23 |
| cryptography | agente, certificado, ADR 0004 | https://github.com/pyca/cryptography | Apache-2.0 ou BSD-3-Clause | 2026-12-23 |
| NumPy | agente, quadros | https://github.com/numpy/numpy | BSD-3-Clause | 2026-12-23 |
| Pillow | agente, imagens | https://github.com/python-pillow/Pillow | MIT-CMU | 2026-12-23 |
| psutil | agente, métricas do processo | https://github.com/giampaolo/psutil | BSD-3-Clause | 2026-12-23 |
| pyvirtualcam | agente, câmera alternativa, ADR 0005 | https://github.com/letmaik/pyvirtualcam | GPL-2.0 | 2026-12-23 |
| Segno | agente, QR code, ADR 0009 | https://github.com/heuer/segno | BSD-3-Clause | 2026-12-23 |
| SQLite | agente, banco local, ADR 0006 | https://www.sqlite.org/copyright.html | Domínio público | 2026-12-23 |
| PyInstaller | empacotamento do agente, ADR 0008 | https://github.com/pyinstaller/pyinstaller | GPL-2.0-or-later, com exceção para o app gerado | 2026-12-23 |
| uv | ambiente do agente | https://github.com/astral-sh/uv | Apache-2.0 ou MIT | 2026-12-23 |
| Ruff | lint e formatação do agente | https://github.com/astral-sh/ruff | MIT | 2026-12-23 |
| Pyright | tipos do agente | https://github.com/microsoft/pyright | MIT | 2026-12-23 |
| pytest e pytest-asyncio | testes do agente | https://github.com/pytest-dev/pytest | MIT e Apache-2.0 | 2026-12-23 |
| HTTPX | testes do agente | https://github.com/encode/httpx | BSD-3-Clause | 2026-12-23 |
| React | web, ADR 0007 | https://github.com/react/react | MIT | 2026-12-23 |
| Vite | web, build | https://github.com/vitejs/vite | MIT | 2026-12-23 |
| TypeScript | web | https://github.com/microsoft/TypeScript | Apache-2.0 | 2026-12-23 |
| Sass Embedded | web, estilos | https://github.com/sass/embedded-host-node | MIT | 2026-12-23 |
| Lucide | ícones do web e do app | https://github.com/lucide-icons/lucide | ISC | 2026-12-23 |
| ESLint e typescript-eslint | web, lint | https://github.com/typescript-eslint/typescript-eslint | MIT | 2026-12-23 |
| Prettier | web, formatação | https://github.com/prettier/prettier | MIT | 2026-12-23 |
| Vitest | web, testes | https://github.com/vitest-dev/vitest | MIT | 2026-12-23 |
| Playwright | testes ponta a ponta | https://github.com/microsoft/playwright | Apache-2.0 | 2026-12-23 |
| .NET e Native AOT | câmera nativa e app, ADR 0011 e 0022 | https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/ | MIT | 2026-12-23 |
| COM gerado em compilação | câmera nativa, ADR 0011 | https://learn.microsoft.com/en-us/dotnet/standard/native-interop/comwrappers-source-generation | Documentação pública | 2026-12-23 |
| CsWin32 | câmera nativa e app | https://github.com/microsoft/CsWin32 | MIT | 2026-12-23 |
| Avalonia | app, ADR 0025 | https://github.com/AvaloniaUI/Avalonia | MIT | 2026-12-23 |
| Fonte Inter | app, `app/src/Wcam.App/Assets/Fonts` | https://github.com/rsms/inter | OFL-1.1 | 2026-12-23 |
| xUnit | testes da câmera nativa e do app | https://github.com/xunit/xunit | Apache-2.0 | 2026-12-23 |
| Inno Setup | instalador | https://jrsoftware.org/files/is/license.txt | Inno Setup License | 2026-12-23 |
| Câmera virtual do Media Foundation | câmera nativa, ADR 0011 | https://learn.microsoft.com/en-us/windows/win32/api/mfvirtualcamera/nf-mfvirtualcamera-mfcreatevirtualcamera | Documentação pública | 2026-12-23 |
| Formatos YUV de 8 bits, como o NV12 | câmera nativa e canal de quadros, ADR 0012 | https://learn.microsoft.com/en-us/windows/win32/medfound/recommended-8-bit-yuv-formats-for-video-rendering | Documentação pública | 2026-12-23 |
| WebRTC | vídeo do celular ao PC, ADR 0003 | https://www.w3.org/TR/webrtc/ | Especificação pública | 2026-12-23 |
| Segurança do WebRTC | código de confirmação, ADR 0010 | https://www.rfc-editor.org/rfc/rfc8827 | Especificação pública | 2026-12-23 |
| DTLS-SRTP | código de confirmação, ADR 0010 | https://www.rfc-editor.org/rfc/rfc5763 | Especificação pública | 2026-12-23 |
| DataChannel | controles do celular | https://www.rfc-editor.org/rfc/rfc8831 | Especificação pública | 2026-12-23 |
| Media Capture and Streams | captura no celular, ADR 0004 | https://www.w3.org/TR/mediacapture-streams/ | Especificação pública | 2026-12-23 |
| Screen Wake Lock | tela do celular acesa | https://www.w3.org/TR/screen-wake-lock/ | Especificação pública | 2026-12-23 |
| Server-Sent Events | estado do console | https://html.spec.whatwg.org/multipage/server-sent-events.html | Especificação pública | 2026-12-23 |
| H.264 | codec do celular, ADR 0014 | https://www.itu.int/rec/T-REC-H.264 | Especificação pública | 2026-12-23 |
| SSIM | medida de fidelidade do CA-2 | https://doi.org/10.1109/TIP.2003.819861 | Artigo público | 2026-12-23 |
| gitleaks | hooks de git e CI | https://github.com/gitleaks/gitleaks | MIT | 2026-12-23 |
| Trivy | CI | https://github.com/aquasecurity/trivy | Apache-2.0 | 2026-12-23 |
| CodeQL Action | CI | https://github.com/github/codeql-action | MIT | 2026-12-23 |
| Renovate | atualização de dependências | https://github.com/renovatebot/renovate | AGPL-3.0 | 2026-12-23 |

## Origem a confirmar pelo autor
- Fotos `mesa.jpg`, `reuniao.jpg` e `sala.jpg`, em `docs/capturas/v1.0.0-linha-do-tempo/`, e `previa.jpg`, em `docs/capturas/v1.0.0-direcoes/`. O repositório não registra a fonte nem a licença delas.
