# Desktop Glow

Um instalador só para doze apps que deixam o Windows com a cara da ilha (até a 1.2.2 se chamava Pacote Windows
Bonito). Site: [desktopglow.com](https://desktopglow.com).

| App | O que é |
|---|---|
| [Ilha](https://github.com/FelipeWASD83/ilha) (Island) | A Dynamic Island do iPhone no topo da tela: música, placar do jogo ao vivo, timer, clima, foco e avisos |
| [Orla](https://github.com/FelipeWASD83/orla) | Uma assistente de IA num vidro líquido por cima de tudo: aperte Ctrl + Alt + J, fale ou escreva, e ela responde ou faz (com a sua chave do Claude ou da OpenAI) |
| [Leme](https://github.com/FelipeWASD83/leme) | Uma central de controle em vidro líquido: passe o mouse no canto de cima, à direita, e mexa no som, no brilho, nas conexões e nos outros apps do pacote |
| [Soleira](https://github.com/FelipeWASD83/soleira) | Veste a barra de tarefas do Windows 11: transparente, fosca, em ilhas ou numa doca de vidro líquido, um estilo por monitor. **Vem desligada** (ver abaixo) |
| [Relógio Mond](https://github.com/FelipeWASD83/relogio-mond) (Mond Clock) | Dia, data, hora, clima e a música tocando com as barras do som, no meio da área de trabalho |
| [Fundo Vivo](https://github.com/FelipeWASD83/fundo-vivo) (Living Wallpaper) | Papel de parede animado e leve, um por monitor (vídeo, imagem, página web e dez fundos próprios) |
| [Cursores da Ilha](https://github.com/FelipeWASD83/ilha-cursors) (Island Cursors) | Ponteiros preto ou branco, com contorno, que se transformam um no outro |
| [Central de Periféricos](https://github.com/FelipeWASD83/gear-hub) (Gear Hub) | Teclado, mouse, headset, memória, controles e webcam de marcas diferentes, configurados num lugar só e no visual da ilha |
| [Acervo](https://github.com/FelipeWASD83/acervo) | Os jogos da Steam, da Epic e do Xbox numa estante só, com as horas jogadas |
| [Lume](https://github.com/FelipeWASD83/lume) | O que qualquer app toca, com capa, espectro e a luz da capa em volta |
| [Afinador](https://github.com/FelipeWASD83/afinador) | Deixa o Windows mais leve para jogar, item por item, com desfazer |
| [Emojis da Ilha](https://github.com/FelipeWASD83/ilha-emoji) (Island Emoji) | Troca os emojis do Windows pelos do Twemoji |

## Como usar

Baixe o `DesktopGlow-Setup.exe` (no site ou nas [releases](https://github.com/FelipeWASD83/desktop-glow/releases/latest)),
abra e siga as telas. Elas seguem o idioma do Windows (português ou inglês); em inglês os apps aparecem com os nomes em
inglês, inclusive nos atalhos.

1. **O que instalar:** clique nos cartões para ligar ou desligar cada app.
2. **Do seu jeito:** abrir com o Windows, ilha flutuando ou colada no topo, relógio em 24 h ou 12 h, clima e a
   cidade dele, esquema de cursor (preto, branco ou só deixar na lista de Ponteiros). A Central de Periféricos, se
   abrir com o Windows, começa escondida na bandeja; a Orla espera escondida pelo atalho, e o Leme, pelo canto da tela ou por Ctrl + Alt + X.
3. **Últimos detalhes:** atalhos no Menu Iniciar e na área de trabalho, abrir os apps ao terminar, idioma dos
   apps. Se faltar alguma coisa no PC (.NET 10, Python, WebView2, Visual C++), o setup avisa e instala pelo winget.
4. **Instalar.** Enquanto instala (e depois, na tela de "Tudo pronto"), passa um vídeo curto de cada app escolhido,
   mudo; o botão no canto do vídeo liga o som.

Tudo é instalado só para o seu usuário, sem pedir administrador (só o instalador do .NET ou do Python, se precisar,
pode pedir). Os apps vão para `%LOCALAPPDATA%\Programs` e os cursores para `%USERPROFILE%\.ilha-cursors`.

Rodar o setup de novo atualiza o que já está instalado e começa das escolhas que já estavam no PC.

## A Soleira vem desligada

É a única. Para vestir a barra de tarefas, uma parte pequena dela roda dentro do Explorer, o programa do Windows que desenha a
barra, e só esconde o fundo dela. Nenhum arquivo do Windows muda, mas uma atualização grande do Windows pode fazer a barra piscar
ou o Explorer reiniciar (se ele cair duas vezes, ela se desliga sozinha). A tecla Windows passa a abrir o Menu Iniciar dela, o que
dá para desligar na janela dela. Para ter a barra do Windows de volta:
**Ctrl + Alt + Shift + B**, ou "Devolver a barra do Windows" no Menu Iniciar, ou desinstalar.

## Desinstalar

**Configurações > Aplicativos > Desktop Glow > Desinstalar.** Dá para escolher o que tirar. Os ponteiros
voltam a ser os de antes, e as configurações de cada app ficam guardadas caso você instale de novo. Para a Orla, uma opção
apaga também as chaves, o histórico e os ajustes dela.

## Precisa de

- Windows 10 ou 11, 64 bits.
- Para o relógio: Python 3.10 ou mais novo (o setup instala o 3.13 se não tiver).
- Para a ilha, o relógio, o Fundo Vivo e a Central de Periféricos: .NET 10 Desktop Runtime (o setup instala se não tiver).
- A Central de Periféricos é feita para o Windows 11 (22H2 ou mais novo), e a Soleira só funciona no Windows 11.

**Smart App Control:** o setup não é assinado. Com o Smart App Control ligado, o Windows pode recusar abrir ele.

## Gerar o setup

```powershell
powershell -ExecutionPolicy Bypass -File ferramentas\build.ps1
```

Junta os doze apps pelo pacote de release de cada um, feito pelo script das pastas vizinhas (`ilha`, `orla`, `leme`, `soleira`, `relogio-mond`,
`fundo-vivo`, `ilha-cursors`, `gear-hub`, `acervo`, `lume`, `afinador` e `ilha-emoji`), compila a janela e gera `dist\DesktopGlow-Setup.exe` com o
`SHA256.txt`. Precisa do .NET SDK 10 e do Python com Pillow. Detalhes em `CLAUDE.md`.

## Vídeos e site

Os vídeos de propaganda (TikTok e YouTube) e os que o setup toca são feitos em código, com Remotion, na pasta
[`video/`](video/CLAUDE.md), narrados em inglês e em português. O site de [desktopglow.com](https://desktopglow.com) fica em
outro repositório.

## Licença

MIT. Cada app tem a licença dele; a fonte Quicksand é OFL (`src/Setup/Fonts/OFL.txt`).
