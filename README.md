# Placar local

Abra a solução Placar.sln no Visual Studio e selecione WinUiInterface como projeto de inicialização. Os três projetos ficam em pastas próprias dentro de src. Para compilar pelo terminal, execute dotnet build Placar.sln na raiz do repositório.

Dê dois cliques em `Abrir.cmd` para iniciar. Se o executável estiver ausente, o script recompila o aplicativo offline. Também é possível abrir diretamente o executável em `bin\Debug\net11.0-windows10.0.26100.0\win-x64\Placar.exe`. Para recompilar e abrir, execute Compilar.cmd. A compilação usa o SDK .NET 11 e os pacotes já presentes em %USERPROFILE%\.nuget\packages. Não há fontes remotas configuradas.

Em **Cadastrar jogador**, digite um nome e escolha um personagem preferido, se desejar. Para mudar a preferência, selecione um cadastro existente. O aplicativo também cadastra os nomes do histórico e ignora diferenças entre maiúsculas e minúsculas.

1. Clique em **Abrir foto ou print** e escolha um arquivo local PNG, JPG, JPEG, JPGE ou HEIC. Para HEIC mantenha o FFmpeg instalado no PATH. O reconhecimento usa o OCR do Windows e padrões numéricos e de texto extraídos da foto fornecida.
2. Confira a prévia. Se necessário, ajuste o número de jogadores, os personagens e as contagens. A seleção de jogador é opcional. Mantenha o nome da coluna (Jogador 1, Jogador 2 etc.) ou escolha um jogador cadastrado, sem repetir. Se o personagem estiver como **Não identificado**, a seleção sugere o preferido. Você pode alterar o personagem da partida sem mudar o cadastro. Com dois jogadores, a terceira colocação é ignorada.
3. Clique em **Salvar placar**. O total de corridas é a soma dos primeiros lugares. O quarto lugar corresponde às corridas restantes de cada jogador. Os pesos são 9, 6, 3 e 1. Empates são exibidos.
4. Selecione uma partida no histórico para consultar o resultado ou retomar uma foto pendente. As fotos são guardadas mesmo antes de confirmar a leitura. As abas da planilha original são importadas uma vez por nome e exibidas sem converter as datas.

Ao importar uma foto, o Placar procura a data no nome do arquivo, como em `20261225_181408.heic`, `25-12-2026.jpg` ou `25 de dezembro de 2026.png`. Em caso de ambiguidade, o dia vem antes do mês. Se o nome tiver apenas a data, o histórico omite o horário. Sem data válida no nome, o Placar usa a data de captura informada pelo Windows ou, se indisponível, a última modificação do arquivo.

O leitor procura as três linhas de colocações da tela VS Match Ranking. A leitura é aproximada, especialmente com outros enquadramentos, reflexos, quatro jogadores ou números diferentes dos da amostra. Se os totais não fecharem, fotografe de frente com todas as colunas visíveis ou corrija os campos.

O histórico deste projeto fica em Dados\placar.db. Faça backup com o aplicativo fechado. Se a pasta compilada for copiada para fora do projeto, o aplicativo usa %LOCALAPPDATA%\PlacarKart. Mantenha a pasta Material da saída, patterns.bin e as bibliotecas junto ao executável.

Para testar na raiz do projeto, execute no PowerShell:

```powershell
& .\bin\Debug\net11.0-windows10.0.26100.0\win-x64\Placar.exe --test | Out-Null
Get-Content test.log
```

O teste usa banco temporário, a planilha e a foto de exemplo. O resultado esperado é OK.


