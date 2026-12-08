# Solução de problemas

Guia para quem instalou o WCam (versão 1.0.0). Cada item diz o que aparece, por que acontece e o que fazer.

## O celular não abre a página do QR code
- **Celular e PC em redes diferentes.** O WCam só aceita celular na mesma rede e na mesma sub-rede do PC. Rede de convidados, Wi-Fi com isolamento de aparelhos e dados móveis não funcionam. Conecte os dois no mesmo Wi-Fi.
- **Rede marcada como pública no Windows.** A regra de firewall do WCam só libera a porta do celular em rede privada. Em Configurações > Rede e Internet > Wi-Fi > propriedades da rede, escolha **Rede privada**.
- **QR code vencido.** Cada QR vale por 2 minutos, e o app mostra um novo sozinho. Leia o QR que está na tela agora.
- **Muitas tentativas.** Depois de 5 tentativas erradas em 1 minuto, o celular fica bloqueado por 10 minutos. Espere e leia um QR novo.

## O navegador do celular avisa que a conexão não é privada
O WCam usa um certificado próprio, gerado no seu PC, porque a página só existe dentro da sua rede. O aviso é esperado na primeira vez. Toque para ver os detalhes e continue para o endereço. O vídeo nunca sai da sua rede.

## A câmera "WCam" não aparece no app da reunião
- Feche e abra de novo o app da reunião depois de instalar o WCam. Alguns apps só listam as câmeras ao abrir.
- A câmera nativa precisa do Windows 11. Em versões mais antigas, o WCam usa a câmera virtual do OBS, se ela estiver instalada.
- Se o app do WCam disser que a câmera não está disponível, desinstale e instale de novo o WCam. A instalação registra a câmera.

## A câmera está ocupada ou mostra a imagem de espera
- A imagem de espera aparece enquanto nenhum celular está conectado. Leia o QR code com o celular.
- Se outro app estiver usando a câmera "WCam" de um jeito exclusivo, feche esse app e tente de novo.

## A imagem ficou parada depois de sair do navegador no celular
Quando o celular sai do navegador, o sistema do celular congela a página, e a conexão cai em uns 30 segundos. O WCam mantém a última imagem na câmera para a reunião não ver uma tela preta. O app mostra essa imagem ao lado do QR code, com o botão **Parar**.
- Para voltar, leia o QR code de novo com o celular. A imagem nova substitui a última.
- Para tirar a imagem da reunião, toque em **Parar**.
- Mantenha o navegador do celular aberto e na frente durante a reunião. A tela do celular fica acesa sozinha enquanto a página está aberta.

## A imagem trava ou perde fluidez em 4K
O 1080p30 é garantido. O 2160p30 é melhor esforço e depende do processador e da placa de vídeo do PC e do Wi-Fi. Se travar, escolha 1080p30 no app ou no celular.

## O app gasta processador demais
A prévia na janela, no painel e na prévia flutuante custa processador. Em Ajustes, troque **Prévia no computador** para metade dos quadros ou feche as prévias que não estiver usando. A câmera da reunião continua com todos os quadros.

## Os painéis do WCam aparecem quando compartilho a tela
O ajuste **Esconder em prints e compartilhamento** vem ligado e esconde o atalho na tela, o painel da bandeja e a prévia flutuante. Confira em Ajustes se ele está ligado.

## O WCam não abre ou já está aberto
Só um WCam roda por vez. Se ele estiver na bandeja, clique no ícone. Fechar a janela deixa o WCam na bandeja; para sair de vez, use **Sair** no menu da bandeja.

## Onde ficam os registros
- Registros do WCam: `%LOCALAPPDATA%\wcam\logs`.
- Registros da câmera: `C:\ProgramData\WCam\logs`.

Os registros não guardam vídeo, imagem nem o código do QR. Para relatar um problema, abra uma issue no GitHub e anexe os registros.

## Desinstalar
Em Configurações > Aplicativos, desinstale o WCam. A desinstalação remove o app, a câmera, a regra de firewall e o início com o Windows, e pergunta se deve apagar os seus dados (ajustes, certificado e vídeos da biblioteca, em `%LOCALAPPDATA%\wcam`).
