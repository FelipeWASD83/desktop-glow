# CLAUDE.md: desktop-glow

**Desktop Glow** (até a 1.2.2, "Pacote Windows Bonito"; nome escolhido por ele em 03/11/2026, domínio desktopglow.com):
instalador único da `ilha`, do `relogio-mond`, do `fundo-vivo`, do `ilha-cursors`, desde a 1.5.0 do `gear-hub` e,
desde a 1.6.0, do `acervo` e do `lume` e, desde a 1.7.0, do `afinador` e do `ilha-emoji` e, desde a 1.8.0, da `orla`, que ficou com o chat de IA da ilha, e, desde a 1.9.0, do `leme` e, desde a 1.10.0, da `soleira`, a única que vem desmarcada (pedido do Felipe em
02/11/2026: "exe de setup, muitas opções, bonitinho estilo ilha com fundo preto e bordas arredondadas"; o Gear Hub
entrou em 06/11/2026, "coloca ele no pacote", o Acervo e o Lume em 10/12/2026, "do mesmo jeito", e o Afinador e os
Emojis da Ilha em 11/12/2026, "coloca o emoji e o trem de otimizar no desktopglow"). **Repositório público**
(`FelipeWASD83/desktop-glow`, MIT, renomeado de `pacote-windows-bonito`; o GitHub redireciona o nome velho), escolha
dele ao criar. Código e comentários em inglês; README, changelog,
commits e este arquivo em português. Telas em pt e en, seguindo o Windows (`--lang pt|en` força). **Em inglês os apps têm nome em inglês** (pedido dele
em 03/11/2026): Island, Mond Clock, Living Wallpaper, Island Cursors, Gear Hub (em pt "Central de Periféricos"),
inclusive nos atalhos (`Names.ShortcutName`). Acervo, Lume, Afinador, Orla, Leme e Soleira têm o mesmo nome nos dois idiomas (é o que a
interface deles mostra em inglês); os Emojis da Ilha são Island Emoji em inglês.

## Como é feito

- C# WPF .NET 10, **self-contained e single-file** (`src/Setup`): abre num PC sem .NET, porque é ele que instala o
  runtime que os apps precisam. Janela sem moldura, `AllowsTransparency`, cartão preto com cantos de 32 e a sombra numa
  camada separada (efeito no cartão tiraria o ClearType do texto).
- **A pílula do topo** (`Ui/Island.cs`) é a assinatura visual: preta com borda acesa, muda de tamanho por mola
  (`Ui/Spring.cs`, razão de amortecimento ~0,68) e troca o conteúdo com fade e crescimento. Cada tela tem a sua; na
  instalação ela abre com o ícone do app, o que está fazendo e um anel com a porcentagem.
- Fonte Quicksand (a do relógio e do Fundo Vivo 2.1) nos títulos, Segoe UI Variable no resto.
- **Os apps vão colados no fim do exe** (`Core/Payload.cs`): `[exe][zip][tamanho do zip, 8 bytes]["GLOWPAY1"]` (era `PWBPAY01` até a 1.2.2). Os
  bytes antes do zip são exatamente o exe que o `build.ps1` testou no Smart App Control, e é isso que vira o
  `Uninstall.exe` (`WriteExecutable`): o desinstalador tem o hash que já passou. Não mudar o formato do rabicho sem
  mudar o `build.ps1` junto.

## Contratos com os outros projetos (quebram calados se mudarem lá)

- **`Programs\Ilha\imagens` nunca se apaga** (1.10.2, 31/12/2026): ali moram as animações das logos do Claude e do GPT e
  as fotos dos fones, marcas de terceiros que o pacote público não leva (vêm do "Baixar imagens" da ilha ou do
  `instalar.ps1` dela). Até a 1.10.1 o `Extract` esvaziava a pasta inteira e as animações do Claude sumiram do PC dele.
  **No PC dele o setup também troca a ilha dele (com os módulos privados da `local.props`) pela pública:** depois de
  rodar o setup aqui, rodar o `ferramentas\instalar.ps1` da ilha num terminal normal.

- **Pastas:** `%LOCALAPPDATA%\Programs\Ilha` (fixa: o `Inicio.cs` da ilha só grava o Run dessa pasta),
  `...\Programs\RelogioMond`, `...\Programs\FundoVivo`, `%USERPROFILE%\.ilha-cursors` (a do `install.py`),
  `...\Programs\GearHub` (fixa: o Gear Hub só grava o Run quando roda dessa pasta, `Paths.InstallDir` de lá),
  `...\Programs\Acervo\<versão>` (uma pasta por versão, só `acervo.exe` e `acervo-tray.exe`, como o `install.ps1`
  dele; o atualizador assistido de lá conta com isso; reinstalar apaga as outras pastas de versão),
  `...\Programs\Lume` (a pasta do `install.ps1` dele, esvaziada e reenchida; o atualizador troca os arquivos ali),
  `...\Programs\Afinador\<versão>` (como o Acervo: só `afinador.exe` e `afinador-bench.exe`, as outras pastas de
  versão apagadas, o que o `install.ps1` e o atualizador assistido dele fazem), `...\Programs\IlhaEmoji` (o
  `IlhaEmoji.exe` e os documentos que o `install.ps1` copia: README, LICENSE, `LICENSE-GRAPHICS.txt` com o crédito do
  Twemoji, CHANGELOG),
  `...\Programs\Orla\<versão>` (como o Acervo: só o `Orla.exe`, as outras pastas de versão apagadas),
  `...\Programs\Leme\<versão>` (igual: só o `Leme.exe`),
  `...\Programs\Soleira\<versão>` (igual: `Soleira.exe` e `soleira_tap.dll`),
  `...\Programs\DesktopGlow` (Uninstall.exe e `installed.json`; até a 1.2.2 `PacoteWindowsBonito`, ver "Nome antigo").
