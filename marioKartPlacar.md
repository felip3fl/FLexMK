# placar do mario kart 

- preciso de uma aplicação que, com base no print ou em uma foto, mostre o placar do vencedor na tela
- No print ou foto, quando há 4º jogadores, não irá mostrar quantas vezes os jogadores chegaram em 4º. Use a 'Logica do Placar' para saber quantas vezes um jogador chegou em 4º
- Todas as fotos enviadas, armazene em um banco de dados local para manter o historico
- Os personagens do jogo, podem receber apelidos, para que o jogador que selecionou ele possa ser identificado
- A tela terá a opção de exibir o placar de partidas anteriores.
- Faça a importação dos dados da planilha: Mario Kart 64.xlsx. Como não há o personagem que foi selecionado, coloque como personagem não identificado.
- Essa aplicação não pode ir para internet para realizar nenhuma operação
- Caso a foto esteja muito ruim de extrair as informações, peça para tirar uma novo foto.
- Considere que o formato da foto ou print pode vim dessas extensões:
  - heic
  - jpge/jpg
  - png

## Logica do Placar

- na pasta Material, há um excel onde pode ser encontrado a logica de calculo do placar


## Arquitetura

- Usar C#
- WinUI3
- dot.net 11
- SQLite


## Estratégia de implementação 

- Utilizar código assíncrono quando aplicável
- Seguir separação de responsabilidades
- Manter nomes consistentes