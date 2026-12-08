# Castle Knight — jogo 2D de plataforma

Uma bruxa transformou uma moça num gato preto, e um cavaleiro decide desfazer o feitiço.
Plataforma 2D em pixel art feito em **Unity 6.3** (6000.3.21f1, 2D URP): cutscene,
tutorial guiado e 4 fases (floresta, caverna, inverno e o castelo da bruxa), cada uma
terminando num chefe. Tem loja, checkpoints, gata companheira, 2 jogadores no mesmo PC
e modo **online** (Photon PUN 2).

**Jogar no navegador:** [th33uzz.itch.io/castle-knight](https://th33uzz.itch.io/castle-knight) (grátis, sem instalar; o online também funciona por lá)

## Screenshots

Capturas do build para navegador (WebGL), tiradas jogando.

| | |
|---|---|
| ![Menu principal](docs/screenshots/01_menu.png) | ![Escolha do modo de jogo](docs/screenshots/02_modo.png) |
| Menu principal | JOGAR: 1 jogador, 2 jogadores ou online |
| ![Fase 1 - Floresta](docs/screenshots/03_fase1.png) | ![Fase 2 - Caverna](docs/screenshots/04_fase2_caverna.png) |
| Fase 1 — Floresta (HUD: corações, diamantes e tentativas) | Fase 2 — Caverna |
| ![Fase 3 - Inverno](docs/screenshots/05_fase3_inverno.png) | ![Fase 4 - Castelo da Bruxa](docs/screenshots/06_fase4_castelo.png) |
| Fase 3 — Inverno | Fase 4 — O Castelo da Bruxa |
| ![Sala online com os dois jogadores](docs/screenshots/07_online_sala.png) | ![Dupla online na Fase 1](docs/screenshots/08_online_fase1.png) |
| Online: os dois na sala, pronto para começar | Online: a dupla na Fase 1 (parceiro azulado, vida dele à direita) |
| ![Seleção de fases](docs/screenshots/09_fases.png) | ![Controles](docs/screenshots/10_controles.png) |
| Seleção de fases | Controles (teclado e controle) |

## Como clonar, abrir e rodar

**Pré-requisitos:** [Git](https://git-scm.com/), [Unity Hub](https://unity.com/download) e
o Unity **6000.3.21f1** (no Hub: *Installs → Install Editor → Archive*). Para gerar o
build do navegador, instale junto o módulo **WebGL Build Support**.

```bash
git clone https://github.com/Th33uz/castle-knight-game.git
```

1. No Unity Hub: **Add → Add project from disk** e escolha a pasta `castle-knight-game`.
   A primeira abertura importa todos os assets e demora alguns minutos.
2. Abra `Assets/_Game/Scenes/MainMenu` e aperte **Play**.

> No Editor, o Play roda **a cena que está aberta** — a ordem do Build Settings só
> vale no build. Para ver o jogo do começo, abra sempre o `MainMenu`.

Se algum texto aparecer invisível: `Window → TextMeshPro → Import TMP Essential Resources`.

## Como compilar

**Windows (.exe):** `File → Build Profiles → Windows → Build`. As 8 cenas já estão no
Build Settings, na ordem certa.

**Navegador (WebGL):** menu **Jogo → Build para navegador (WebGL)**. O build sai em
`Builds/WebGL/` e o zip pronto para o itch.io em `Builds/itch/castle-knight-webgl.zip`
(com o `index.html` na raiz). Pela linha de comando, com o Unity fechado:

```bash
"C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor\Unity.exe" -batchmode -quit -projectPath . -buildTarget WebGL -executeMethod GameSetupWizard.BuildWebGLBatch -logFile build_webgl.log
```

O build usa Gzip com *decompression fallback*: roda em qualquer hospedagem estática
sem configurar cabeçalhos no servidor. Para testar no próprio PC, sirva a pasta por
HTTP (abrir o `index.html` direto do disco não funciona):

```bash
npx http-server Builds/WebGL -p 8080
```

No navegador, o som só começa depois do primeiro clique na página (regra dos navegadores).

## Como jogar

O menu principal tem **JOGAR**, **FASES**, **CONTROLES**, **CRÉDITOS** e **SAIR** (este
some no navegador), mais o botão **MÚSICA** no canto. **JOGAR** pergunta *"Como você quer
jogar?"* com três cartões: **1 JOGADOR**, **2 JOGADORES** (mesmo PC: um no teclado, outro no
controle) e **ONLINE** (cada um no seu computador).

Nos dois primeiros, a partida começa pela cutscene (`Assets/StreamingAssets/Video/cutscene.mp4`);
`Espaço` pula. No fim dela aparece a pergunta **"Quer fazer o tutorial?"**: SIM leva ao
Tutorial (que termina na Fase 1), NÃO vai direto para a Fase 1. Pelo menu **FASES** você entra
direto na fase, sem cutscene; ali também dá para escolher 1 ou 2 jogadores e entrar com
todos os corações.

Fluxo: `JOGAR → modo → cutscene → pergunta → Tutorial → Fase 1 → 2 → 3 → 4 → cutscene final →
"Continua..." → (volta ao menu)`. A progressão anda por `ordemDasFases` (no `GameManager`);
o tutorial é tratado à parte e leva à primeira fase da lista. A **cutscene final**
(`Assets/StreamingAssets/Video/cutscene_final.mp4`, cena `CutsceneFinal`) toca ao derrotar a Bruxa
na Fase 4; depois dela a tela "CONTINUA..." fica 4 s (ou até confirmar) e o jogo volta ao
menu. As duas cutscenes usam o mesmo script (`Scripts/UI/CutsceneIntro.cs`): a tela do fim
é um painel gerado pelo `UIBuilder` (`CriarEscolhaDeTutorial` / `CriarTelaContinua`). Os
vídeos ficam em `StreamingAssets` e tocam por URL porque o WebGL não aceita `VideoClip`.

## Controles

| Ação | Teclado | Controle (Xbox) |
|---|---|---|
| Andar | Setas ou `A` / `D` | analógico esquerdo / direcional |
| Pular | `Espaço` (de novo no ar = pulo duplo) | `A` |
| Espada | `L` (ou `J` / clique) | `B` |
| Falar com a loja | `E` | `Y` |
| Pausar | `Esc` | `Start` |
| Música liga/desliga | `M` (ou o botão MÚSICA no menu e na pausa) | botão MÚSICA |

Menus são navegáveis pelo controle (direcional + `A` para confirmar). O mapeamento
está no Input Manager e é lido por `Scripts/Core/GameInput.cs` — mudar uma tecla
é mexer em um lugar só.

**Dois jogadores (local).** Cartão **2 JOGADORES** do JOGAR, ou o botão **JOGADORES: 1 / 2**
da tela FASES. Com dois, o jogador 1 fica só no teclado e o jogador 2 só no
controle, e um segundo cavaleiro (azulado, `Jogador2`) nasce ao lado do primeiro. A câmera
enquadra o meio dos dois e ninguém sai da tela pelos lados (`LimiteDaCamera`). Tentativas,
diamantes e corações extras são compartilhados; os corações do jogador 2 aparecem no canto
direito da HUD. Quem morre reaparece ao lado do parceiro em 2 s (custa 1 tentativa); só
com os dois mortos a fase reinicia do checkpoint. Os chefes perseguem o jogador vivo mais
próximo; a loja cura quem a abriu.

**Online (Photon PUN 2).** O cartão **ONLINE** do JOGAR entra numa sala de dois pelo Photon
Cloud (conecta, acha uma sala livre ou cria uma: não há código para digitar). A tela mostra as
duas vagas (você e o parceiro), o estado da conexão e o que fazer em seguida (`TelaOnline`).
Com os dois na sala, o dono aperta **COMEÇAR** e a dupla joga da Fase 1 em diante, cada um no
seu PC. Cada máquina
controla o próprio cavaleiro e manda posição, lado, animação e vida pela rede; o do parceiro
aparece azulado. O dono da sala é quem simula inimigos, chefes, plataformas e tiros (os
outros só repetem a posição recebida); item pego, checkpoint, arena do chefe, golpe no chefe,
inimigo morto e fim de fase viajam por RPC. Quem morre reaparece ao lado do parceiro em 2 s
(online não gasta tentativa); com os dois mortos a fase reinicia do checkpoint. A loja e a
pausa não congelam o jogo online. A câmera e o gato seguem o herói local.

O pacote **PUN 2 - FREE** já vem no repositório (`Assets/Photon`), com o App ID configurado
em `Assets/Photon/PhotonUnityNetworking/Resources/PhotonServerSettings.asset`. Ele define o
símbolo `PUN_2_OR_NEWER`, que ativa o código em `Scripts/Online/` (`RedeOnline`,
`JogadorOnline`, `ObjetoOnline`) e a parte de rede dos geradores (PhotonView nos prefabs,
numeração dos objetos de cena). Sem o pacote tudo compila igual e o botão ONLINE some do
menu. Os prefabs ficam em `Resources/Prefabs` porque o Photon cria herói, tiros e sapos pelo
nome. A região é fixa em `sa` (São Paulo), para os dois jogadores caírem sempre no mesmo
servidor; o plano grátis do Photon aceita 20 conexões ao mesmo tempo.

O online funciona também no navegador (o Photon usa WebSocket seguro no WebGL). Durante o
online o jogo não pausa ao perder o foco nem com a aba escondida (`SegundoPlano.cs` +
`Assets/Plugins/WebGL/SegundoPlano.jslib`): parado, ele deixaria de responder ao Photon e a
sala cairia em 10 s. Se a conexão cair na tela online, o jogo reconecta sozinho (até 3
vezes); se cair no meio de uma fase, volta ao menu com o aviso.

O **Tutorial** é guiado: um balão acima do personagem mostra a instrução da vez (andar, pegar
diamante, pular, pulo duplo, atacar…) e avança quando você faz a ação; depois vêm dicas por
posição (buraco, espinhos, fruta, checkpoint, trampolim, águia). No menu, **FASES** abre a
seleção com um cartão por fase; toda fase começa com um cartão de apresentação (`FASE 1 —
FLORESTA` e um sprite do bioma) que some em 2,5 s ou com qualquer tecla.

Pise em cima dos inimigos ou corte com a espada. Serra e fogo não morrem; o fantasma
só cai pela espada. A espada também rebate a bola de fogo do chefe.
Cada fase tem 4 checkpoints (o gatilho é um feixe alto: passar por cima pulando também salva);
morrer 3 vezes volta ao menu.

**Chefes** no fim das fases 1–4 (o tutorial termina no troféu direto): ao entrar na arena, uma
parede fecha atrás e a barra de vida do chefe aparece no topo. Gambá Rei (3 golpes, investe e
pula), Lagarto de Fogo (4 golpes, cospe bolas de fogo), Yeti Gigante (4 golpes, rápido e
saltador) e **A Bruxa** (6 golpes, chefe final — carrega magia antes de lançar, monta na vassoura ao pular e invoca até dois sapos por vez). Quanto menos
vida, mais frequentes os ataques. Pisão e espada tiram 1 cada.

**O gatinho preto** (`Scripts/Level/Companion.cs`) anda colado no herói com um atraso de
0,05 s — ele persegue o alvo de alguns quadros atrás, então segue os movimentos sem ficar
sincronizado demais; a velocidade copia a do herói e o termo proporcional só corrige o desvio,
para ele não viver atrasado. Tem física própria: cai, enxerga buraco antes de pisar nele e
calcula a força do pulo pela altura a vencer; o teleporte só acontece fora da tela. **Ele anota
onde você bateu o pé para pular e repete o salto no mesmo ponto** (com a mesma altura; pulo
duplo vira um pulo só, mais alto), em vez de reagir ao obstáculo quando já está encostando
nele. Parado, ele tem
ócio próprio: mia aos 7 s, senta aos 12 s e dorme aos 26 s. Miado e passinhos são sintetizados
no `RetroSfx`.

**Diamantes** são a moeda: contam na HUD e a cada 50 dão uma tentativa extra.
**Frutas** curam um coração — são raras e só podem ser pegas quando você está machucado
(com a vida cheia, ficam no lugar).

**Loja do Raposo** — uma por fase, logo antes da arena do chefe (no tutorial, depois do 2º
checkpoint). Chegue perto do raposo e aperte `E` (`Y` no controle); o jogo pausa. A mesma
tecla fecha a loja. Compre com
clique ou `1` / `2` / `3`:

| Item | Preço | Efeito |
|---|---|---|
| Fruta | 15 💎 | recupera 1 coração (só se estiver ferido) |
| Vida extra | 40 💎 | +1 tentativa |
| Coração extra | 70 💎 | +1 na vida máxima, até 5 — vale até o fim da partida |

Preços e itens ficam em `Scripts/UI/ShopUI.cs` (`Itens`).

## O jogo é gerado por código

Tudo que está em `Scenes/`, `Resources/Prefabs/`, `Animations/` e `Tiles/` é **gerado** a partir dos
sprites e das definições em `Scripts/Editor/`. Não edite essas pastas na mão — mude a
definição e regere:

```
Menu Unity:  Jogo → Reconstruir tudo (cenas, prefabs, animacoes)
```

Ou pela linha de comando, **a partir da pasta do projeto** e com o Unity **fechado**
(também tira capturas de tela em `Screenshots/`):

```bash
"C:\Program Files\Unity\Hub\Editor\6000.3.21f1\Editor\Unity.exe" -batchmode -quit -projectPath . -executeMethod GameSetupWizard.ReconstruirBatch -logFile build.log
```

### Onde mexer para mudar o jogo

| Quero mudar... | Arquivo |
|---|---|
| O desenho das fases (chão, plataformas, inimigos, itens) | `Scripts/Editor/LevelDesigns.cs` |
| Quais tiles formam o chão de cada bioma | `Scripts/Editor/TileKits.cs` |
| As camadas de fundo (parallax) | `Scripts/Editor/Cenarios.cs` |
| Colisor, velocidade, animação de um prefab | `Scripts/Editor/PrefabBuilder.cs` |
| HUD, menu, pausa | `Scripts/Editor/UIBuilder.cs` |
| Máquina de estados do jogador | `Scripts/Editor/AnimationBuilder.cs` → `CriarControllerJogador` |

**Coordenadas das fases:** 1 tile = 1 unidade. `Chao(x, largura, altura)` cria um bloco
sólido a partir do chão; a superfície fica em `y = altura` (normalmente 4). `Plataforma(x, y, largura)`
cria uma plataforma flutuante cuja linha de baixo é `y`. `NoChao("Prefab", x, yChao)` põe algo
com os pés em `yChao`; `NoAr(...)` posiciona pelo centro.

## Estrutura

```
Assets/_Game/
├── Art/
│   ├── Adventurer/      herói (rvros) — um PNG por quadro
│   ├── SunnyLand/       floresta: tileset, fundo, gambá, águia, cereja, gema, props
│   ├── Grotto/          caverna: tileset, fundo, caranguejo, esqueleto, gosma, morcego...
│   ├── Winter/          inverno: tileset, fundo, raposa, yeti, coruja
│   ├── PixelAdventure/  armadilhas (serra, fogo, espinhos, trampolim), checkpoint, troféu
│   └── UI/Hearts/       corações da HUD
├── Audio/Music/         menu, floresta, caverna, inverno, castelo (.mp3)
├── Fonts/               Kenney Blocks (títulos e HUD) e Kenney Mini Square (texto), TTF + TMP gerado
├── Animations/  Resources/Prefabs/  Scenes/  Tiles/     ← gerados
└── Scripts/
    ├── Core/      GameManager, LevelManager, CameraFollow, ParallaxLayer, AudioManager, RetroSfx
    ├── Player/    PlayerController2D, PlayerHealth
    ├── Enemies/   EnemyPatrol (chão ou voador), EnemyDamage (dano + pisão)
    ├── Level/     Collectible, Checkpoint, LevelEnd, Hazard, KillZone, MovingPlatform, Trampoline
    ├── UI/        HUDController, MainMenuController, PauseMenu
    ├── Online/    RedeOnline, JogadorOnline, ObjetoOnline, SegundoPlano (Photon PUN 2)
    └── Editor/    geradores (não entram no jogo)

Assets/StreamingAssets/Video/   cutscenes (.mp4), tocadas por URL
Assets/Plugins/WebGL/           SegundoPlano.jslib (mantém o online vivo com a aba escondida)
Assets/Photon/                  Photon PUN 2 - FREE
```

`Assets/Scenes/SampleScene.unity` **não deve ser apagada**: é a base das cenas geradas,
porque traz a `Global Light 2D`. Sem ela, todo sprite fica preto no URP 2D.

## Detalhes técnicos que valem saber

- **Pixels Per Unit 16** em toda a arte: 1 tile de 16 px = 1 unidade = 1 célula do Grid.
- **Importação automática** (`SpriteImportSettings`): qualquer PNG em `Art/` vira sprite
  pixel-art (Point, sem compressão) e arquivos com `(LxA)` no nome são fatiados em grade.
- **Efeitos sonoros** são sintetizados em código (`RetroSfx`): pulo, moeda, dano, pisão,
  checkpoint, vitória, miado e passinhos do gato. Não há arquivos de SFX no projeto.
- **Luz 2D**: o gerador inclui todas as Sorting Layers na `Global Light 2D`; sem isso
  o que está em `Midground`/`Player` aparece em silhueta.
- **Input** em modo *Both*; o código usa o `Input` clássico.
- Inimigos atravessam uns aos outros (`PhysicsSetup`), para não se empurrarem para fora.

## Créditos dos assets

| Asset | Autor | Licença |
|---|---|---|
| Animated Pixel Adventurer | rvros | livre p/ uso, sem redistribuir |
| SunnyLand, SunnyLand Winter Forest, Super Grotto Escape, GothicVania Church (+ músicas) | ansimuz | livre p/ uso pessoal e comercial |
| 2D Pixel Art Witch Sprites — a Bruxa (chefe final), o feitiço e o sapo | Elthen's Pixel Art Shop | livre p/ uso pessoal e comercial com crédito; sem redistribuir |
| Pixel Adventure 1 | Pixel Frog | CC0 |
| Hearts and health bar | VampireGirl | CC0 |
| Black Cat Sprites — versão completa (gato companheiro) | carysaurus | comprada; crédito obrigatório, sem redistribuir |
| Música "platformer_level03" | Pascal Belisle | crédito requerido |
| Arte (fundo) e música do menu | feitas pelo grupo com IA generativa | — |
| UI Pack - Pixel Adventure, Input Prompts, Kenney Fonts (botões, faixas, placas, ícones de tecla, fontes Kenney Blocks e Mini Square) | Kenney | CC0 |
| Press Start 2P | CodeMan38 | OFL |
| Photon PUN 2 - FREE (rede do modo online) | Exit Games | licença do Photon / Asset Store |

A tela de Créditos do menu lista tudo isso.