- **Run (HKCU):** `Ilha` = `"Ilha.exe"`, `RelogioMond` = `"pythonw" "iniciar.pyw"`, `FundoVivo` = `"FundoVivo.exe" --engine`,
  `GearHub` = `"GearHub.exe" --tray`, `Orla` = `"<pasta>\Orla.exe" --startup` (escondida, esperando o atalho), `Leme` = `"<pasta>\Leme.exe" --startup` (igual), `Soleira` = `"<pasta>\Soleira.exe" --startup` (igual), `Acervo` = `"<pasta>\acervo-tray.exe"` (o vigia das horas, sem argumento; o
  mesmo valor que o `install.ps1` e o ajuste de dentro do Acervo gravam). Os mesmos nomes que os apps usam, então não
  duplica com o que eles mesmos gravam. **O Acervo, a Orla, o Leme e a Soleira não ganham a tarefa de prioridade:** a atualização deles troca a pasta
  de versão, e a tarefa ficaria apontando para a velha (o Run ele mesmo regrava). O Lume, o Afinador e os Emojis da
  Ilha não abrem com o Windows.
- **Atalhos:** em pt `Ilha.lnk`, `Relógio Mond.lnk`, `Fundo Vivo.lnk`, `Central de Periféricos.lnk` (os nomes do
  `_organizacao\atalhos` e dos scripts deles); em en `Island.lnk`, `Mond Clock.lnk`, `Living Wallpaper.lnk`,
  `Gear Hub.lnk`; `Acervo.lnk`, `Lume.lnk`, `Afinador.lnk`, `Orla.lnk`, `Leme.lnk` e `Soleira.lnk` nos dois; `Emojis da Ilha.lnk` / `Island Emoji.lnk` (os
  nomes do `install.ps1` de lá). Instalar remove o do outro idioma (se for nosso) e desinstalar
  procura os dois. O do Gear Hub usa o `icone.ico` da pasta dele e abre sem argumento (a janela); o `--tray` fica só no
  Run. O do Acervo aponta para `acervo.exe` da pasta de versão, sem argumento (o atualizador dele refaz o atalho para a
  versão nova); o do Lume para `Lume.exe` com o `icon.ico` de lá.
- **Configs** (mescladas, o resto do JSON fica): ilha `~\.ilha\config.json` (`iniciarComWindows`, `colada`, `language`);
  relógio `dados\config.json` em camelCase (`iniciarComWindows`, `idioma`, `formato24h`, `clima`, `latitude`, `longitude`);
  Gear Hub `~\.gear-hub\settings.json` (`startWithWindows`, `language`: `auto`, `pt` ou `en`, o mesmo `AppLanguage` da
  ilha e do relógio). Ao abrir, o Gear Hub acerta o Run pelo `startWithWindows`. Acervo `~\.acervo\settings.json`
  (`startWithWindows`, `language`, camelCase). Lume `%APPDATA%\Lume\config.json`, com o idioma um nível abaixo
  (`Settings.language`: `pt` ou `en`; `Json.MergeChild`). Afinador `~\.afinador\settings.json` (`language`: `auto`,
  `pt` ou `en`, snake_case no resto). Emojis da Ilha `~\.ilha-emoji\settings.json` (`language`: `pt` ou `en`; ele não
  conhece `auto`, então "Do Windows" apaga a chave). Orla `~\.orla\config.json` (`lang`: `auto`, `pt` ou `en`); o
  começar com o Windows dela só existe no Run. Leme `~\.leme\settings.json` (`language`: `pt`, `en` ou vazio, que segue o
  Windows); o começar com o Windows também só existe no Run, e a arrumação dos blocos mora no mesmo arquivo. Soleira `~\.soleira\config.json`
  (`lang`: `auto`, `pt` ou `en`), onde moram também os estilos da pessoa; começar com o Windows só existe no Run.
- **Cursores:** `Core/Cursors.cs` é o `install.py` em C#: mesmo `backup.json` (`{nome: [dado, tipo]}`, feito uma vez,
  no primeiro install), mesmos nomes de esquema, `SPI_SETCURSORS` no fim. O `manifest.json` do build vai junto para a
  pasta, porque o desinstalador precisa dele.
- **`SPI_SETCURSORS` responde FALSE com erro 0 mesmo quando funciona** (Windows 11 26300, 02/11/2026: o primeiro teste
  dele deu "Falhou" e a seta em uso era a nossa pixel por pixel; o `install.py` do `ilha-cursors` faz a mesma chamada e
  também acusaria). Desde a 1.0.1 um FALSE é conferido com `Cursors.ArrowDifference` (a seta em uso contra o arquivo,
  no tamanho da que está em uso) e só falha acima de 3% de pixels diferentes. `--arrow-diff <arquivo.cur>` mede isso
  sem mexer em nada.
