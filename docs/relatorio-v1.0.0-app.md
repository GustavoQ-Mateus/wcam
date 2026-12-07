# Relatório v1.0.0, sessão app

Em andamento. Este arquivo é completado no fechamento da sessão, com cada critério de aceite tocado, o que foi medido e o que não foi verificado.

## Pendências antes de fechar a versão

- Leitura dos trechos da linha do tempo por leitor de tela, um a um, com nome e duração, e troca da seleção pelo teclado. Hoje a faixa é desenhada num controle só e o leitor de tela lê apenas "Linha do tempo"; pausar, dividir, excluir e mover o cursor já funcionam pelo teclado. Pedido do orquestrador em 2026-12-06.
- Medição com o celular real, o agente real e o Meet aberto: prévia em 1080p30 e 2160p30 e o fluxo da tela principal. Fica para quando o usuário puder.
- Atalho de teclado padrão Win + Alt + W: nesta máquina outro programa já registra essa combinação (RegisterHotKey devolve 1409 com o WCam fechado). O app mostra app.hotkey_taken e não registra por cima, como pedido; a troca pelo menu Ajustes funciona.
- Prévia flutuante e miniatura dos painéis: 11,5% de um núcleo no executável AOT em 1080p30, contra 0,3 a 0,6% com ela fechada. A causa é a mesma da prévia da janela (cópia e envio do quadro inteiro por quadro); caminho de textura D3D11 adiado para a 2.0.0.
- Painel do atalho sem navegação por teclado, porque não recebe foco; o painel da bandeja e a janela principal têm os mesmos controles pelo teclado.
- Fechar o painel da bandeja ao clicar fora depende do foco que o Windows dá ao clicar no ícone da bandeja; verificado só por mensagem simulada, falta o clique real.
