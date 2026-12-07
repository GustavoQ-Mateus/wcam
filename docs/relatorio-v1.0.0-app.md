# Relatório v1.0.0, sessão app

Em andamento. Este arquivo é completado no fechamento da sessão, com cada critério de aceite tocado, o que foi medido e o que não foi verificado.

## Pendências antes de fechar a versão

- Leitura dos trechos da linha do tempo por leitor de tela, um a um, com nome e duração, e troca da seleção pelo teclado. Hoje a faixa é desenhada num controle só e o leitor de tela lê apenas "Linha do tempo"; pausar, dividir, excluir e mover o cursor já funcionam pelo teclado. Pedido do orquestrador em 2026-12-06.
- Medição com o celular real, o agente real e o Meet aberto: prévia em 1080p30 e 2160p30 e o fluxo da tela principal. Fica para quando o usuário puder.
- Atalho de teclado padrão: passou a Win + Ctrl + W por decisão do usuário (2026-12-06), porque Win + Alt + W já era registrado por outro programa nesta máquina. Quem já tem `app.json` guardado continua com o atalho que estava salvo. Se a combinação estiver ocupada, o app mostra app.hotkey_taken e não registra por cima; a troca pelo menu Ajustes funciona.
- Prévia no computador (Ajustes): medida no executável AOT em 1080p30, média de 30 s por caso, com o app sem prévia aberta em 0,2 a 1,6% de um núcleo. Janela: 11,9% com todos os quadros e 10,3% com metade. Prévia flutuante: 9,7% e 7,9%. Miniatura do painel do atalho: 12,5% e 9,9%. A metade dos quadros economiza de 1,6 a 2,6 pontos porque só corta a cópia e o desenho do quadro; o resto vem do laço que acorda a cada atualização da tela para procurar quadro novo (6 a 8% medidos sem nenhum quadro chegando). Caminho de textura D3D11 continua adiado para a 2.0.0.
- Painel do atalho sem navegação por teclado, porque não recebe foco; o painel da bandeja e a janela principal têm os mesmos controles pelo teclado.
- Fechar o painel da bandeja ao clicar fora depende do foco que o Windows dá ao clicar no ícone da bandeja; verificado só por mensagem simulada, falta o clique real.