- **Fechar os apps:** ilha `Ilha.exe --sair` (a 4.0.2 também aceita `--quit`, mas uma ilha mais velha sendo atualizada
  só conhece `--sair`), Fundo Vivo `FundoVivo.exe --quit` (devolve o papel de parede do
  Windows), relógio `dotnet RelogioMond.dll --quit` (desde a 1.5.0; versão antiga não conhece e o `dotnet` que sobrar
  depois de 4 s é morto, achado pela linha de comando com `RelogioMond.dll`), Gear Hub `GearHub.exe --quit` (sinaliza a
  cópia aberta, instância única pelo mutex `GearHub.Instance`, e espera até 5 s; o que sobrar é morto), Acervo
  `acervo-tray.exe --quit` de cada pasta de versão (fecha o vigia daquela pasta) e depois a janela do `acervo.exe`
  é pedida para fechar, morto em 4 s, Lume pedindo para a janela fechar (não tem `--quit`; instância única pelo mutex
  `Local\Lume.Single`), morto em 5 s. Os dois só se estiverem rodando de dentro das pastas deles. Afinador: a janela e
  o `afinador-bench.exe` que rodam de dentro de `Programs\Afinador` são pedidos para fechar e mortos em 2 s (como o
  `install.ps1` de lá; um worker elevado não dá para matar daqui e fica); a tarefa "medir a RAM no próximo logon"
  (`\Afinador\Measure boot RAM` ou `\Afinador - Measure boot RAM`) é apagada ao instalar e desinstalar, porque aponta
  para uma pasta de versão. Emojis da Ilha: `IlhaEmoji.exe --quit`, depois o que sobrar de dentro da pasta. Leme:
  `Leme.exe --quit` (até 8 s), depois o que sobrar de dentro da pasta. Soleira: `Soleira.exe --quit` (devolve a barra e fecha a
  janela, até 8 s); se precisar ser morta, a peça dela dentro do Explorer devolve a barra sozinha.
- **O build pega cada app do pacote de release dele** (desde a 1.3.0): `publicar-versao.ps1 -SoGerar build\sources\<app>`,
  o mesmo zip que o atualizador de cada app baixa. Fica em cache até a versão mudar ou `-Rebuild <app>`. O zip do
  relógio e o dos cursores têm uma pasta-base (`relogio-mond/`, `ilha-cursors/`) que o `Expand-Package` tira; dos
  cursores só entra o `build/` (`black`, `white`, `manifest.json`). O relógio sai compilado do último commit pelo
  script dele (com o carimbo e o `--check-load`), então trabalho não commitado lá não entra. O Gear Hub também sai
  compilado do último commit (`GearHub-X.Y.Z.zip`, arquivos na raiz, .NET 10 framework-dependent, carimbo e `--ping` do
  `compilar.ps1` de lá); o build confere `GearHub.exe`, `GearHub.dll`, `icone.ico` e `versao.json`, e recusa se o
  `versao.json`, o csproj e o topo do changelog de lá discordarem. Commit novo lá sem subir a versão não refaz o cache:
  `-Rebuild gearhub`. **O `publicar-versao.ps1` do Gear Hub chama `tar`:** rodando o build pelo Bash do Git, o
  `/usr/bin/tar` dele vem antes do do Windows e falha ("Cannot connect to C:"); rodar pelo PowerShell.
- **Acervo e Lume (1.6.0) também saem do pacote de release, do último commit:** Acervo pelo
  `tools\publicar-versao.ps1 -SoGerar` (cargo com metade dos núcleos, `Acervo-X.Y.Z-win-x64.zip`); o build recusa sem
  `acervo.exe`, `acervo-tray.exe` e `install.ps1`, e se o `Cargo.toml` e o changelog de lá discordarem. Lume pelo
  `tools\publish-release.ps1 -BuildOnly` (modo criado para isto em 10/12/2026: gera o zip sem publicar,
  `lume-X.Y.Z.zip`); recusa sem `Lume.exe`, `Lume.dll`, `icon.ico`, `version.json`, `ui\index.html` e
  `tools\update.ps1`, e se `version.json`, csproj e changelog discordarem. `-Rebuild acervo,lume` refaz.
- **Afinador e Emojis da Ilha (1.7.0), Rust, também do último commit:** Afinador pelo `tools\publicar-versao.ps1
  -SoGerar` (`Afinador-X.Y.Z-win-x64.zip`; o build passa `CARGO_BUILD_JOBS=2`, porque o `build.ps1` de lá não limita);
  recusa sem `afinador.exe`, `afinador-bench.exe` e `install.ps1`, e se o `Cargo.toml` da raiz e o changelog
  discordarem. Emojis da Ilha pelo `ferramentas\publicar-versao.ps1 -SoGerar` (`IlhaEmoji-X.Y.Z-win-x64.zip`, dois
  jobs em prioridade Idle pelo script de lá); recusa sem `IlhaEmoji.exe`, `install.ps1` e `LICENSE-GRAPHICS.txt`, e se
  o `app\Cargo.toml` e o changelog discordarem. `-Rebuild afinador,ilhaemoji` refaz. Os três exes importam o
  `VCRUNTIME140.dll` (conferido em 11/12/2026), por isso o Visual C++ é pré-requisito dos dois.
- **Orla (1.8.0), Rust, também do último commit:** `tools\publish-release.ps1 -BuildOnly` (`Orla-X.Y.Z-win-x64.zip`, três
  jobs em prioridade baixa); recusa sem `Orla.exe` e `install.ps1`, e se o `Cargo.toml` e o changelog discordarem.
  `-Rebuild orla` refaz. O runtime do C vai dentro do exe: nenhum pré-requisito.
- **Leme (1.9.0), igual à Orla:** `tools\publish-release.ps1 -BuildOnly` (`Leme-X.Y.Z-win-x64.zip`), recusa sem `Leme.exe` e
  `install.ps1`, ou se o `Cargo.toml` e o changelog discordarem. `-Rebuild leme` refaz. Nenhum pré-requisito.
- **Soleira (1.10.0), igual ao Leme**, com três diferenças. (1) **Vem desmarcada** (`InstallOptions.Soleira` nasce `false`): é
  pedido dele, porque uma peça dela roda dentro do Explorer. O cartão avisa, e "Do seu jeito" diz o que mexe e como voltar; quem
  já a tem por este pacote (`installed.json`) a recebe marcada. (2) **O Explorer segura a `soleira_tap.dll` até reiniciar:**
  ela não se apaga nem se sobrescreve, mas se move. `Core/InUse.cs` manda para a pasta temporária; sem isso reinstalar e
  desinstalar davam erro. Nunca reiniciar o Explorer daqui. (3) Desinstalar tira também o atalho "Devolver a barra do
  Windows" / "Give the Windows taskbar back", que é ela que cria. O pedido original era esperar semanas de uso antes de pô-la
  no pacote; em 31/12/2026 ele mandou fazer já.
- **O Leme conversa com os outros apps por canais locais** (`docs/contrato-dos-apps.md` de lá). O pacote leva as versões que
  conhecem esses canais: Ilha 4.10.0, Fundo Vivo 2.11.0, Relógio Mond 1.6.0, Orla 1.4.0, Acervo 2.4.0 e Afinador 1.1.0 em
  diante. App mais velho não quebra, mas o bloco dele fica apagado.
- **Depois de instalar, o Leme abre escondido** (`--startup`), porque o painel fecha quando outra janela vem para a frente, e
  ali abrem todas.
- **Orla e ilha andam juntas:** até a 4.7.0 a ilha tem o chat no mesmo Ctrl + Alt + J, então o build **recusa ilha
  anterior à 4.8.0**. `-Ilha <pasta>` pega a ilha de um worktree, para testar um ramo dela antes de sair.
- **Formato de release comum (03/11/2026):** relógio e cursores têm `versao.json` (`versao`, `repositorio`) e
  `ferramentas\publicar-versao.ps1` que gera `<nome>-<versão>.zip`, o modelo do `clave`. O `build.ps1` lê a versão
  do `versao.json` quando existe (`App-Version`) e recusa se discordar do csproj ou do changelog. A `ilha` tem
  desde a 4.0.2 (também aceita `--quit`, o zip dela continua `Ilha-X.Y.Z.zip`) e o `fundo-vivo` desde a 2.9.1
  (`build\release\fundo-vivo-X.Y.Z.zip` sem os `.pdb`, só `--quit`). Os quatro seguem o formato, e o `gear-hub` nasceu
  nele (06/11/2026).

## Emojis da Ilha e Afinador mexem no Windows (1.7.0)

- **Emojis da Ilha:** "Trocar os emojis ao instalar" (`IlhaEmojiApply`, ligado por padrão) roda `IlhaEmoji.exe apply`
  no fim; o próprio app pede o UAC e guarda o valor original em `%ProgramData%\IlhaEmoji`. Código 3 é UAC cancelado:
  instalado sem trocar, com a nota embaixo do nome (não é falha). Já trocado (`status --json` diz `applied*`), não roda
  de novo. **Desinstalar roda `revert` antes** (como o `install.ps1 -Remove` de lá): cancelado ou falhou, lança erro e
  nada do app sai (pasta e atalho ficam para tentar de novo). No sandbox os dois rodam com `ILHA_EMOJI_TEST_ROOT`
  (`<caixa>\ilha-emoji-test`, registro em `HKCU\Software\IlhaEmojiTest`, sem UAC); os testes apagam essa chave no fim
  se ela não existia antes. **Nunca rodar o setup fora do sandbox no PC dele sem o OK** (é registro do sistema).
- **Afinador:** o setup não aplica nada; ele só muda o Windows item por item, pelo próprio app. Desinstalar **não
  desfaz** o que ele aplicou nem apaga `~\.afinador` (os valores originais ficam lá para uma reinstalação desfazer),
  igual ao `install.ps1 -Remove` de lá; a linha dele diz isso na tela de desinstalação. Ele consulta o GitHub sozinho
  ao abrir (a privacidade do site diz isso).

## Orla guarda chaves e conversas (1.8.0)

- Instalar não toca em chave, histórico nem gasto. Desinstalar **pergunta**: "Apagar também as chaves e o histórico da
  Orla", desligado por padrão, só na tela quando o cartão dela está marcado (`Uninstaller.WipeOrla`; no silencioso,
  `--wipe-orla`). Quem apaga é o próprio `Orla.exe --uninstall-data keys history settings`, antes de a pasta sair: só as
  chaves `Orla/...`, nunca as `Ilha/...`. Falhou, nada dela é removido, para dar para tentar de novo.
- No sandbox o apagar roda com `ORLA_HOME` na caixa, e com ela a Orla não toca as chaves nem o Run de verdade.

## Decisões que não se desfazem sem motivo

- **Só remove o que é nosso:** Run e atalho saem só se apontam para dentro das nossas pastas; na desinstalação os
  ponteiros voltam ao backup só se o ponteiro em uso ainda é o nosso (se a pessoa trocou depois, fica o dela).
- **Desinstalar não apaga configuração** (`~\.ilha`, `dados\` do relógio, `%APPDATA%\FundoVivo`, `~\.gear-hub`,
  `~\.acervo` com as horas, coleções, arte e a chave do SteamGridDB, `%APPDATA%\Lume` com o histórico e os ajustes e
  `%LOCALAPPDATA%\Lume` com o perfil do WebView2, onde fica o login do Spotify e do Apple Music, `~\.afinador` com
  os valores originais e as medições, `~\.ilha-emoji`). A `~\.ilha` tem mais
  que config; apagar por engano doeria.
- **Aplicar um fundo de exemplo pelo setup ficou de fora** (estava no plano): exigiria repetir a lógica de monitores do
  Fundo Vivo (`Monitors.cs`, id pelo caminho do DisplayConfig) e os exemplos que não reagem a som precisam virar vídeo
  pelo ffmpeg antes. No lugar, ao terminar o Fundo Vivo abre na biblioteca.
- **Pré-requisitos pelo winget** (`Core/Prerequisites.cs`): `Microsoft.DotNet.DesktopRuntime.10`, `Python.Python.3.13`,
  `Microsoft.EdgeWebView2Runtime` e, desde a 1.6.0, `Microsoft.VCRedist.2015+.x64` (os exes Rust do Acervo ligam no
  runtime do Visual C++; conferido pela chave `VisualStudio\14.0\VC\Runtimes\x64`), com
  `--accept-package-agreements`. Lume precisa do .NET 10 Desktop Runtime e do WebView2; Acervo, Afinador e Emojis da
  Ilha só do VC++ (o Acervo deixou o WebView2 na 2.0.0, em 11/12/2026).
  A tela avisa antes e dá para desligar. **Não testado de verdade** (o PC dele já tem os quatro).
- O relógio é aberto com `RELOGIO_PYTHONW` no ambiente: logo depois de instalar o Python, o PATH do processo do setup
  ainda é o velho, e o `InicioAutomatico.cs` do relógio procuraria o pythonw pelo PATH.
- **O build nunca recompila o Fundo Vivo sozinho** (só com `-Rebuild fundovivo`): o `compilar.ps1` de lá troca o
  `fundo-vivo\app` e fecha o Fundo Vivo rodando dali. Sem o zip da versão atual, usa o mais novo de
  `fundo-vivo\build\release` e avisa. A 1.0.0 saiu com o pacote 2.4.0 (gerado pela sessão que trabalhava lá).
- **Zip com barra normal:** no PowerShell 5.1 o `ZipFile.CreateFromDirectory` grava os nomes com `\`, e o setup não
  achava nada dentro de `ilha/` (instalava "pronto" sem arquivo nenhum). O `build.ps1` grava entrada por entrada com
  `/`, e o `Installer.Extract` aceita as duas.
- O setup não tem atalho próprio nem atualizador dentro: não é um app que fica no PC. Cada app atualiza sozinho pelo
  dele; para atualizar o pacote, roda-se o setup novo.
- Até a 1.2.2 o relógio ia como estava em `relogio-mond\app`, com uma trava de data contra a DLL velha. Saiu na 1.3.0:
  o pacote de release compila do commit.

## Nome antigo (1.3.0)

- `Core/Legacy.cs` traz uma instalação feita como Pacote Windows Bonito para os nomes novos: copia o `installed.json`
  de `Programs\PacoteWindowsBonito` para `Programs\DesktopGlow`, escreve o `Uninstall.exe` novo (os bytes do setup
  que está rodando), registra `Uninstall\DesktopGlow`, apaga `Uninstall\PacoteWindowsBonito`, troca as tarefas
  "Pacote Windows Bonito - <app>" por "Desktop Glow - <app>" (refeitas pelo Run em uso) e apaga a pasta velha. Roda antes
  de toda janela de instalação ou desinstalação, no `--install-silent` e sozinho com `--migrate`. As pastas dos apps, os
  Run e os atalhos em pt não mudaram de nome.
- O `test-sandbox.ps1` monta uma instalação antiga falsa (pasta, chave e tarefa "PWB-Sandbox Ilha") e confere que some.

## Abrir primeiro, com prioridade (1.2.0)

- Pedido dele em 03/11/2026 ("definir os programas como prioridade para que iniciem mais rápido"). O que atrasa os
  apps no logon é a fila do Run (o Windows solta os 16 programas dele aos poucos); a prioridade de CPU ajuda pouco
  sozinha. Por isso `Core/Priority.cs` cria, para cada app com "abrir junto com o Windows", uma tarefa
  "Desktop Glow - <app>" (até a 1.2.2 "Pacote Windows Bonito - <app>") no Agendador: gatilho no logon do próprio usuário, **prioridade 2** (acima do normal;
  o padrão de tarefa é 7, abaixo do normal), sem limite de tempo, sem parar na bateria. `schtasks /create /xml` com o
  XML em UTF-16, **sem administrador** (testado em 02/11/2026 num shell de integridade média).
- **A entrada do Run continua.** Os apps recusam segunda cópia (mutex `Ilha.Instancia`, `RelogioMond`,
  `FundoVivoEngine`, `GearHub.Instance`), então a cópia que a fila abre depois fecha sozinha, e o "iniciar com o Windows"
  de dentro de cada app segue funcionando. **Exceção em aberto (06/11/2026):** a segunda cópia do Gear Hub 1.0.0 manda a
  primeira mostrar a janela (`SignalShow` no `App.Main` de lá), mesmo com `--tray`. Com a tarefa de prioridade e o Run
  juntos, a janela dele deve abrir sozinha no logon (lido no código, não medido). A correção é no `gear-hub` (segunda
  cópia com `--tray` sai calada); depois dela, subir a versão de lá e refazer o setup. Descartado: `StartupDelayInMSec` (acelera os 16 programas, não os nossos) e IFEO (HKLM, pede
  administrador, e valeria para todo `dotnet.exe`).
- **Desligar "iniciar com o Windows" dentro do app não desliga a tarefa** (descoberto em 29/12/2026: o Fundo Vivo seguia
  abrindo no logon com o Run já apagado). Corrigido no Fundo Vivo 2.10.3, no Relógio Mond 1.5.2 e na Ilha
  4.9.1 (ramo `without-chat`), que ligam e desligam as duas coisas. O `gear-hub` não foi conferido.
- **No relógio a prioridade fica no `pythonw`**: o `dotnet` filho nasce normal, porque o Windows só passa a prioridade
  do pai quando ela é abaixo do normal. Ele ganha a saída antecipada, não a CPU.
- `--prioridade ligar|desligar` faz o mesmo a partir do que está no Run agora (no PC dele o relógio e o Fundo Vivo
  abrem das pastas dos projetos). Ligado no PC dele em 03/11/2026.
- No modo `DESKTOPGLOW_HOME` (era `PACOTE_HOME`) as tarefas se chamam "Desktop Glow Sandbox - <app>" e são tarefas de verdade: os dois testes apagam no
  fim, para nenhuma sobrar para o próximo logon.
- **O ganho no logon não foi medido** (exige sair e entrar no Windows).

## Acervo e o antivírus (1.6.0)

- O `CLAUDE.md` do `acervo` ("Atualizador: assistido") conta que o detector de comportamento do antivírus acusou trojan
  toda vez que um app descompactou e abriu o exe do Acervo. O setup faz exatamente isso, então foi testado antes de
  decidir. **Resultado em 10/12/2026: não acusou**, nos dois jeitos: instalando direto (o setup copia os dois exes e
  abre o `acervo.exe`) e rodando o `install.ps1` de lá. O exe continuou no lugar depois de aberto pelo setup e pelo
  atalho, e o Run ficou certo. Por isso o setup instala direto e abre o Acervo no fim, como os outros.
- **Limite do teste:** a cópia do setup não tinha a marca de "baixado da internet" (Mark of the Web) que um download
  de verdade da release teria; não foi reproduzido para não abrir o aviso do SmartScreen na tela dele.
- `ferramentas\test-antivirus.ps1` (num terminal normal) repete: instala só o Acervo em `build\av-test`
  (`DESKTOPGLOW_HOME`), o setup abre o exe instalado com `--shots` (variável `DESKTOPGLOW_ACERVO_PROBE`) e depois o
  script abre o alvo do atalho; confere o exe, o atalho e o Run.
- **Se um dia acusar:** voltar a instalar pelo `install.ps1` do pacote (o build ainda exige ele no zip; o
  `install.ps1` aceita `-NoTray`, `-Root`, `-ShortcutDir`, `-RunKey` e `-Settings` para caber no modo isolado) e não
  abrir o Acervo no fim (fica o atalho). Anotar aqui a data.

## Vídeos na tela de progresso (1.1.0)

- Os 8 vídeos `setup-<app>-<en|pt>` do subprojeto `video/` (ler o `video/CLAUDE.md`) saem em versão leve em
  `video/saida/setup/<app>-<lingua>.mp4` (720p, ~1 MB) com o `.jpg`; o `build.ps1` põe em `videos/` no zip. Sem eles,
  o setup avisa no build e a tela de progresso fica só com a lista. **O Gear Hub, o Acervo, o Lume, o Afinador e os
  Emojis da Ilha não têm vídeo** (`gearhub-pt.mp4` e
  `gearhub-en.mp4` não existem): o build avisa por app que falta e o `ExtractVideos` só pula, então a tela toca os dos
  outros escolhidos (e, com só o Gear Hub escolhido, fica só a lista).
- Ao instalar, `Payload.ExtractVideos` tira os dos apps escolhidos, no idioma da tela, para
  `%TEMP%\DesktopGlow\videos`, e o `Ui/VideoPanel.cs` toca em sequência num `MediaElement` mudo (botão de som
  no canto). **A instalação leva 1 a 2 s no PC dele**, por isso o vídeo continua na tela de "Tudo pronto".
- O `MediaElement` do WPF usa o Windows Media Player do sistema: no Windows N ele falha e fica a capa parada. No
  `--screenshot` aparece a capa, porque vídeo tocando não sai no `RenderTargetBitmap`.

## Site (desktopglow.com)

O site mora no projeto **`desktop-glow-site`** (pasta irmã, repositório privado), desde 03/11/2026; antes ficava em
`site/` aqui. O que este projeto deve a ele: o exe da release se chama sempre `DesktopGlow-Setup.exe` (o botão de
baixar aponta para `releases/latest/download/DesktopGlow-Setup.exe`), **este repositório continua público** (release
de repositório privado não abre para quem visita) e os vídeos saem de `video/saida/` (o `ferramentas/midia.py` de
lá copia). Ao publicar versão nova do setup, atualizar o texto de versão e tamanho do site junto.
A página de privacidade do site lista com quem cada um dos doze apps e o instalador conversam pela internet (o Gear Hub
entrou lá na 1.5.0: só a API do GitHub para atualização, o resto é local; o Acervo e o Lume na 1.6.0, conferidos no
código em 10/12/2026: Acervo fala com o SteamGridDB só com a chave da pessoa, com a página pública da loja da Steam
para descrição e gênero, baixa a arte da Epic pelos endereços do catálogo local da Epic e com o GitHub só ao clicar em
procurar atualização; Lume com os players oficiais do Spotify e do Apple Music embutidos e com o GitHub só ao clicar;
na 1.7.0, Afinador com o GitHub ao abrir e as fontes só ao clicar, Emojis da Ilha com o GitHub só ao clicar, e o
Acervo 2 passou a perguntar o HowLongToBeat e o Metacritic em segundo plano; na 1.8.0, a Orla com a Anthropic ou a
OpenAI, o ElevenLabs e o Open-Meteo, tudo só quando a pessoa pede, e com o GitHub para a versão nova; na 1.9.0, o Leme só com
o GitHub, uma vez por dia, para a versão nova, e dá para desligar; na 1.10.0, a Soleira igual ao Leme):
**app que passar a mandar algo novo pela rede (ou parar) obriga a atualizar `privacy.html` de lá.**

## Testar sem mexer no PC

- `DesktopGlow.exe --self-test <relatorio.txt>`: cursores contra um registro de mentira (inclusive um
  `backup.json` escrito pelo Python), mescla de JSON, rabicho do exe, Run e atalho "só o nosso", textos nos dois idiomas.
- `DESKTOPGLOW_HOME=<pasta>` muda todas as pastas para dentro dela e o registro para `HKCU\Software\DesktopGlow-Sandbox`;
  nesse modo nada é fechado, aberto, nem recarregado (cursor), e o winget não roda. Com `--install-silent <opcoes.json>`
  (o JSON é o `InstallOptions`) e `--uninstall-silent` dá para instalar e desinstalar inteiro numa pasta. **Rodar num
  terminal normal** (`run_in_terminal`), não pelo shell do app do Claude: o MSIX virtualiza o HKCU.
- `--screenshot <pasta> [--lang en]`: cada tela num PNG (2x), com a janela fora de todos os monitores.
- `ferramentas\test-sandbox.ps1`: instala, reinstala e desinstala (pelo `Uninstall.exe` copiado) numa pasta, e confere
  100 coisas (arquivos, Run, ponteiros, atalhos nos dois idiomas, configs mescladas, hash do desinstalador, migração do
  nome antigo, os do Gear Hub, e desde a 1.6.0 os do Acervo e do Lume: só os dois exes na pasta de versão, o Run do
  vigia, a pasta de versão velha apagada, abrir pelo alvo do atalho com `--shots` e `--capture` dentro da caixa, e
  desinstalar sem tocar `~\.acervo` nem `%APPDATA%\Lume`; desde a 1.7.0 os do Afinador e dos Emojis da Ilha: pasta de
  versão, atalhos, abrir com `--shots` e `--screenshot`, a troca aplicada no modo de teste, não aplicar de novo ao
  reinstalar e o `revert` antes de desinstalar; desde a 1.8.0 os da Orla, com uma segunda volta só dela apagando os dados; desde a 1.9.0 os do Leme; desde a 1.10.0 os da Soleira, com a peça dela presa como o Explorer prende). Fica em ASCII (o atalho com acento é achado por `Central de Perif*ricos.lnk`): o
  PowerShell 5.1 lê sem BOM como ANSI. Relatório em
  `build\sandbox-report.txt`.
- `ferramentas\test-neighbours.ps1 [-App leme] [-Old <setup antigo>]`: instala o setup antigo, atualiza por cima com o novo,
  depois põe e tira um app só e compara os arquivos e o registro de todos os outros, byte a byte. Usa o
  `--uninstall-silent --only <app>`. Relatório em `build\neighbours-report.txt`.
- `ferramentas\test-ui.ps1`: a janela de verdade fora da tela, clicada por UI Automation (desliga o cartão do Fundo
  Vivo, escolhe o cursor branco, instala, fecha; depois a janela do desinstalador). Os cartões e os quadros têm
  `AutomationProperties.Name` (o WPF mostra o ToggleButton como Button sem nome); manter.
- Os três scripts rodam **num terminal normal**.
- **Instalar de verdade no PC dele só com o OK dele:** troca os ponteiros, regrava os Run do relógio e do Fundo Vivo
  para as cópias instaladas e fecha a ilha, o relógio, o Fundo Vivo e o Gear
  Hub, o Acervo e o Lume abertos, e troca os emojis do Windows (registro do sistema, com UAC) se a opção ficar ligada.
  O jeito silencioso não herda as escolhas que já estão no PC (só a janela herda): montar o JSON com elas, e levar antes
  `dados\config.json` e `fontes\` do relógio quando ele roda da pasta do projeto.

## Comandos

- Gerar o setup: `powershell -ExecutionPolicy Bypass -File ferramentas\build.ps1` (`-Rebuild ilha,relogio,cursors,fundovivo,gearhub,acervo,lume,afinador,ilhaemoji,orla,leme,soleira`, `-Ilha <pasta>`)
  → `dist\DesktopGlow-Setup.exe` (nome fixo, é o que o site baixa da release mais nova) e `dist\SHA256.txt`. `build\` e `dist\` ficam fora do git.
- **Logos (04/11/2026, pedido dele: "melhorar as logos, principalmente a do relógio"; desenho novo, não mais detalhe):**
  a família do Desktop Glow mora em `_organizacao\atalhos\desenhar_icones.py` (`glow_tile`, `island`, `mond_clock`,
  `living_wallpaper`, `island_cursors`, `desktop_glow`) e o `gerar_icones.py` (pelo Edge, num terminal normal) escreve o
  `.ico` e o PNG de 512 em `icone/` de cada projeto, inclusive aqui e no `ilha-cursors`. Daqui eles são copiados à mão
  para `src\Setup\Assets\<app>.png`, `video\public\icones\` e o `img\` do `desktop-glow-site`. O relógio é a lua
  crescente com os ponteiros (Mond é lua em alemão), sem o visualizador. O ícone do Gear Hub (laranja com três sliders)
  não é dessa família: `src\Setup\Assets\gearhub.png` é cópia do `gear-hub\icone\icone.png`. Os do Acervo e do Lume
  também não: `acervo.png` e `lume.png` são cópias dos ícones dos projetos, e `afinador.png` (`afinador\icon\icon.png`)
  e `ilhaemoji.png` (`ilha-emoji\icone\icone.png`) também; `orla.png` é o `orla\assets\icon\orla.png` sem a margem (recorte de 66 a 958) em 512, e
  `leme.png` é o `leme\assets\icon\leme.png` e `soleira.png` é o `soleira\assets\soleira.png`, também sem a margem.
- **Com doze apps** (1.10.0) a primeira tela tem duas fileiras de seis (ícone de 50), e a lista de progresso ícones de
  24 com 2 px de folga, para caber. O resumo rola, com o total sempre à vista.
- **Com sete apps** os cartões de "O que instalar" e do desinstalador ficam num `ScrollViewer` com a borda esmaecida
  (`CardScroller`), duas colunas que rolam; `--screenshot` grava também `pick-end`. O cartão tem altura fixa (172, para caber a linha de aviso):
  descrição de quatro linhas corta a linha de tamanho e versão (aconteceu com a do Lume em inglês, encurtada).
  `--screenshot` precisa do `dist\DesktopGlow-Setup.exe` (com os apps colados); o `build\ui` sozinho só gera as telas
  de pacote quebrado e de desinstalar.
- `python ferramentas\make_icon.py` só recorta as duas setas do `ilha-cursors` para a escolha de esquema
  (`arrow-black.png`, `arrow-white.png`); o ícone do setup e o cartão dos cursores vêm das logos acima.
- **PNGs para o After Effects dele:** `python ferramentas\pngs.py [logos ilha fundo cursores setup]`, num terminal
  normal, grava `pngs\` (fora do git): as cinco logos em 1024, cada estado da ilha em 4x e o relógio (fundo
  transparente, recortados; saem do `video\src\recortes.tsx`), os dez fundos do Fundo Vivo em 3840 x 2160 e a
  biblioteca, os ponteiros no maior tamanho com as sequências dos animados (cada quadro uma vez: os que se transformam
  seguram o último quadro por 24 h no `.ani`) e as telas do setup. A parte da ilha troca o `src\roteiro.json`: nunca
  junto com o `todos.py`.
- Compilar só a janela: `dotnet build src\Setup -c Release`.
- Versão: `<Version>` no `src\Setup\Setup.csproj` e o topo do `CHANGELOG.md`, juntos.
