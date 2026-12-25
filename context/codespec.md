# Code Spec — Hotel Aurora

> Fonte de verdade técnica. Se o código contradiz este ficheiro, ou o código está errado ou este ficheiro tem de ser atualizado **na mesma alteração**.

---

## 1. O jogo em resumo (o que o código tem de servir)

| Elemento | Decisão |
|---|---|
| Género | Aventura narrativa 2D de terror leve, exploração + puzzles + perseguições. Sem combate direto. |
| Vista | Lateral (side-view), câmara a seguir o jogador, andares do hotel ligados por escadas, elevadores e passagens. |
| Protagonista | **Tomás** (17). Anda, corre, agacha-se, esconde-se, sobe escadas, interage, usa ferramentas. |
| Aliada | **Beatriz** (fantasma). Companheira que segue o jogador, comenta, indica atalhos, abre passagens "fantasma". |
| Mecânica central | **Lanterna do pai** — luz 2D que revela a *camada do passado*: objetos, passagens e o rosto humano dos monstros. |
| Ferramentas | Mochila de ferramentas (chave de fendas, alicate, fita isoladora…) para **desmontar/reparar** mecanismos. |
| Progressão | Cada ala tem um "responsável" (boss-puzzle). Vencer = descobrir quem foi e recuperar uma **Memória**. Alguns podem ser libertados. |
| Ameaça constante | **O Hotel vivo**: escadas que se dobram, elevadores que esmagam, espelhos dessincronizados, quartos que se desfazem. |
| Alas / bosses | Receção (tutorial) → Quartos (Governanta) → Salão de Banquetes (Chef) → Piscina (Nadador do Fundo) → Salão de Festas (Noivos) → Átrio/Bagageira (Porteiro) → Último Andar (Pai) → Coração (Cozinha do sol) → Fuga do Aurora em colapso. |
| Final | Devolver a memória da filha do fundador. Epílogo com a chave de latão. |
| Duração-alvo | 4–6 h. |
| Idiomas | PT-PT (original) e EN. Preparado para mais. |

---

## 2. Plataformas e limites

| Alvo | Notas |
|---|---|
| **Web** | WebGL2 (predefinido). WebGPU só como opção futura, nunca obrigatório. Build ≤ 60 MB comprimido no carregamento inicial (conteúdo extra via Addressables). Memória ≤ 1 GB. Sem threads. Teclado+rato e gamepad (Gamepad API). |
| **PC Windows** | Build IL2CPP x64. Teclado+rato, Xbox/PlayStation/Steam Deck. 60 fps em hardware integrado modesto. |
| **Steam** | Integração por trás de interface (`IPlatformServices`), ativa só com `STEAM_BUILD`. Achievements, Cloud Save, Rich Presence, Steam Input via Input System. |
| **Android** (decisão de 2026-12-20) | IL2CPP ARM64, Android 8.0 (API 26) ou superior, distribuído no Google Play. **Só em paisagem** (as duas orientações de paisagem, nunca retrato). Toque com o comando no ecrã de §6.1; comandos Bluetooth entram como Gamepad. 30 fps estáveis num telemóvel de gama média; a mesma regra de memória do Web (≤ 1 GB). Pacote inicial pequeno e o resto por Addressables, como no Web. Notch e cantos arredondados respeitados (safe area). Pausa automática quando a app vai para segundo plano. |

Defines de compilação:
- `UNITY_WEBGL` (automático) — caminhos específicos do browser.
- `STEAM_BUILD` — ativa Steamworks. Nunca presente em builds Web nem Android.
- `UNITY_ANDROID` (automático) — só para o que o Android não partilha com as outras plataformas (ciclo de vida da app, safe area); nunca espalhado pelo gameplay.
- `AURORA_DEV` — cheats, consola de debug, saltar níveis. Nunca em release: o Editor tem-no sempre, e o `BuildRunner` retira-o de todas as builds exceto as **(Dev)** e a APK de teste (`BuildDefines`).

---

## 3. Stack e pacotes

**Editor:** Unity **6000.6.x (6000.6.6f1)**. Não subir de versão sem decisão explícita.

| Pacote | Uso |
|---|---|
| Universal RP (2D Renderer) | Render 2D, **Light2D** (lanterna, ambientes), **Shadow Caster 2D**, Post-processing (vinheta, grão, aberração). |
| Input System (1.2x) | **Único** sistema de input. Project-wide Actions. `Active Input Handling = Input System Package (New)`. |
| Cinemachine 3 | Câmara: seguir jogador, confiner por sala, shake, mudanças de enquadramento nos bosses. |
| UI Toolkit | Toda a UI de jogo e menus (UXML + USS). uGUI só se for inevitável e justificado. |
| Localization | Strings e assets localizados (PT-PT, EN). Nenhum texto visível hard-coded. |
| Addressables | Carregamento por ala/cena; reduz download inicial no Web. |
| 2D Animation + PSD Importer | Personagens com rig de ossos (Tomás, Beatriz, bosses). |
| 2D Tilemap + Tilemap Extras | Construção das salas. Rule Tiles para paredes/chão. |
| Sprite Shape | Elementos orgânicos (piscina, tecidos, escadas tortas). |
| Timeline | Cutscenes e sequências scriptadas. |
| Test Framework | EditMode + PlayMode. |
| Newtonsoft JSON (com.unity.nuget.newtonsoft-json) | Serialização do save. |
| Só no Editor | `ai.assistant` (Unity AI; sem `ai.inference`, que é opcional e entrava nas builds pela pasta `Resources`), `pipeline` (Unity CLI), `ide.rider`, `ide.visualstudio`. |
| Steamworks.NET | Só em `STEAM_BUILD`, dentro de `Aurora.Platform.Steam`. |

**Proibido:** UnityEngine.Input, Resources/ para conteúdo novo (usar Addressables), `Find*` em runtime fora do bootstrap, `SendMessage`, singletons estáticos com estado de jogo (ver §5.3).

---

## 4. Estrutura de pastas

```
Assets/
  _Project/
    Art/            (Sprites, Materials, Shaders…)
    Audio/          (Music, SFX, Ambience, Mixers)
    Data/           (ScriptableObjects: Items, Memories, Dialogues, Rooms, Events)
    Input/          AuroraInput.inputactions  ← Project-wide
    Localization/   (String Tables, Asset Tables)
    Prefabs/
    Scenes/
      Boot.unity          (sempre carregada: serviços)
      MainMenu.unity
      Wings/              (uma cena aditiva por ala; salas como sub-cenas ou prefabs)
    Scripts/
      Core/           Aurora.Core.asmdef
      Input/          Aurora.Input.asmdef
      Gameplay/       Aurora.Gameplay.asmdef
      Hotel/          Aurora.Hotel.asmdef        (eventos do hotel vivo)
      Narrative/      Aurora.Narrative.asmdef    (diálogo, memórias, livro de hóspedes)
      UI/             Aurora.UI.asmdef
      Audio/          Aurora.Audio.asmdef
      Persistence/    Aurora.Persistence.asmdef
      Platform/       Aurora.Platform.asmdef  (+ Steam/ Aurora.Platform.Steam.asmdef, define STEAM_BUILD)
      Editor/         Aurora.Editor.asmdef    (só Editor: ferramentas, validadores, build scripts)
    UI/             (UXML, USS, Themes, Fonts)
  Tests/
    EditMode/       Aurora.Tests.EditMode.asmdef
    PlayMode/       Aurora.Tests.PlayMode.asmdef
```

Dependências entre assemblies (só neste sentido):

```
Core ← Input ← Gameplay ← Hotel
Core ← Persistence
Core ← Narrative ← Gameplay
Core ← Narrative ← Hotel
Core ← Audio ← Hotel
Core ← Platform ← Platform.Steam
UI → (Core, Input, Narrative, Gameplay via eventos)
```
`Core` não depende de nada do projeto. `UI` nunca é referenciado por gameplay. `Hotel` pode referenciar `Narrative` e `Audio` (bosses/armadilhas apontam para memórias, diálogos e cues de áudio/vfx — ver §5.4/§5.6), mas `Narrative` e `Audio` nunca referenciam `Hotel`. Como `Hotel` depende de `Gameplay` e não o inverso, qualquer coisa que o `Gameplay` precise de acionar (ex.: uma porta/escada entre salas) tem de viver no próprio `Gameplay` e falar com o `Hotel` só através de tipos partilhados em `Core` (ver §5.7) — nunca por referência direta. `Editor` (ferramentas/validadores/build scripts, nunca entra num build de jogador) pode referenciar qualquer assembly de domínio de que precise — atualmente `Core`, `Hotel`, `Gameplay`, `UI`, `Narrative`, `Persistence` e `Audio`, para o `ContentDefinitionValidator`/`LevelFlowValidator`/`LevelGeneratorWindow` (§5.6), o `RoomPlaygroundBuilder`/`AddressablesSetup` (§5.7) e o `SaveSystemSetup`/`FlagKeysGenerator` (§5.11).

---

## 5. Arquitetura

### 5.1 Arranque
- `Boot.unity` contém `GameBootstrap`, que cria e regista os serviços por ordem e depois carrega `MainMenu` aditivamente.
- O mesmo `GameObject` tem também `PlatformBootstrap` (`Aurora.Platform`), que regista `IPlatformServices` em `Start()` — nunca em `Awake()`, para correr sempre depois do `Services.Reset()` do `GameBootstrap`, já que `Aurora.Input` não referencia `Aurora.Platform` (ver §4) e por isso não pode registar este serviço diretamente.
- Também no mesmo `GameObject`: `PersistenceBootstrap` (`Aurora.Persistence`, F1-06), que regista `ISaveService` em `Start()` pelo mesmo motivo. O Boot tem ainda `DEV_DebugSavePanel` (menu de desenvolvimento, §5.11), que se autodestrói sem `AURORA_DEV`, o `HUD` (§5.12, F1-11), a caixa de diálogo `Dialogue` e o balão `AmbientBubble` (§5.13, F2-01), presentes em todas as cenas. `NarrativeBootstrap` (`Aurora.Narrative`) segue o mesmo padrão do `PersistenceBootstrap`. `LocalizationBootstrap` (`Aurora.UI`, F2-04) corre depois deles, e o `GameBootstrap` só abre o menu principal com os textos carregados.
- Em Editor, ao dar Play em qualquer cena, um `[RuntimeInitializeOnLoadMethod]` garante que `Boot` é carregada primeiro (play-from-anywhere).

### 5.2 Serviços
Registo simples em `Aurora.Core.Services` (service locator explícito, sem framework de DI):

| Serviço | Responsabilidade |
|---|---|
| `IInputService` | Expõe ações do Input System, troca de action maps, deteção de dispositivo, teclas do jogador (`Bindings`) e segurar/alternar (`Held`) (§5.21). |
| `IGameStateService` | Máquina de estados global: Boot, MainMenu, Playing, Paused, Dialogue, Cutscene, Chase, GameOver. |
| `ISaveService` | Guardar/carregar slots; abstrai disco vs IndexedDB vs Steam Cloud. Implementado por `SaveService` (`Aurora.Persistence`, F1-06, §5.11). |
| `ISceneService` | Carregamento aditivo via Addressables, ecrãs de transição. |
| `IGameFlowService` | Novo jogo, carregar, voltar ao checkpoint e ao menu, sem deixar restos de um jogo para o outro (§5.20). |
| `UIRouter` | Pilha de ecrãs e dono da pausa (§5.20). Classe de `Aurora.UI`. |
| `IAudioService` | O que o som precisa de saber e só os donos sabem: menu aberto, escondido, memória, confronto (§5.22). Implementado por `AudioDirector` (`Aurora.Audio`), no objeto `Audio` do Boot. |
| `ILocalizationService` | Textos no idioma do jogador (§5.16). Implementado por `LocalizationService` (`Aurora.UI`), registado pelo `LocalizationBootstrap`. |
| `ISettingsService` | Definições do jogador, fora do progresso; idioma, perseguição tolerante (F3-02), reduzir flashes / tremor (F3-03), volume geral, ecrã inteiro e sensibilidade da lanterna (F4-01), volumes da música, dos efeitos e do ambiente (F4-03), teclas, segurar/alternar, vibração, escala da UI, falas e setas de ameaça (F4-02), resolução, V-Sync, limite de fps, brilho e grão (F4-05). `Changed` avisa quem os aplica. Implementado por `SettingsService` (`Aurora.Persistence`), registado pelo `PersistenceBootstrap`. |
| `IVibrationService` | Vibrações curtas do comando (§5.21). Implementado por `GamepadVibration` (Input), registado pelo `GameBootstrap`. |
| `ThreatSounds` | Onde uma ameaça acabou de fazer barulho, para as setas do HUD (§5.21). Classe de `Core`, registada pelo `GameBootstrap`. |
| `IPlatformServices` | Achievements, cloud, presence. Implementações: `NullPlatform`, `WebPlatform`, `SteamPlatform`. |
| `IWorldFlagsService` | Flags do mundo (§5.5). `WorldFlagsService` guarda-as em memória; o `SaveService` exporta-as/repõe-nas (`Snapshot`/`ReplaceAll`). |
| `IRoomTransitionService` | Orquestra uma transição entre salas/alas (§5.7). Implementado por `RoomTransitionController` (Hotel). |
| `DialogueRunner` / `AmbientLineQueue` / `MemoryJournal` / `CutscenePlayer` | Conversa em curso, fila de balões (§5.13), memórias recuperadas (§5.15) e cutscene em curso (§5.23). Classes de `Aurora.Narrative`, registadas pelo `NarrativeBootstrap`. |
| `IRoomLocator` | Diz em que sala está um ponto, para o `Gameplay` não referenciar o `Hotel`. Implementado por `RoomLocator` (Hotel), registado pelo `RoomTransitionController`. |
| `IInventoryService` | Ferramentas (máx. 6) + objetos-chave e a ferramenta ativa (§5.10). Implementado por `Inventory` (Core, lógica pura), registado no `GameBootstrap`. |
| `NoiseSystem` | Leva cada ruído aos inimigos ao alcance (§5.17). Classe pura de `Core`, registada no `GameBootstrap`. |
| `ICameraDirector` | Enquadramento pedido pelo gameplay (largura por sala, zoom e espreitar do esconderijo, §5.17; tremor, §5.19). Implementado por `CameraDirector` (Hotel), na câmara da sala. |
| `IHotelDirector` | O hotel vivo (§5.19): tensão, forçar eventos no F9, registar eventos scriptados. Implementado por `HotelDirector` (Hotel), um por ala. |

### 5.3 Comunicação
- **Eventos via ScriptableObject** (`GameEvent`, `GameEvent<T>`) para comunicação entre sistemas desacoplados (ex.: `SO_MemoryRecovered`, `SO_CheckpointSaved`). **Nos builds, cada asset usado pelo Boot e por uma cena Addressable existe em duplicado** (uma cópia no executável, outra no pacote); no Editor há só uma. Por isso os ouvintes são partilhados pelo nome do asset (`EventChannel`, F2-03) — os nomes dos eventos têm de ser únicos — e qualquer outro SO que atravesse essa fronteira tem de ser comparado por `Id`, nunca por referência.
- Referências diretas por `[SerializeField]` dentro do mesmo prefab/sistema.
- O estado do jogo vive nos serviços (§5.2) e nas flags (§5.5), não em campos estáticos.

### 5.4 Dados (ScriptableObjects)
| SO | Conteúdo |
|---|---|
| `ItemDefinition` | Ferramentas e objetos-chave (id, chaves de nome/descrição, ícone, se é ferramenta, chave do comentário do Tomás quando falta). Vive em `Core` (F1-05). |
| `MemoryDefinition` | Memória recuperável: id, ala, tipo, título, 1–5 fragmentos (título, texto, fotografia) e flags ao completar (§5.15). |
| `DialogueGraph` | Conversa: nós com fala, escolhas, condições e efeitos (§5.13). Vive em `Narrative`. |
| `SpeakerDefinition` / `SpeakerCatalog` | Quem fala: id, chave do nome, retratos por expressão (§5.13). |
| `HotelEventDefinition` | Evento do hotel vivo (F3-03, §5.19): id, tipo, `HotelEventTuning` (limiar, custo, cooldown, perigoso) e se é scriptado — não confundir com `TrapDefinition` abaixo, que é um obstáculo colocado numa sala. |
| `RoomDefinition` | Sala: id, nome, se tem camada do passado, `LevelFlowDefinition` associado (§5.6). Ligações e spawn points **não** vivem aqui — são do componente `Room`/`RoomConnection` em cena (§5.7); este SO é só metadata partilhável. |
| `GuestBookEntry` | Página do livro: hóspede ou nota do pai, desbloqueada por uma flag (§5.15). |
| `GuestBookCatalog` | Tudo o que o livro pode mostrar, por ordem. |
| `EnemyDefinition` | Inimigo genérico: id, nome, sprites/Animator Controller, nível de dificuldade, objeto de identidade (prop visual ligado à revelação da lanterna — nunca uma arma de combate), parâmetros base de comportamento (velocidade, deteção — hooks para a IA da Fase 3, ainda sem lógica). |
| `BossDefinition` | Estende `EnemyDefinition`: número de fases, dados por fase (comportamento, puzzle da lanterna, condição de transição de fase), `MemoryDefinition` recuperada ao resolver, `GuestBookEntry` associado. |
| `TrapDefinition` | Obstáculo/armadilha colocável numa sala: tipo, gatilho, intensidade (narrativa — sugestão de perigo, nunca dano real), referências VFX/SFX, cooldown. |
| `CutsceneDefinition` | Cutscene: id, Timeline e se só toca uma vez por save (§5.23). |
| `MusicCueDefinition` / `SfxCueDefinition` / `VfxCueDefinition` | Referências a clips/prefabs de áudio e partículas + parâmetros (volume, loop, etc.); `MusicCueDefinition` serve a música e o ambiente das salas (§5.22); os efeitos continuam em `AudioClip` diretos. |
| `NarrativeBeatDefinition` | Fino: referencia um `DialogueGraph` existente + legendas; usado como beat de um `LevelFlowDefinition`. |
| `CreditsDefinition` | Créditos (F4-06, §5.20): duas listas, créditos e licenças, de secções com título e notas por chave, nomes e textos de licença; velocidade. Vive em `UI`. |
| `LevelFlowDefinition` | Lista ordenada de `LevelBeat` (`LevelBeatType` + as *Definition concretas de cada um) — ver §5.6. |

Todos os SO têm `id` estável (string) usado no save. **Nunca** gravar referências diretas a assets.

### 5.5 Flags do mundo
`WorldFlags` = dicionário `string → int`, acedido via `IWorldFlagsService` (`Services.Get<IWorldFlagsService>()`). Convenção de chaves: `ala.objeto.estado` (ex.: `quartos.governanta.libertada`). Desde a F1-06: `Increment`, evento `Changed(key)` (só quando o valor muda) e `Snapshot`/`ReplaceAll` para o save. As flags são a **única fonte de estado narrativo**: os objetos do mundo seguem a sua flag através de `WorldFlagBinding` (Gameplay) — `PickUp` esconde-se quando apanhado, `Mechanism` corre `OnOpened`/`OnClosed` —, incluindo quando um load muda todas as flags de uma vez. Constantes em `Core/Generated/FlagKeys.cs`, geradas por **Aurora/Generate Flag Keys** a partir de `SO_FlagRegistry` (`Data/`); nunca editar o ficheiro gerado.

### 5.6 Fluxos de nível e gerador

Cada ala do hotel conta sempre a **mesma história fixa** (ver §1 e a descrição completa do projeto) — este sistema não gera conteúdo ao calhas nem varia entre jogos. É só a forma de **montar** cada ala a partir de peças de dados reutilizáveis, em vez de código/cenas escritos à mão do zero para cada uma.

- `LevelBeatType` (enum): `Cutscene`, `Exploration`, `EnemyEncounter`, `TrapGauntlet`, `Maze`, `NarrativeInteraction`, `MiniBoss`, `BonusLevel`, `Boss`.
- `LevelFlowDefinition` (SO): sequência ordenada de beats; cada beat aponta para a(s) *Definition concreta(s) a usar nesse ponto (ex.: um beat `EnemyEncounter` aponta para uma lista de `EnemyDefinition`). Vários fluxos podem existir como assets reutilizáveis entre alas.
- Cada `RoomDefinition`/ala tem um `LevelFlowDefinition` como propriedade — é aí que se escolhe **qual** sequência de beats essa ala usa.
- `LevelGeneratorWindow` (`Aurora.Editor`, menu **Aurora/Level Generator**): ferramenta de autoria assistida. Escolhido um `LevelFlowDefinition` existente (validado primeiro por `LevelFlowValidator`), instancia um placeholder por beat na cena ativa, na ordem certa, espaçados e coloridos por tipo — até existir conteúdo real (prefabs de triggers/encontros) para cada tipo de beat. Repetir a geração substitui a tentativa anterior (`LevelFlow_Generated`), nunca acumula lixo. Corre só no Editor, nunca em runtime — não é um gerador procedimental do jogo em si.

### 5.7 Salas e transições (F1-02)

- `Room` (`Aurora.Hotel`, componente em cena): envolve um `RoomDefinition`, expõe o `Collider2D` usado como `CinemachineConfiner2D.BoundingShape2D` e resolve os `RoomSpawnPoint` filhos por id (scan ao vivo, não cacheado — só corre no momento da transição). Regista-se por id num registo estático próprio (`Room.TryGetById`), como o `Services`.
- `RoomConnection` (**`Aurora.Gameplay`**, não `Hotel` — ver §4): porta/escada/elevador/passagem. Implementa `IInteractable` (§5.8) desde a F1-03 — é o `PlayerInteractor` genérico que a deteta e aciona, não mais um trigger ad-hoc tratado à parte no `PlayerController`. Carrega um `RoomConnectionType`, um `RoomDestination` (roomId + spawnId + cena opcional para mudar de ala) e, opcionalmente, uma condição por `WorldFlags` com um `RoomDestination` alternativo.
- `RoomTransitionRequest`/`RoomDestination`/`RoomConnectionType`/`IRoomTransitionService` vivem em `Core` — é o vocabulário partilhado que permite ao `RoomConnection` (Gameplay) pedir uma transição sem o `Gameplay` ter de referenciar o `Hotel`.
- `RoomTransitionController` (`Aurora.Hotel`, implementa `IRoomTransitionService`): bloqueia input (`GameState.Transition`) → dispara um `GameEvent` de fade out → resolve o destino (`RoomTransitionResolver`, lógica pura testável) → carrega a ala nova via `ISceneService` se o destino for noutra cena → teleporta o jogador (via `PlayerController.Current`, acessor estático análogo ao `Room.TryGetById`) → troca o `CinemachineConfiner2D` → descarrega a ala antiga se o jogador saiu dela → dispara o `GameEvent` de fade in → volta a `GameState.Playing` (ou a `Chase`, se partiu de uma perseguição, F3-02). Qualquer `PlayerController.WarpTo` (portas e cenas do passado) levanta `PlayerController.Warped`, e a câmara corta para o sítio novo em vez de deslizar.
- Fade: painel UI Toolkit mínimo (`RoomFadePanel`, `Aurora.UI`), ouvido por `GameEventListener`s ligados aos `GameEvent`s `SO_RoomFadeOutRequested`/`SO_RoomFadeInRequested` — mantém o `Hotel` desacoplado do `UI`, como o resto do projeto (§5.3).
- Testado dentro da **única cena de sandbox** (`SCN_PrototypeSandbox`, `rules.md` §6): uma sub-árvore `RoomPlayground` (3 salas + câmara + transições, com chão colorido visível por sala — nunca só colliders invisíveis) construída por `RoomPlaygroundBuilder` (`Aurora.Editor`, menu **Aurora/Level Generator/Build Room Playground (F1-02)**). Este script só apaga/reconstrói a sub-árvore `RoomPlayground`, nunca a cena inteira — o conteúdo da F1-01/F1-08 ao lado fica intocado. `SCN_SandboxAnnex` (cena separada, carregada aditivamente) existe só para testar a mudança de ala (criar/destruir essa cena é o próprio teste); a sua sala fica bem afastada no espaço (x=200) para não sobrepor nada.
- **Grupo `Shared`:** um asset usado por cenas de dois grupos Addressables tem de estar neste grupo (`AddressablesSetup.SharedAssetPaths`, menu **Aurora/Addressables/Initialize**), senão fica copiado em cada pacote. O Boot, que não é Addressable, tem sempre a sua própria cópia (§5.3).
- **Importante para builds:** desde que Addressables entrou em jogo, qualquer `BuildRunner.Run()` troca `EditorUserBuildSettings.activeBuildTarget` para o alvo pedido antes de compilar — o Addressables empacota conteúdo para a plataforma ativa no Editor, não para o alvo do `BuildPlayer`. Sem isto, um build para uma plataforma X corrido a seguir a um build para Y fica com os bundles de Y lá dentro.

### 5.8 Interação (F1-03)

- `IInteractable` (`Aurora.Core`): `VerbKey` (chave de localização), `Kind` (`Press`/`Hold`), `HoldDuration`, `Priority`, `CanInteract(InteractionContext)`, `Interact(InteractionContext)`. `InteractionContext` é um `readonly struct` só com o `Actor` (o `GameObject` do jogador).
- `InteractableSelector` (`Aurora.Core`, lógica pura testável): dado um conjunto de candidatos `(IInteractable, distância)`, escolhe o de maior `Priority` e, em empate, o mais perto.
- `PlayerInteractor` (`Aurora.Gameplay`, no mesmo `GameObject` que o `PlayerController`): `Physics2D.OverlapCircle` (buffer fixo, sem alocações) à frente do jogador, no máximo a 10 Hz. Ações: `Interact` (partilhada com `Pushable`) para alvos `Press`; `InteractHold` (ação própria, sem interação do Input System anexada — ver §6) para alvos `Hold`, cujo tempo premido é medido à mão por `Time.deltaTime` contra `IInteractable.HoldDuration` do alvo atual — soltar antes do tempo reinicia o progresso sem chamar `Interact()`.
- `RoomConnection` (§5.7) implementa `IInteractable` diretamente; é o único tipo base que já existia antes da F1-03.
- Tipos base novos, todos em `Aurora.Gameplay`: `Examine` (interação `Press`; não pausa o jogo — só levanta um `GameEventString` opcional com uma chave de texto, para uma futura UI/narrativa mostrar o balão de pensamento do Tomás, `uispec.md` §3.4); `PickUp` (interação `Press`; chama `IInventoryService.AddItem` — interface vazia em `Core` até à F1-05 — e regista uma `WorldFlag`, depois desativa o próprio `GameObject`); `Switch` (interação `Press` ou `Hold` à escolha, liga/desliga ou alterna uma `WorldFlag` e levanta um `GameEvent` opcional — o "mecanismo" genérico atrás de alavancas, botões e armadilhas).
- Prompt de ecrã: `InteractionPromptPanel` (`Aurora.UI`, `UIDocument` próprio, `SO_HUDPanelSettings`): segue `PlayerInteractor.CurrentTarget` em espaço de ecrã via `Camera.WorldToViewportPoint` + `style.translate` (nunca `style.left/top`, para não forçar reflow a cada frame). Resolve a câmara ativa via `ActiveCameraResolver` (`Aurora.Core`, §5.9) — podem existir várias câmaras simultaneamente (a do Boot, a do corredor F1-01, a do `RoomPlayground` F1-02), só a de maior `depth` é a que se vê. Escondido fora de `Playing`/`Chase` (`IGameStateService`).

### 5.9 Lanterna e camada do passado (F1-04)

- `ActiveCameraResolver` (`Aurora.Core`): utilitário partilhado — resolve "a" câmara ativa pela maior `depth` entre `Camera.allCameras`. Extraído da F1-03 (`InteractionPromptPanel`) quando a F1-04 (mira do rato) precisou exatamente da mesma lógica.
- `LanternCone` (`Aurora.Core`, `readonly struct` puro e testável): origem, direção, meio-ângulo e alcance; `Contains(point)` decide se um ponto está dentro — usado tanto para a revelação visual como para a física.
- `LanternHeat` (`Aurora.Core`, classe pura testável): temporizador de sobreaquecimento — aquece com o foco ligado, arrefece sem foco, bloqueia (`IsOverheated`) durante `lockoutSeconds` ao atingir `Heat01 = 1`.
- `LanternController` (`Aurora.Gameplay`, no `PlayerController`): mira (rato inclina por deslocamento relativo — ver nota abaixo —, stick direito do gamepad por direção absoluta, ou a direção a que o jogador está virado sem nenhum dos dois), sempre recortada a ±70° da direção do jogador. Liga/desliga com `Lantern`; foco (`LanternFocus`, hold) estreita o cone, sobe a intensidade e ativa a revelação, com uma transição suave (`Mathf.MoveTowards`, não instantânea). Expõe `Cone`/`IsRevealing`/`EdgeSoftness` para qualquer `PastLayerObject` próximo. Luz: `Light2D` tipo `Point` (o "Spot" da UI do URP 2D) com sombras. Visual: `PFB_HandheldLantern` (`SPR_HandheldLantern.png`, gerado via Unity AI Assistant) como filho do mesmo pivô da luz — roda com a mira, visível sempre que `_isOn` (mesmo sobreaquecida: Tomás continua a segurá-la, só não tira luz dela). **Importante:** a rotação `0°` do `Light2D` aponta para +Y local (cima), não para +X como `Mathf.Atan2(y,x)` assume — confirmado ao vivo forçando valores conhecidos de `rotation.eulerAngles.z` e observando a direção real do cone (`0°→cima, 90°→esquerda, 180°→baixo, 270°→direita`); por isso o ângulo calculado por `Atan2` tem sempre de subtrair 90° antes de ser aplicado como `Quaternion.Euler`, senão o feixe aponta para baixo independentemente do lado para que o jogador está virado. **Mira do rato por deslocamento relativo, não por posição absoluta:** `LanternAim` (grupo `KeyboardMouse`) lê `<Mouse>/delta`, não `<Mouse>/position`. A abordagem original — converter a posição absoluta do rato no ecrã para mundo via `Camera.ScreenToWorldPoint`, seguida de `ActiveCameraResolver` — revelou-se estruturalmente pouco fiável na Game View do Editor ao longo de várias tentativas (leituras paradas/erradas, limiares de "rato parado" que ou disparavam tarde de mais ou prendiam a lanterna indefinidamente numa direção fixa sem reagir a mais movimento). Em vez de continuar a afinar limiares, a mira do rato passou a acumular um ângulo de inclinação persistente (`LanternController._mouseTiltDegrees`, sempre em sentido de mundo — positivo = inclinado para cima, **independentemente** do lado para que o jogador está virado), atualizado a cada frame por `raw.y * _mouseSensitivityDegreesPerPixel` e recortado a ±`_aimClampDegrees`. Como nunca depende de onde o cursor do SO está fisicamente (só de quanto se moveu desde o frame anterior), elimina de uma vez: a necessidade de resolver a câmara ativa para mirar, o valor-sentinela `(0,0)` de "cursor fora da Game View", e qualquer temporizador de inatividade — não há estado que possa "prender-se": cada frame só lê o deslocamento desse frame. Um rato parado simplesmente não altera a inclinação (delta zero), mantendo o feixe onde estava, como uma lanterna real. O gamepad mantém a abordagem anterior (`<Gamepad>/rightStick`, direção absoluta do stick) — não foi reportado como avariado — e o acumulador do rato é mantido sincronizado com o ângulo do gamepad sempre que o dispositivo ativo é o gamepad, para trocar de dispositivo a meio da mira sem saltos.
- **Visual da lanterna usa a mesma rotação da luz, diretamente:** `LanternController.ApplyVisual` copia `_visual.transform.rotation = _pivot.rotation` (já calculada por `ApplyLight`, que corre primeiro) — sem fórmula própria. Isto só é seguro porque o pivô do próprio sprite `SPR_HandheldLantern` foi recentrado no conteúdo visível (`TextureImporter.spritePivot`, de `(4,17)` para `(8,10)` píxeis numa imagem 15×20 — `Sprite.bounds.center` ficou em `(0,0)`); antes disso, o pivô da imagem gerada estava descentrado (~0.07-0.08 unidades, perto do ponto onde a mão segura mas com o corpo da lanterna pendurado por baixo e ao lado), o que tornava arriscado partilhar a rotação da luz diretamente com o visual.
  - **Histórico do que não resultou, para não se repetir:** (1) antes do pivô recentrado, partilhar a rotação da luz fazia o conteúdo descentrado "baloiçar" para uma posição vertical diferente em cada lado (`-90°`/`+90°` não são espelhos um do outro para uma forma descentrada) — reportado como "lanterna mais abaixo a virar para a direita". (2) Corrigida a posição com o pivô recentrado, a mesma assimetria também empurrava o conteúdo sempre para o mesmo lado em espaço de mundo (somava-se ao offset da mão de um lado, quase anulava-o do outro) — reportado como "lanterna longe do Tomás a virar para a esquerda". (3) Tentativa intermédia: dar ao visual uma rotação própria, calculada sempre "como se estivesse virado para a direita" (a partir do desvio em graus relativo à direção do jogador) e espelhada por `localScale.x` — resolvia (1) e (2), mas o vetor de referência usado (`Vector2.right` rodado pelo desvio) só tem componente no eixo Y local, e espelhar `localScale.x` não tem qualquer efeito numa componente puramente Y — por isso, ao mirar genuinamente para cima/baixo, o visual ficava sempre a apontar para o mesmo lado horizontal nos dois lados, em vez de espelhar — reportado como "a lanterna fica num ângulo oposto ao foco, virado para a esquerda". Com o pivô já recentrado (passo decisivo), nenhuma destas três é necessária: basta copiar a rotação da luz, que já é corretamente espelhada (o `direction` em si difere de sinal entre os dois lados). `localScale.x` continua a espelhar-se por `FacingRight`, agora só para inverter visualmente qualquer detalhe assimétrico da arte (ex.: uma pega desenhada para um lado), nunca para corrigir ângulo ou posição.
  - A posição do visual continua escrita explicitamente (`_visual.transform.position = _pivot.position`), não por herança de transform pai/filho — verificado por `eval`: distância visual↔pivô = 0 para desvios de 0°/±30°/±70°.
- `PastLayerObject` (`Aurora.Gameplay`): objeto com uma camada escondida do passado. `RevealMode` (`ShowWhenLit`/`HideWhenLit`/`Swap`) é só convenção de autoria — o shader mistura por conteúdo das texturas, não por este valor (uma textura transparente de um dos lados dá os efeitos Show/Hide). Revelação física opcional (`PhysicalWhenRevealed`): liga o `Collider2D` enquanto `LanternCone.Contains` for verdadeiro, com `graceSeconds` de tolerância a seguir. Revelação permanente opcional: acumula tempo revelado e, ao atingir `secondsToBecomePermanent`, fixa-se e grava uma `WorldFlag` — nessa altura ignora a câmara real e alimenta o shader com um cone "infinito", para nunca mais depender de onde a lanterna aponta.
- **Shader da revelação:** `SG_RevealPast.shadergraph` + `M_RevealPast.mat` (`Assets/_Project/Art/Shaders|Materials`) — Shader Graph URP Sprite Unlit real, autorado no Editor (não gerado por script — ver Registo da feature para o porquê), com propriedades `_ConeOrigin`/`_ConeDirection`/`_ConeHalfAngle`/`_ConeRange`/`_EdgeSoftness`/`_Focus`/`_PresentTex`/`_PastTex`/`_PastTint`. **Importante:** estas propriedades têm de ser escritas por `Material.Set*` em cada instância — `Shader.SetGlobalX` não chega a um material que já tem valor próprio para essa propriedade (todo o Shader Graph serializa um valor por omissão), por isso cada `PastLayerObject` lê `LanternController.Cone`/`IsRevealing`/`EdgeSoftness` e escreve-os no seu próprio clone do material a cada frame, em vez de a `LanternController` os difundir globalmente.
- `IRevealable` (`Aurora.Core`): `OnRevealed(float duration)` — hook para os monstros mostrarem o rosto humano (F5-02). Só a interface existe nesta feature, tal como o `IInventoryService` da F1-03 — a deteção/disparo fica para quem a consumir primeiro.

---

### 5.10 Ferramentas e mochila (F1-05)

- `Inventory` (`Aurora.Core`, implementa `IInventoryService`): ferramentas (máx. `DefaultMaxTools` = 6) + objetos-chave (sem limite), comparados sempre por `Id` (nunca por referência de asset — um save reposto por ids comporta-se igual). Eventos `ItemAdded` e `ToolEquipped` (por esta ordem); a primeira ferramenta apanhada fica logo ativa. `CycleTool(±1)` dá a volta.
- `PickUp` (Gameplay) passou a ter `ItemDefinition` em vez de uma string; se o inventário recusar (ranhuras cheias), o objeto fica no mundo.
- `ToolBelt` (Gameplay, no prefab do Tomás): liga `CycleTool` à ferramenta ativa, um passo por toque (o eixo tem de voltar a zero), só em `Playing`/`Chase`.
- `DisassembleSequence` (Core, puro): 2–4 `DisassembleStep` (`DisassembleInput` Up/Down/Left/Right/Confirm × `Presses`). Sem limite de tempo ("timing relaxado"); errar só recomeça o passo atual.
- `Mechanism` (Gameplay, `IInteractable`): exige um `ItemDefinition` (ou nenhum). Sem ele, levanta um `GameEventString` (`SO_TomasThought`) com `MissingCommentKey` e não abre. Com ele, equipa-o e troca o input para o contexto **`Mechanism`** (mapa próprio) — o Tomás fica parado, mas o jogo **não pausa** (o estado continua `Playing`/`Chase`). Se outro sistema tirar o contexto (transição, cutscene), a tentativa cai. Enquanto corre, o prompt da F1-03 mostra a sequência inteira, um símbolo por toque (feitos esbatidos, o seguinte a negrito/sublinhado), e a indicação para desistir. No fim: `WorldFlag`, `GameEvent` e `UnityEvent`.
- `PlayerInteractor` só age em `Playing`/`Chase`: o contexto `Pause` mantém o mapa Gameplay ligado por baixo do UI, e `UI/Submit` partilha o `buttonSouth` com `Interact`.
- UI: `UIScreen` (base com `Show`/`Hide`/`FocusFirst`; desde a F4-01 na pilha do `UIRouter`, §5.20) → `BackpackScreen` (`UXML_Backpack`/`USS_Backpack`, `SO_OverlayPanelSettings`, sortingOrder 10): `Backpack` abre (só em `Playing`) e põe `Paused`; navegação pelo mapa UI através do `IInputService` (`GridNavigator`, puro, 3 colunas: 6 ranhuras de ferramentas + bolsa por baixo), não pelo foco do UI Toolkit (células nunca focáveis, para não haver movimento duplo); `Submit` equipa; `Back`/`Cancel`/`Backpack` fecha. (O `ThoughtToastPanel` provisório desta feature foi substituído pelo `HudPanel` na F1-11, §5.12.)
- **Textos:** ver §5.16 (F2-04).
- Tema: `UI/Themes/Aurora.tss` importa o tema runtime por omissão do Unity e define as variáveis de `uispec.md` §1; usado por `SO_HUDPanelSettings` e `SO_OverlayPanelSettings`.
- Sandbox: sub-árvore `ToolPlayground` (`ToolPlaygroundBuilder`, menu **Aurora/Level Generator/Build Tool Playground (F1-05)**): `Room_ToolRoom` em x=150, entrada pela porta `Door_ToToolRoom` (fisicamente no lado esquerdo da `RoomA`, mas pertence a esta sub-árvore) através do `RoomTransitionController` real.

### 5.11 Save e checkpoints (F1-06)

- `Aurora.Persistence` (só referencia `Core`; usa Newtonsoft):
  - `SaveData` (`saveVersion = 1`) — slot, timestamp ISO, cena/sala/spawn do checkpoint, ids do inventário + ferramenta ativa, memórias, flags, posição da Beatriz (nula até à F2-02), tempo jogado. `SettingsData` num ficheiro à parte (`settings.json`).
  - `SaveMigrator`: cadeia de passos sobre `JObject`, um por versão; um ficheiro sem `SaveVersion` é v0. v0→v1 (de teste) converte `PlayTimeMinutes` em `PlayTimeSeconds`. Um ficheiro mais novo que o build é recusado.
  - `SaveSerializer`: nunca lança em entrada má; lê com `DateParseHandling.None` (por omissão o Json.NET converte o timestamp ISO num `DateTime` e devolve-o no formato regional da máquina).
  - `FileSaveStorage`: escreve um `.tmp` e troca-o com `File.Replace` (atómico no NTFS), guardando o anterior como `.bak`; onde `File.Replace` não existe, copia para `.bak` e move. `SaveSlotStore`: 3 slots; ler falha → `.bak` → slot vazio com aviso (`LoadOutcome`), nunca exceção.
  - `SaveService` (`ISaveService`): recolhe e repõe só por serviços do `Core` (flags, inventário via `ItemCatalog`, sala via `IRoomTransitionService` — carrega primeiro a cena da sala por `ISceneService` se não estiver aberta). PC: I/O num thread de fundo do `Awaitable`. **Web: exceção documentada ao `rules.md`** (acordada com o utilizador) — a mesma API de ficheiros corre no thread principal sobre o IDBFS (`persistentDataPath`, operações em memória, sem threads) e `WebSaveSync` + `AuroraSaveSync.jslib` (`FS.syncfs`) forçam a escrita no IndexedDB logo a seguir. `IsRestoring` está a `true` enquanto um load repõe o estado.
- `Checkpoint` (`Aurora.Hotel`, trigger): grava uma vez por visita (sair do trigger termina a visita), também ao chegar por uma porta (estado `Transition`), nunca enquanto um load restaura nem durante uma perseguição (`Chase`, F3-02). Levanta `SO_CheckpointSaved` → legenda "Progresso guardado" 1,5 s (`HudPanel`, §5.12); o sino liga-se a este evento na F4-03. A gravação "após cada confronto" é a mesma chamada `ISaveService.SaveAsync(...)`, para a F5-02.
- "Voltar ao último checkpoint" = `ReloadLastCheckpointAsync()` (recarrega o slot ativo).
- `DebugSavePanel` (`Aurora.UI`, só `AURORA_DEV`): `DebugMenu` (F9 / R3) — slot ◀▶, guardar, carregar, apagar, lista de flags, abrir a sandbox (também a partir do menu principal num build) e, desde a F1-11, "Perseguição on/off" e "Simular memória recuperada" para testar o HUD antes de existirem a F3-02 e a F2-03. A sandbox está no grupo Addressables **Dev** para isto; sai antes de um build público.
- **Aurora/Setup/F1-06 Save System** (idempotente) cria `SO_ItemCatalog`, `SO_FlagRegistry`, `SO_CheckpointSaved`, `SO_DebugPanelSettings`, põe o bootstrap e o painel no Boot e a sandbox no grupo Dev.

### 5.12 HUD de jogo (F1-11)

- `HudPanel` (`Aurora.UI`): **um** `UIDocument` no Boot (`SO_HUDPanelSettings`, `UXML_Hud`/`USS_Hud`), presente em todas as cenas. Nada é permanente (`uispec.md` §2.1): cada elemento reage a um evento discreto e sai sozinho, com tempo real (`unscaledDeltaTime`), por isso também desaparece com o jogo em pausa. O código só alterna classes; o aspeto vive todo no USS.
- **Direção visual — "papelaria do hotel podre"** (escolhida com o utilizador): cada elemento é um objeto do hotel, com arte gerada pelo **Unity AI** (modelo *Nano Banana 3*, fundo transparente) em `UI/HUD/Art/` (sprites ≤512 px, foto e vinheta ≤1024, definidos pelo setup). Fontes OFL em `UI/Fonts/`: *Limelight* (títulos) e *Cormorant Garamond* Medium/Bold (instâncias estáticas da fonte variável, cujo peso por omissão, 300, é fino demais) — a Medium é a fonte base de toda a UI via `Aurora.tss`.
  - **Ferramenta na mão** — `IInventoryService.ToolEquipped`, 2 s: etiqueta de bagagem (`SPR_HudLuggageTag`) que entra a balançar a partir do ilhó, com o ícone do item (`ItemDefinition.Icon`, desenhos a tinta `SPR_Item*`) e "Na mão: …" no campo em branco.
  - **Lanterna a sobreaquecer** — lanterna de vidro rachado (`SPR_HudLanternCracked`) entre `SO_LanternOverheatStarted` e `SO_LanternOverheatEnded`, levantados pelo `LanternController`; esbate e recupera a 1,25 Hz. O feixe em jogo tremeluz a ≤3 Hz (`_overheatFlickerHz`).
  - **Vinheta de perigo** — enquanto o `IGameStateService` está em `Chase` (o estado é a única fonte de verdade): bolor e veias (`TEX_HudDangerVignette`) que extravasam o ecrã (só a orla se vê), a "respirar" a ~1 Hz.
  - **Memória recuperada** — `SO_MemoryRecovered` (`GameEventString` com a chave do título): polaroide que desliza da direita; a foto do fragmento (desde a F2-03, pelo `MemoryJournal`; `SPR_HudMemoryPhoto` só no menu de debug) revela-se de uma névoa cor de papel em ~1,5 s, com o título escrito na margem de baixo; fica 4,5 s.
  - **Checkpoint** — `SO_CheckpointSaved`: sino de latão (`SPR_HudBell`) + "Progresso guardado" que assenta como tinta (espaçamento a fechar), 1,5 s.
  - **Item apanhado** — `ItemAdded`, 2 s, a lápis num papel rasgado (`SPR_HudTornPaper`), abaixo dos pés das personagens para nunca as tapar. Uma ferramenta que vai logo para a mão mostra só a etiqueta. Os comentários do Tomás (`SO_TomasThought`) passaram para o balão sobre a cabeça dele na F2-01 (§5.13).
- O prompt de interação (F1-03) continua a ser um `UIDocument` próprio, mas no mesmo `SO_HUDPanelSettings` — ou seja, no mesmo painel/camada HUD; segue uma posição no mundo a cada frame, os elementos acima não.
- **Aurora/Setup/F1-11 HUD** (idempotente): cria os eventos, define as importações da arte e os ícones dos itens, põe o `HUD` no Boot e liga os eventos da lanterna no prefab do Tomás e o evento de memória de teste no menu de debug.
- **Nota de Editor:** alterar o UXML/USS do HUD durante o Play reconstrói a árvore e o `HudPanel` fica com referências antigas — reiniciar o Play depois de mexer no HUD.

### 5.13 Diálogo e balões (F2-01)

- **Dados (`Aurora.Narrative`):** `DialogueGraph` = lista de `DialogueNode` (`Id`, `SpeakerId`, `LineKey`, `PortraitVariant`, `NextId`, `Choices`, `Conditions`, `Effects`). Um nó cujas condições falham é **saltado** e segue-se o seu `NextId`: falas condicionais são nós encadeados. Todas as saídas são explícitas: `end` termina; vazio é erro do validador.
- `DialogueRules`: condições `FlagEquals`/`FlagAtLeast`/`HasItem`/`HasMemory` e efeitos `SetFlag`/`GiveItem`/`RaiseEvent`/`StartTimeline`. `HasMemory` lê a flag `memoria.<id>.recuperada`, que a F2-03 tem de gravar. `StartTimeline` toca uma cutscene quando a conversa acaba (§5.23).
- **Escolhas registadas:** cada escolha grava `dialogo.<graphId>.<nodeId>` = posição (a partir de 1) na lista do nó. Por isso, depois de publicado, nunca reordenar escolhas: acrescentar no fim.
- `DialogueSession` (pura) percorre o grafo; `DialogueRunner` junta-lhe o `GameState.Dialogue` e volta a `Playing` no fim. Só arranca a partir de `Playing`. `Skip` salta até à próxima escolha ou ao fim e corre os efeitos das falas saltadas.
- **UI:** `DialoguePanel` (`SO_DialoguePanelSettings`, sortingOrder 5, entre HUD e Overlay; `UXML_Dialogue`/`USS_Dialogue`) com `TypewriterText`: a parte por escrever fica transparente no próprio texto, para as palavras não mudarem de linha a meio. O primeiro `Advance` completa a fala, o segundo avança.
- **Balões:** `AmbientLineQueue` (prioridade mais alta primeiro e interrompe; repetidas não se acumulam; quem espera mais de 8 s é descartado) desenhada pelo `AmbientBubblePanel` (no painel do HUD) sobre o `SpeakerAnchor` de quem fala. Só corre em `Playing`/`Chase`.
- **No mundo (`Aurora.Gameplay`):** `DialogueTrigger` (`IInteractable`, `interact.talk`) e `AmbientLineTrigger` (zona, opcionalmente uma vez por save através de uma flag).
- **Editor:** `Aurora/Validate Dialogues` (sem saída, ligações inexistentes, ids repetidos, nós inalcançáveis, textos/retratos em falta), Inspector com o guião em português e `Aurora/Setup/F2-01 Dialogue` (idempotente; reconstrói só a sub-árvore `DialoguePlayground`, dentro da `RoomA` da sandbox).
- **Arte:** `UI/Dialogue/Art/` (Unity AI). Os retratos são **em tons de cinzento** e todas as expressões de uma personagem têm o mesmo recorte, para a cara não saltar. Novas expressões: usar o retrato neutro como imagem de referência.

### 5.14 Beatriz (F2-02)

- `PFB_Beatriz` = `BeatrizController` (comportamento) + `BeatrizVisual` (pose, transparência, balançar, brilho e faíscas) + `SpeakerAnchor`. Sem colisor nem física: atravessa paredes. Acesso por `BeatrizController.Current`, como o `PlayerController.Current`.
- **Seguir:** mola (`SmoothDamp`) atrás do Tomás; quando ele se vira, ela fica onde está (para ele a poder encarar) e só troca de lado depois de ele andar 0,9 unidades na nova direção; a mais de 6 unidades (mudança de sala, load) reaparece ao lado dele. O save não guarda a posição dela: só as flags.
- **Feixe:** com a luz normal, o destino dela é sempre desviado para fora do cone da lanterna (`BeamAvoidance`, puro) e, se for apanhada lá dentro ao virar o Tomás, sai mais depressa (`SecondsInBeam` < 0,5 s, testado).
- **CallBeatriz:** `HintPoint` (prioridade, condições do diálogo, fala normal e fala clara) escolhido por `HintSelector` entre os da sala atual. Ela **guia**: nunca se afasta mais de 2,2 unidades do Tomás, para estar sempre à vista, e aponta até lá chegar. `HintCalls`: 20 s entre chamadas; a partir da 3.ª na mesma sala usa a fala clara.
- **`GhostPassage`** (`IInteractable`): a Beatriz entra, sai no `Exit` e grava a flag; a flag é que abre (`OnOpened`/`OnClosed`), por isso um load repõe o estado.
- **Lanterna:** se estiver à frente do Tomás e ele usar o foco, ela vem para a luz (até 2,5 s; volta a aceitar 3 s depois de ele largar o foco). Com o foco nela, fica opaca e muda de pose 2,5 s. Na primeira vez (`beatriz.lanterna.primeira`) corre um `DialogueGraph`; depois, falas curtas com 45 s de intervalo. Como o jogo é em cinzentos, "humana" quer dizer nítida e sólida, não cor de pele.
- **`BeatrizTrigger`:** comentário por zona, uma vez por save. Passa por `BeatrizController.Say`, que cala as piadas em `Chase` (e não gasta a flag); só `isWarning` é dito nessa altura.
- **Perseguições:** vai à frente e mais alta, a apontar; `SetEscapeDirection` é para a F3-02. **Desaparecer:** `Fading01` (F6-06) baixa a opacidade, cala as piadas a partir de 0,5 e tudo em 1.
- **Arte:** `SPR_Beatriz_Float/Point/Human` (Unity AI, reduzidos a 48×48 com a paleta de 4 tons do Tomás e contorno de 1 px). As ilustrações ficam só nos diálogos.
- **Aurora/Setup/F2-02 Beatriz** (idempotente) cria o prefab e a sub-árvore `BeatrizPlayground` da sandbox (pistas e passagem fantasma, tudo na RoomA).

### 5.15 Memórias e livro de hóspedes (F2-03)

- **Estado só em flags:** `memoria.<id>.fragmento<n>` (n a partir de 1), `.recuperada` (completa; é o que `HasMemory` lê), `.vista` (cena já passada) e `sala.<id>.visitada` (gravada pelo `Room` enquanto o Tomás lá está). Depois de publicado, nunca reordenar fragmentos.
- `MemoryJournal` (`Narrative`) grava fragmentos e avisa o HUD; `GuestBook` (`Core`, puro) decide, só a partir das flags, o que o livro mostra.
- **No mundo (`Gameplay`):** `MemoryFragmentPickUp` e `GuestBookPickUp` (nota ou página; abre o livro nela por `SO_GuestBookOpenRequested`), ambos `FlagCollectible`.
- **`MemoryScene`:** quando a memória está completa e por ver, em `Playing`, espera 3 s, faz o fade de mudança de sala e mostra a raiz `Past` **por cima** da sala atual. A Beatriz e o `PlayerInteractor` ficam desligados. Acaba ao tocar na saída e devolve o Tomás ao sítio onde estava. Sair do jogo a meio repete a cena; um load a meio repõe logo o presente. Não usa Timeline (F4-04).
- **`GuestBookScreen`** (Boot, `SO_OverlayPanelSettings`, pausa): Memórias, Hóspedes, Notas do pai, Planta. Uma fotografia em falta diz que falta; a página da Beatriz (`BlankUntilUnlocked`, flag `beatriz.nome.lido`) não diz nada. A planta desenha as `RoomDefinition` (`IPlanRoom`: piso e retângulo 0..1) já visitadas e marca a sala atual.
- **Cor:** o jogo é em cinzentos; as fotografias e o passado são em **sépia**.
- **Aurora/Setup/F2-03 Guest Book** (idempotente) cria os dados, o livro no Boot e a sub-árvore `MemoryPlayground` (RoomA).

### 5.16 Localização (F2-04)

- **Idiomas:** `pt-PT` (origem) e `en` (inglês britânico: *lift*, *ground floor*). "Aurora", "Tomás" e "Beatriz" não se traduzem.
- **Tabelas** em `Assets/_Project/Localization`, uma por tema: `UI`, `Items`, `Memories`, `GuestBook`, `Hints`, `Dialogue_Common` e uma `Dialogue_<Ala>` por ala. Uma tabela nova tem de entrar em `LocalizationService.TableNames` (há um teste). As chaves são únicas em **todas** as tabelas, porque o código procura só pela chave.
- `LocalizationService` (`Aurora.UI`) carrega todas as tabelas com `GetTableAsync` e lê-as de forma síncrona. Nunca `WaitForCompletion` nem `handle.Task`, que o Web não suporta. O português é carregado por baixo do idioma escolhido: um texto por traduzir aparece em português, nunca como chave. `UiText` é o atalho dos painéis.
- **Arranque** (`LocaleChooser`, puro): idioma guardado → idioma do sistema ou do browser → `pt-PT`. No Web só conta `Application.systemLanguage`.
- **Troca:** `ILocalizationService.SetLocaleAsync(code)` muda, guarda em `settings.json` e levanta `Changed`. Todo o painel que mostre texto subscreve `UiText.Loaded` ou compara `UiText.Version`. Troca-se nas Opções.
- **Variáveis:** `UiText.Format(key, …)` com `{0}`, `{1}`. Nunca juntar pedaços de frase em código.
- **CSV:** `Aurora/Localization/Export CSV` e `Import CSV`, um ficheiro por tabela em `Localization/` (raiz do projeto), UTF-8 com BOM. Importar acrescenta chaves e tabelas, nunca apaga; textos com `{0}` ficam Smart.
- **Relatório:** `Aurora/Localization/Report`. Erros: sem tradução, variáveis diferentes, chave repetida ou inexistente. Avisos: chave órfã, tradução com mais de 140 % do original. O teste `Project_HasNothingToReport` exige-o vazio.
- **Aurora/Setup/F2-04 Localization** (idempotente): cria o idioma inglês, importa os CSV e põe o `LocalizationBootstrap` no Boot.

### 5.17 Esconderijos e furtividade (F3-01)

- **Lógica pura em `Core/Stealth`:** `Perception` (medidor de suspeita 0–1 e estados `Idle → Suspicious (0,3) → Searching (0,6) → Alert (1)`), `PerceptionSettings` (vive no `EnemyDefinition`), `StealthVisibility`, `BreathHold`, `Noise`/`NoiseKind`/`NoiseSystem`. Números de partida do Realizador, para afinar a jogar.
- **Visibilidade:** escondido 0; agachado 0 no escuro e 0,5 na luz; de pé 0,35 no escuro e 1 na luz; a correr ×1,25; lanterna acesa 2,5 (substitui tudo). "Luz" = dentro de uma `LitZone`. Multiplicada pela distância (1 até 2 u, 0,4 no limite da visão).
- **Justiça (regras do Realizador):** nunca visto através de paredes (linha de vista do olho, a 1,4 u, ao centro e à cabeça do Tomás); a visão (5 u) é sempre menor que meia largura da câmara menos 0,5: cada `Room` diz quantas unidades têm de se ver de cada lado (`MinVisibleHalfWidth`, 5,7 na sandbox) e o `CameraDirector` alarga a câmara conforme o formato do ecrã (16:9, 16:10, janela do browser), avisando o confiner (`InvalidateLensCache`); antes de Alert há sempre pelo menos 0,4 s legíveis de suspeita, exceto encontrão (≤ 0,6 u); o ruído sozinho nunca dá Alert; nada é aleatório. O medidor vê-se no corpo do inimigo (inclina-se), não no HUD.
- **Ruído:** um evento por passo (`PlayerStealth`): andar 2 u (`Quiet`), correr 5 u (`Loud`), agachado nenhum; `FloorSurface` multiplica (madeira velha ×1,5, vidro ×2 e sempre `Loud`), com teto de 8 u. `FallingObject`: 6 u. Uma parede pelo meio corta o alcance para metade. As distâncias de ruído e de "perto" medem-se ao longo do chão.
- **`HidingSpot`** (`IInteractable`, `interact.hide`): entrar demora 0,4 s (até lá o Tomás continua visível no ecrã e para os inimigos; só depois o corpo desaparece). O toque que o fez entrar nunca o faz sair (ignora-se esse frame e tudo antes de estar dentro); a câmara aperta ×0,85 e `Move` espreita 2 u (o armário mostra a porta entreaberta). Toque curto (< 0,2 s) sai; segurar prende a respiração (`BreathHold`: só com um inimigo a 3 u ou menos, até 4 s; soltar com ele a 1,5 u ou menos, ou ficar sem ar, é um arquejo `Gasp` que dá Alert de perto; 1,5 s de recuperação). Escondido sem prender, com um inimigo a 1,5 u ou menos, a respiração ouve-se. **Dentro do esconderijo o prompt da F1-03 mostra como sair e como prender a respiração, a barra do ar que resta, "Já não aguentas…" no último segundo e "Ouvem-te respirar!"** — a alternativa visual aos sons (`uispec.md` §3.8). A lanterna apaga-se ao entrar e volta como estava ao sair. Qualquer `WarpTo` (load, porta, cena do passado) tira-o primeiro do esconderijo.
- **Esconderijos conhecidos:** definidos no `HidingSpot` (lista de ids, não flags: o que um inimigo aprende perde-se ao carregar, desvio à ficha aceite para a F3-01) (com sinal no mundo, como marcas no chão) ou aprendidos quando o inimigo vê o Tomás entrar. O inimigo verifica-os ao passar e ao procurar; **prender a respiração salva também aí**.
- **`StealthEnemy`** (Hotel, `INoiseListener`): patrulha entre pontos (1,4 u/s, 2 s em cada ponta), desconfiado pára e vira-se, à procura vai ao último ponto conhecido (1,8 u/s), olha para os dois lados e verifica esconderijos; em Alert levanta `SO_EnemyAlerted`, fica 3 s a olhar e volta a procurar (ligar o Alert a uma perseguição fica para quem o pedir, F5/F6). Gizmos do cone e do encontrão.
- `Services.Unregister<T>(instance)` (Core): um serviço que vive num objeto de cena (o `CameraDirector`) sai do registo quando o objeto é destruído.
- **Som:** `AudioClip` diretos (os passos num `FloorSurface` usam o volume dele: o chão que range ouve-se mais alto) (passos, esconderijo, respiração, sinais do inimigo).
- **Aurora/Setup/F3-01 Stealth** (idempotente) cria os dados do inimigo de teste, o evento, os passos no prefab do Tomás e a sub-árvore `StealthPlayground` (sala em x=260, porta na RoomA). **Aurora/Level Generator/Add Camera Director** liga o diretor de câmara à câmara da sandbox existente.

### 5.18 Perseguições (F3-02)

- **Lógica pura em `Core/Chase`:** `ChaseSettings` (números de partida do Realizador, por perseguição), `ChaseElastic` (velocidade-alvo, aceleração, captura, atraso dos obstáculos) e `CaughtLines` (frase do hotel).
- **Elástico:** base 4,1 u/s (o Tomás corre a 4,5); a 2 u ou menos abranda para 3,6 (o "quase-apanhado"); entre 2 e 5 u sobe de 3,6 para 4,1; acima de 5 u só acelera **fora do ecrã**, até 5,4. Com o Tomás num `Mechanism` desce para 2,5. Aceleração 4 u/s², captura a 0,6 u, começa 4,5 u atrás (visível, com a câmara adiantada 1 u) e espera 1 s. Nada é aleatório.
- **Modo tolerante** (`ISettingsService.TolerantChase`, em `settings.json`; nas Opções → Acessibilidade): todas as velocidades ×0,85, abranda 1 u mais cedo, captura a 0,45 u e os obstáculos seguram ×1,5. Lido uma vez por tentativa (início e cada recomeço).
- **Várias salas:** as salas de uma perseguição ficam seguidas ao longo de x, por isso linhas e obstáculos comparam-se por x do mundo, no sentido da fuga (`_escapeDirection`, direita ou esquerda). Uma porta durante a perseguição faz `Chase → Transition → Chase` (o `RoomTransitionController` volta ao estado de onde partiu). O perseguidor entra atrás do Tomás: mesma distância, entre 3 u e a distância de partida, 0,8 s depois — só numa mudança de sala real (estado `Transition`), não noutros teletransportes. Só se põem portas para a frente, e essas atravessam-se **a correr** durante a perseguição (`RoomConnection._walkThroughInChase`: entrar no trigger em `Chase` ativa-a; fora da perseguição continua a ser **E**) — ninguém pára para carregar numa tecla com alguém atrás.
- **`ChaseObstacle`** (Gameplay, `IInteractable`): `Idle → Blocking → Spent`. O perseguidor pára 0,45 u antes de um obstáculo a bloquear (só quando corre no sentido da fuga) e força-o ao fim do atraso (porta 3 s, carrinho 2 s, ferramenta 4 s). O de ferramenta aponta para um `Mechanism` noutro objeto (o `PlayerInteractor` só vê um `IInteractable` por objeto) e bloqueia quando ele fica feito. Cada obstáculo pode ter a sua fala de aviso da Beatriz (`HintLineKey`). O estado é transitório, não vai para o save.
- **Fôlego:** em `Chase` correr não gasta fôlego (`PlayerMotor.Tick(..., tireless)`), porque o elástico conta com o Tomás a correr. Fora da perseguição, sem fôlego ele recupera mesmo com o Run premido e volta a correr a 30 % (`PlayerMovementConfig.BreathResumeFraction`).
- **`Chaser`** (Hotel): corre só em x, só se mexe em `Chase`, com passos e respiração em loop. Encostar-se a ele apanha mesmo enquanto espera para arrancar.
- **`ChaseSequence`** (Hotel): linha de partida, ponto de recomeço, meta e/ou flag de vitória ("fechar Y", `_finishFlag`). Só arma entre as linhas (entrar pelo lado da meta não começa nem ganha), se não estiver ganha (`perseguicao.<id>.concluida`) e, se definido, com o Tomás a ter a ferramenta do obstáculo de ferramenta. Ao começar: `Chase` (vinheta), câmara adiantada 1 u para onde se foge, a Beatriz aponta (`SetEscapeDirection`) e avisa (`beatriz.chase.*`, sempre `isWarning`). **Apanhado:** `GameOver`, `SO_ChaseCaught` com a chave da frase; aos 0,5 s (ecrã já escuro) repõe obstáculos, flags da própria perseguição (`_ownedFlags`), fila de balões, o Tomás no recomeço (por `IRoomTransitionService.PlaceInstantly`, que também muda a câmara de sala) e o perseguidor atrás; aos 2,3 s `SO_ChaseRestarted` e `Chase` outra vez; a Beatriz diz uma fala de regresso (`beatriz.caught.*`, também `isWarning`: é ela a recebê-lo de volta, passa o filtro das piadas). **Interrompida:** se outro sistema tirar o jogo da perseguição (um load, um menu, o F9) ou se a sequência for desligada, o perseguidor sai, a câmara e a Beatriz voltam ao normal, o ecrã do apanhado levanta-se, nunca fica preso em `GameOver`, e a perseguição volta a armar. Telemetria local só com `AURORA_DEV`: `perseguicao.<id>.apanhado` e consola; `perseguicao.apanhado.total` existe sempre (escolhe a frase).
- **Frase do hotel:** a 1.ª captura é sempre `hotel.caught.01`; depois as outras por ordem, nunca a mesma duas vezes seguidas; `hotel.caught.10` só depois da flag `memoria.tomas.fragmento2` (configurável no Inspector).
- **Durante a perseguição:** o checkpoint não grava (e, como a visita só acaba ao sair do trigger, um checkpoint dentro da rota também não grava logo depois de ganhar) e os esconderijos não aceitam o Tomás. Transições novas: `Paused → Chase`, `GameOver → Chase`, `Chase → Transition`, `Transition → Chase`.
- **`CaughtPanel`** (UI, Boot, `SO_OverlayPanelSettings`, `UIDocument.sortingOrder` 100): a tinta sobe em 0,35 s, o cartão de registo (`UI/Caught/Art/SPR_CaughtRegisterCard.png`, Unity AI) assenta e a frase fica legível a ~0,6 s, nas linhas, longe da chave; sai ao `SO_ChaseRestarted` (~2 s de ecrã, `uispec.md` §3.9). Sem menu e sem imagem do que aconteceu.
- **Aurora/Setup/F3-02 Chase** (idempotente): eventos, flags no registo, o `CaughtPanel` no Boot e a sub-árvore `ChasePlayground`: três salas de 24 u a partir de x=308, passo 26 (`CreateRoom` aceita a largura) — corredor (`ChaseRoom`: chave de fendas a 3, partida a 6, recomeço a 7, porta a 16), átrio do elevador (`ChaseRoom2`: grade a 12, direita + confirmar com a chave de fendas) e passagem de serviço (`ChaseRoom3`: carrinho a 8, meta a 20, saída iluminada). Portas para a frente no fim de cada sala, com candeeiro; entrada pela RoomA (x local 20). `MinVisibleHalfWidth` 5,7 (o mesmo enquadramento da sala de furtividade).
- **Arte e som:** `SPR_ChaseDoor`, `SPR_ChaseLiftGate`, `SPR_ChaseLuggageTrolley` (2 frames: livre/bloqueado) e os `SFX_Chaser_*`, `SFX_Door_*`, `SFX_Gate_Jam`, `SFX_Trolley_Fall`, `SFX_Chase_Stinger`, `SFX_Caught` (ElevenLabs), tocados diretamente (§5.22). Sem música (F4-03) nem voz.

### 5.19 Hotel vivo (F3-03)

- **Lógica pura em `Core/HotelEvents`:** `HotelDirectorLogic` (tensão 0–1, cooldowns, escolha), `HotelEventTuning` (limiar, custo, cooldown do tipo, perigoso), `HotelEventKind`, `HotelDirectorInput`, `IHotelDirector` (serviço: `Force` para o F9, `RecordScripted`, `Restarted`).
- **Tensão:** sobe +0,006/s na sala (0 → 0,6 em ~100 s), +0,1 ao entrar numa sala nova, com o ruído do Tomás (Quiet 0,01, Loud 0,04, Gasp 0,1; no máximo +0,1 por janela de 2 s) e +0,01/s com o foco da lanterna a revelar o passado ("o hotel reage a quem se lembra"); escondido desce 0,01/s até 0,2; ao mudar de sala ×0,8; depois de um load ou de um apanhado fica a 0,15. Salas calmas (no `HotelDirector`) ficam no máximo a 0,3.
- **Ritmo (números de partida, afinados na simulação de 10 min):** campainha/vozes limiar 0,35, custo 0,15, 60 s; espelho 0,45/0,15/90 s; corredor 0,5/0,2/120 s; escada 0,6/0,5/75 s; elevador 0,7/0,5/120 s; quarto que se desfaz só scriptado. Cooldown global 45 s depois de um evento ambiente e 60 s depois de um perigoso; no máximo 2 por minuto. Os ambiente gastam pouca tensão para ela continuar a subir até aos perigos: ~11 eventos em 10 min, 3 perigosos (teste `TenMinutes_…`). Nada é aleatório: dos elegíveis ganha o mais atrasado (tempo desde o último ÷ cooldown), empate pela ordem; o último tipo nunca se repete.
- **Nunca dispara** fora de `Playing` (diálogo, cutscene, perseguição, transição, apanhado, pausa), com uma `MemoryScene` a correr, durante um load, nos primeiros 8 s numa sala (5 s depois de um load, 10 s depois de um recomeço), nem com outro evento a decorrer. Nada perigoso escondido, num `Mechanism` ou com um `StealthEnemy` a 8 u ou menos desconfiado (ou 3 s depois de um Alert). Campainha e vozes esperam 2 s sem balões da Beatriz. Os scriptados contam para os cooldowns.
- **`HotelEvent`** (Hotel, base): o diretor chama `Trigger()`. Ambiente começa logo; perigoso só **arma** e começa quando o Tomás entra no seu sítio (20 s, ou desarma sem custo). `Happened` só quando começa mesmo. `WarnFirstTimes`: a Beatriz avisa nas 2 primeiras vezes de cada perigo (`hotel.aviso.<tipo>`), sempre `isWarning`. Vocabulário fixo: perigo = chiar metálico + pó + luz fria; o pai = luz quente e rítmica.
- **Eventos-base:**
  - `FoldingStairEvent` — com o Tomás a meio de uma `StairZone` (progresso 0,2–0,8, extremo perto, nenhum inimigo a 4 u da base): rangido e pó, os degraus inclinam de 10° a 35° em 1,5 s; ainda lá, escorrega até à base (`PlayerController.SlideDownStairs`, 6 u/s, cambaleia 0,6 s, ruído Loud de 6 u). Nunca apanhado. Volta ao normal 4 s depois.
  - `FearfulLiftEvent` + `LiftPanel` — a 1.ª viagem é sempre a inofensiva (treme, a luz oscila a 2 Hz, o mostrador sobe e volta: recusa; grava `elevador.<id>.assustado`); só depois o diretor pode armar a que esmaga: 1 s dentro com as portas abertas → chiar, luz fria, portas 30 % em 1,5 s e o resto em 1 s; fora da cabine até 2,5 s está salvo; dentro → baque e o apanhado partilhado (`HotelCaught`, `SO_ChaseCaught`/`SO_ChaseRestarted`, recomeço por `PlaceInstantly`, volta a `Playing`).
  - `HauntedMirrorEvent` — o reflexo é o sprite do Tomás atrás de uma `SpriteMask` do vidro, com um buffer de poses (sem alocações); disparado: 2 s certo, atraso até 0,4 s, quando ele pára continua a andar 0,5 s, fica 3 s a olhar e volta ao sítio. Espelho de solução (scriptado): parado 1,5 s à frente mostra o passado em sépia.
  - `ChangingCorridorEvent` — numa `RoomConnection` condicional por flag (0 = destino habitual, 1 = o outro): só troca se o Tomás já conhece a porta (visitou o destino), está fora do ecrã (+1 u) e passaram 3 s desde que ele saiu dela. Grava a flag (persiste no save). O outro lado tem sempre caminho de volta; a Beatriz comenta à chegada (`BeatrizTrigger`).
  - `CollapsingRoomEvent` — scriptado, uma vez por sala: quando a flag do objetivo fica a 1, silêncio, gemido e pó, tremor, a Beatriz aponta a saída, e a 1 s começa uma `ChaseSequence` (`StartNow`) cujo perseguidor é a frente de colapso. Ganho → `quarto.<id>.desfeito`, e a porta passa a levar ao destino alternativo.
  - `BellVoicesEvent` — campainha do lado do balcão (às vezes toca duas vezes) ou um sussurro que quase diz "Tomás" (modelo de SFX, sem voz de personagem) do lado oposto ao que ele anda; uma vez em cada duas a Beatriz diz "Não fui eu.". Nunca é ruído para inimigos.
- **Avisos do pai (`ElectricalHint`, Gameplay, conteúdo — o diretor nunca o dispara):** lâmpadas quentes com a assinatura curto-curto-longo (0,2/0,2/0,2/0,2/0,8 + 1,2 s, ≤ 2,5 Hz), em cascata de 0,4 s no sentido do caminho; a primeira vez a Beatriz repara. Chegar à última lâmpada (sobre a tomada que faísca, junto à conduta com a ferramenta escondida) grava `pai.aviso.<id>.reconhecido`. Duas notas do pai: `pai_luzes` (apanhada antes, ensina o padrão) e `pai_faiscas` (desbloqueada pelo reconhecimento).
- **Conforto (`ISettingsService.ReduceFlashes` / `ReduceCameraShake`, em `settings.json`; nas Opções → Acessibilidade):** com flashes reduzidos nenhuma luz se apaga de todo (60 %) e as faíscas são menos, mas o ritmo do pai mantém-se; com tremor reduzido não há tremor de câmara (`ICameraDirector.Shake`) e o objeto treme menos. Nada pisca acima de 3 Hz em caso nenhum.
- **Sandbox:** o `HotelDirector` da `HotelPlayground` tem `tensionRiseScale` 6 e o painel ligado, para os eventos chegarem enquanto se testa; numa ala real é 1 e sem painel.
- **Degraus (`StairKind.Steps`):** sobem-se e descem-se a andar (esquerda/direita, F3-03); as escadas de mão continuam com cima/baixo.
- **F9 (`AURORA_DEV`):** "Forçar evento ◀▶" dispara (ou arma) o primeiro evento desse tipo na sala do Tomás, ignorando a tensão; o `HotelDirector` mostra a tensão, os cooldowns e os últimos eventos no canto.
- **Aurora/Setup/F3-03 Hotel Events** (idempotente): `SO_HotelEvent_<Tipo>` em `Data/HotelEvents`, as duas notas do pai no catálogo do livro e a sub-árvore `HotelPlayground`: nove salas de 24 u a partir de x=420 (passo 26) — escada, elevador, espelhos, corredor A/B/C, quarto que se desfaz, campainha e vozes, sala elétrica (calma) — com portas em cadeia, entrada pela RoomA (x local 7) e um `HotelDirector`. Os eventos são objetos de cena montados pelo construtor (com `HotelEventDefinition`); prefabs por ala ficam para as features de conteúdo.
- **Arte e som:** `SPR_FoldingStairPieces`, `SPR_FearfulLift`, `SPR_HauntedMirror`, `SPR_ElectricalHint` (Unity AI, à escala dos sprites: o Tomás tem ~0,48 u) e 14 `SFX_` (ElevenLabs), tocados diretamente (§5.22).

### 5.20 Menus, pausa e opções (F4-01)

- **`UIRouter`** (UI, classe pura registada como serviço no primeiro uso): pilha de `UIScreen`. Só o de cima lê input (`UIScreen.ReadsInput`, nunca no frame que o abriu ou destapou); fechar o de cima devolve o foco ao anterior (`Cover`/`Uncover`). É o router que pausa: guarda `Playing` ou `Chase` ao abrir o primeiro ecrã e volta a esse estado ao fechar o último. Recusa abrir em diálogo, cutscene, transição ou durante um carregamento. A mochila e o livro passam por ele.
- **Um ecrã fechado** tem de ter `visibility: hidden` ou `display: none`; só `opacity: 0` continua a apanhar o rato por cima dos outros. O `ClosedScreensPlayModeTests` verifica-o: um ecrã novo entra na lista dele.
- **`MenuScreen`** (base dos menus): `MenuEntry` (elemento, ação, ajuste, disponível) percorridas com o mapa UI (`MenuNavigator`, puro, salta o que não está disponível; repete ao segurar), rato como extra, etiquetas com a chave no `userData`, sons por `MenuSounds`. `MenuScreen.Find<T>()` dá o ecrã de cada tipo.
- **No Boot**, objeto `Menus` (`UXML_Menus`/`USS_Menus`, camada Overlay, `sortingOrder` 50: acima da mochila e do livro, abaixo do apanhado): `PauseScreen`, `OptionsScreen`, `SlotsScreen`, `ConfirmScreen` (foco sempre na resposta segura), `CreditsScreen`, `LoadingCurtain`, `SettingsApplier`, `MenuSounds`. **Na cena `MainMenu`**: `MainMenuScreen` (aviso de conteúdo uma vez por sessão, fachada, lista).
- **Fachada:** `TEX_MenuNight` cobre o ecrã; `TEX_MenuFacade` é um quadrado da altura do ecrã, à direita (em 21:9 só aparece mais céu). Cada janela é um recorte de `TEX_MenuWindows` por cima da fachada apagada, com 1,4 s de transição, 2–4 s entre elas e sem se apagar. Os 13 retângulos estão no `MenusSetup`.
- **`IGameFlowService`** (`GameFlowService`, Core; registado pelo `GameBootstrap`): novo jogo, carregar, voltar ao checkpoint e voltar ao menu. Limpa cenas (`ISceneService.UnloadAllExceptAsync("Boot")`), flags e inventário entre jogos. Um jogo novo grava logo (`ISaveService.StartNewGameAsync`) e entra pelo mesmo caminho de um carregamento. O início está no `GameBootstrap._newGameStart`: a **sandbox**, até existir o Prólogo (F5-01). Conta tempo real, porque a pausa pára o relógio. Uma cena ou um save em falta, ou uma exceção a meio, devolve ao menu com um aviso (`TakeFailure`, `ConfirmScreen.Tell`). Um jogo novo escreve por cima do antigo sem o apagar antes: se a escrita falhar, nada se perde. Um save ilegível aparece como "Ilegível", nunca como "Vago".
- **Opções:** só o que funciona. Volume geral (`AudioListener.volume`, ao quadrado), ecrã inteiro (no PC é guardado; no Web só por ação do jogador), sensibilidade da lanterna no rato (50–200 %), idioma, controlos e acessibilidade (§5.21). Música, efeitos e ambiente: §5.22. Vídeo: §5.24; a "qualidade" saiu (decisão do utilizador). "Repor predefinições" repõe também teclas e botões, e liga o ecrã inteiro no PC, mas não muda o idioma. O `SettingsService` escreve uma vez de cada vez.
- **Na pausa:** o som do mundo pára (`AudioListener.pause`, no `SettingsApplier`; os sons dos menus ignoram-no) e a lanterna não lê input (o contexto `Pause` mantém o mapa Gameplay ligado). O botão que pausa também retoma. Durante um `Mechanism` a pausa não abre: `Esc` desiste primeiro. O livro aberto a partir da pausa não passa para a mochila.
- **Nomes de teclas:** o que está impresso na tecla vem do Input System; o que é uma frase (rato, alavancas, cruzeta, símbolos da PlayStation) tem chave própria. Símbolos: §5.21.
- **Dependência:** a sandbox está no grupo Addressables `Dev`, que sai de um build público; "Novo jogo" precisa do Prólogo (F5-01) antes disso.
- **F9** por cima dos menus: `UIRouter.InputBlocked`.
- **Créditos (F4-06):** `CreditsScreen` rola o `SO_Credits` na página direita do livro (`CreditsRoll`, puro). Cima pára e recua, baixo ou a roda avança; pára na última linha. `ShowTransparent()` mostra-os sem livro, para a F6-06. As licenças do software e das fontes têm lista própria (`Licences`), aberta pelo botão **Licenças** do mesmo ecrã; Voltar regressa aos créditos. O botão não aparece no fundo transparente. O conteúdo escreve-se em `CreditsSetup` (**Aurora/Setup/F4-06 Credits**, que o refaz sempre) e inclui os avisos de licença do que vai na build: **um pacote novo ou retirado obriga a revê-los**.
- **Aurora/Setup/F4-01 Menus** (idempotente): importa a arte, põe os menus no Boot e o menu principal na sua cena.

### 5.21 Teclas, prompts e acessibilidade (F4-02)

- **`IInputBindings`** (`IInputService.Bindings`; `InputBindings` em `Aurora.Input`): um lugar por `RebindControl` e por dispositivo. Os overrides vão em JSON para `settings.json` (`SettingsApplier` carrega-os e grava-os). Um ficheiro estragado volta às teclas originais.
  - **Acompanhantes:** Interagir muda também `InteractHold`, `Dialogue.Advance` e `Mechanism.Confirm` (Enter e Espaço continuam); as teclas de andar mudam também as escolhas e as direções dos mecanismos. Se o novo botão já servia para saltar ou desistir nesse mapa, os dois trocam. As segundas teclas (C, Tab…) desligam-se enquanto outro controlo as usa. `Settle()` recalcula tudo a partir do estado atual.
  - **Fixas:** setas, `Esc`, Start, sticks, d-pad e teclas do browser/sistema. O mapa UI não é remapeável, para ninguém ficar preso nos menus.
  - Só se aceitam botões que todos os comandos têm (`<Gamepad>/…`): o touchpad da PlayStation é recusado.
  - Uma tecla em uso **troca** sempre, com pergunta (também ao repor só uma); nunca há duas ações na mesma nem um controlo sem tecla.
  - A escuta usa uma `RebindingOperation` sem ação associada, porque com ação exigia desligar os mapas. A tecla escolhida não é suprimida e a pergunta da troca só responde depois de ela ser solta (`MenuScreen.WaitForRelease`), senão o próprio botão respondia "Não". `Esc` (ou Start) cancela e desiste sozinha aos 8 s.
- **`ControlsScreen`** (Opções → Controlos → Alterar teclas e botões): ações em duas colunas, teclado/rato e comando. `UI/ResetItem` (`Del` / botão de cima) repõe só a escolhida.
- **`IHeldControls`** (`IInputService.Held`): Run, Crouch e LanternFocus como booleanos já resolvidos (segurar ou alternar, `HoldOrToggle` puro). O gameplay lê daqui, nunca `IsPressed()` dessas ações. Alternados, correr e agachar excluem-se, e correr acaba 0,3 s depois de parar. Depois de cada `SetContext` um botão ainda premido é ignorado até ser solto (o *Initial State Check* lê-o como pressão nova), e na pausa nada alterna. O foco larga-se em diálogos, transições e mecanismos; um load larga tudo.
- **Tecla que abre também fecha** (mochila, livro, pausa) só se o menu não a estiver a usar nesse frame (`UIScreen.IsFreeOfMenu`).
- **Prompts:** `InputPrompts` (UI) dá um `ControlGlyph` por controlo e dispositivo (teclado, Xbox, PlayStation, Deck, genérico), desenhado pelo `PromptGlyph` com Painter2D — sem sprites. `InputPrompts.Version` muda com o dispositivo ou com as teclas: quem mostra uma tecla compara-a e redesenha. Os estilos (`USS_Prompts`) entram pelo `Aurora.tss`, porque há painéis sem UXML próprio.
- **`UiScaler`** (Boot, `Menus`): escala 80–150 %, mudando a `referenceResolution` de cada `PanelSettings`; um painel só cresce enquanto o que tem de caber couber (`Fit`, puro). Repõe 1920×1080 ao sair. Um painel de uma cena Addressable é outra cópia no build (§5.3): quem o usa chama `UiScaler.Include`.
- **Falas** (`SpokenText`): tamanho (3), fundo liso e nome nos balões, em diálogos e balões, a partir da fala seguinte.
- **`ThreatArrows`** (HUD): o `Chaser` comunica cada passo e o `StealthEnemy` os sinais de desconfiado e alerta a `ThreatSounds`; fora do ecrã e até 14 u, uma seta nessa borda durante 0,9 s. Desligadas por omissão; não piscam.
- **Vibração** (`GamepadVibration`): apanhado, escada a dobrar e portas do elevador; intensidade 0–100 % (0 = desligada), só se o comando estiver a ser usado.
- **Flashes:** nada passa de 3 Hz (medido na `HotelPlayground`: lâmpadas do pai 3 num segundo, cabina do elevador 1).
- **Aurora/Setup/F4-02 Controls and Accessibility** (idempotente): `ControlsScreen` e `UiScaler` no `Menus`, `ThreatArrows` no `HUD`, catálogo de personagens no `AmbientBubble`.

### 5.22 Áudio adaptativo (F4-03)

- **`AudioDirector`** (Audio, Boot): 3 vozes de música, 1 de tensão e 2 de ambiente. A música vem do estado do jogo (`MusicSelector`, puro): menu, sala, perseguição, confronto, memória. Prioridade: confronto → memória → perseguição → sala. No `GameOver` há silêncio. Transições de 2 s (1 s na perseguição e no confronto, 0,5 s no menu); o tema da sala continua de onde ia, os outros começam do início.
- **Tensão:** uma camada por cima do tema da sala, de 0,25 a 0,8 de `IHotelDirector.Tension`. Não há stems: os temas são ficheiros inteiros.
- **Salas:** `RoomDefinition` tem a música e o ambiente; `Room` comunica-os por `EnterRoom` enquanto o Tomás lá está.
- **`AuroraMixer`:** Master → Music, World (→ SFX, Ambience), UI, Voice. **O Web só suporta volumes de grupo**: sem filtros, reverb nem streaming. Por isso os "snapshots" são feitos por script (`AudioMood`: normal, escondido, perseguição, memória, pausa): os volumes contam a história em todo o lado e os filtros só fora do Web.
- **Encaminhamento:** uma cena Addressable leva a sua própria cópia do mixer (§5.3). As fontes ficam sem grupo na cena e o `AudioDirector` encaminha-as ao carregar; `AMB_` vai para Ambience, o resto para SFX. Uma fonte criada a meio do jogo tem de receber o grupo de quem a cria.
- **Efeitos:** cada objeto tem a sua `AudioSource`; não há pool, porque nenhum som nasce de objetos criados em jogo. Os passos variam ±5 % no tom.
- **Volumes:** `40·log10` (`AudioLevels`), a mesma curva do volume geral; o cursor dos efeitos manda também nos sons dos menus.
- **Web:** nada toca antes do primeiro gesto; o menu só começa depois do aviso de conteúdo (`MenuOpen`).
- **Confrontos (F5+):** `IAudioService.BossFight = true` no início e `false` no fim; um load também o termina (`SaveService`). Testa-se no F9 ("Música de confronto").
- **Clips:** `MUS_*_Loop` e `AMB_*_Loop` em `.ogg`, já com a emenda feita; em streaming no PC e no Android. No Web, a música toca à medida que é lida (`CompressedInMemory`) e os ambientes, curtos, são descodificados por inteiro para a emenda não falhar. **O modelo da página (`WebGLTemplates/AuroraMinimal`) esconde o `window.chrome`**: com ele, o Unity descodifica tudo antes de tocar, e no Opera a música da sala demorava 16 a 25 s a começar. Há um teste; rever ao subir de versão do Unity.
- **Aurora/Setup/F4-03 Audio** (idempotente): importação, cues em `Data/Audio`, `AudioDirector` no Boot e som das salas. O mixer foi criado uma vez no Editor e não é refeito.

### 5.23 Cutscenes (F4-04)

- **`CutscenePlayer`** (Narrative, criado pelo `NarrativeBootstrap`): `Play(definition)` só a partir de `Playing`; entra em `GameState.Cutscene` atrás de uma cortina de 0,3 s, corre a Timeline e devolve sempre `Playing`: no fim, ao saltar, se a Timeline não acabar (5 s de tolerância) ou se o palco desaparecer. Se outro sistema mudar o estado (um load, o menu), a cena é largada sem efeitos. Recusas (sem Timeline, já vista, outra a correr) só avisam na consola.
- **Efeitos = Signals.** `SignalEmitter` na Timeline + `SignalReceiver` com `GameEvent`s. `CutsceneSignals` garante que cada um chega **exatamente uma vez**, por ordem, quer se veja quer se salte (o `CutsceneSignalLog` regista os que o Timeline já entregou; os outros são entregues no fim). Tudo o que a cena muda no jogo tem de ser um Signal, nunca um clip. **O que precisa de `Playing`** (conversa, perseguição, mudança de sala, outra cena) liga-se ao `OnEnded` do palco, que corre já com o controlo devolvido, quer se veja quer se salte.
- **Saltar:** segurar 1 s (`HoldToSkip`, medido à mão); um botão que já vinha premido só conta depois de solto.
- **`CutsceneStage`** (na cena): `PlayableDirector` com as ligações + o cenário (`Set`: câmara com `depth` acima da do jogo, arte, atores), ligado só durante a cena. Encontrado pelo id da definição (§5.3). Toca sempre a Timeline do palco, porque num build a definição pedida pode ser outra cópia. Sem palco só toca uma Timeline de legendas e fades; qualquer outra é recusada com aviso, sem ficar vista.
- **Pistas próprias:** `CutsceneSubtitleTrack` (chave da fala e quem fala, opcional), `CutsceneFadeTrack` (preto, com as rampas do clip) e `CutsceneSoundTrack` (som uma vez ou em loop). **Nunca a pista de áudio do Timeline:** tem um historial de falhar no browser; a nossa toca em `AudioSource` normais, que ficam com o primeiro som já atribuído, para o `AudioDirector` os encaminhar pelo nome (`AMB_`, `MUS_`, resto SFX).
- **Uma cena traz todo o seu som:** em `Cutscene` a música e o ambiente da sala calam-se (exceto a do confronto).
- **Durante a cena:** só `Cutscene.Skip` responde; hotel, balões e inimigos parados.
- **Arranque:** `CutsceneTrigger` (zona, Gameplay), `StartTimeline` num diálogo, ou F9 ("Ver cena ◀▶", mesmo que já vista, e sem a gastar). Vista ou saltada grava `cutscene.<id>.vista`.
- **`CutscenePanel`** (UI, Boot, camada Dialogue): faixas, preto, legenda na faixa de baixo (`SpokenText`) e a indicação para saltar em cima à direita, nos primeiros 4 s e enquanto se segura.
- **Aurora/Setup/F4-04 Cutscenes** (idempotente): painel no Boot, a cena `chegada` (rascunho; a versão final é da F5-01) e a sub-árvore `CutscenePlayground` (sala `CS_Gate` em x=700, porta na RoomA a x local 14, palco em x=780).

### 5.24 Vídeo (F4-05)

- **Lógica pura em `Core/Video`:** `FramePacing` (V-Sync e limite), `ScreenSizes` (tamanhos disponíveis) e `Brightness` (brilho → exposição). O `SettingsApplier` aplica-os quando uma definição muda.
- **Por plataforma:** resolução e V-Sync só no PC. No Web o limite é "Automático" (segue o ecrã) ou 30. No Android nada disto aparece; só brilho e grão (F7-04).
- **Resolução:** 0×0 = automática (o ecrã inteiro, ou uma janela de ¾). Uma janela é sempre menor que o ecrã, e um tamanho guardado que já não exista passa a automático sem se perder. O tamanho do monitor vem de `Screen.mainWindowDisplayInfo`: em ecrã inteiro, `Screen.currentResolution` devolve o tamanho pedido pelo jogo.
- **`VideoEffects`** (UI, objeto `Video` no Boot): um `Volume` global com `ColorAdjustments` (exposição, ±1 stop) e `FilmGrain`. Liga o pós-processamento só na câmara que está no ecrã, e só se o brilho não for 100 % ou houver grão. "Reduzir flashes" desliga também o grão.
- **`SO_VideoProfile`** tem de manter o grão acima de 0: o build deixa de fora os shaders dos efeitos que nenhum perfil usa. Um efeito novo entra primeiro neste perfil. Há um teste.
- **Luzes 2D nas builds:** *Strip 2D Unused Variants* (definições globais do URP) fica **desligado**. O URP só procura luzes nas cenas da lista de build e as nossas estão nos Addressables: ligado, o shader das luzes sai da build e as salas ficam magenta. Há um teste.
- **`BrightnessScreen`:** três chaves em preto (`CalibrationKey`). O pós-processamento não toca na UI, por isso as chaves fazem a mesma conta (`Brightness.Grey`). Os menus não mudam de brilho.
- **Aurora/Setup/F4-05 Video** (idempotente): o perfil, o `Video` no Boot e o ecrã de brilho no `Menus`.

## 6. Input (Input System — moderno)

- Um único asset `AuroraInput.inputactions` atribuído como **Project-wide Actions**.
- Geração de classe C# **ativa** (`AuroraInputActions`) para acesso tipado; nunca `FindAction("string")` fora do `InputService`.
- **Action Maps:**
  - `Gameplay`: Move (Vector2), Run (Button/Hold), Crouch, Interact, **InteractHold** (mesmos bindings do Interact, sem interação do Input System anexada — F1-03; `PlayerInteractor` mede o tempo premido à mão contra `IInteractable.HoldDuration` por alvo. A API documentada para isto seria a interação *Hold* nativa com `ApplyParameterOverride("hold:duration", ...)`, mas confirmou-se ao vivo, nesta versão do Input System, que o override fica registado mas não altera o tempo real de disparo — daí a medição manual. Mantém-se uma ação separada do `Interact` partilhado com `Pushable`/`RoomConnection`, só para isolamento de responsabilidade, não por causa da interação), Lantern (toggle), LanternFocus (hold), **LanternAim** (Vector2 — F1-04; `<Mouse>/delta` no grupo `KeyboardMouse`, `<Gamepad>/rightStick` no grupo `Gamepad` — deslocamento relativo do rato ou direção absoluta do stick, interpretado de forma diferente conforme `IInputService.CurrentDevice`, nunca os dois ao mesmo tempo; ver §5.9 para o porquê de ser delta e não posição), CycleTool (axis — scroll do rato, **Z/X** (F1-05) e `<Gamepad>/dpad/x`), CallBeatriz, Pause, **Backpack** (F1-05; `I` / `<Gamepad>/select`), **GuestBook** (F2-03; só teclado, `J` — no comando o livro abre-se a partir da mochila com `TabRight`), **DebugMenu** (F1-06, só tem efeito com `AURORA_DEV`; `F9` / `<Gamepad>/rightStickPress`). `Run`, `Crouch` e `LanternFocus` têm *Initial State Check* (F3-02): uma porta troca o mapa e, sem isto, um botão mantido premido deixava de contar ao voltar. O `Move` deixou de ter `<Gamepad>/dpad` na F1-05 (fica só o stick esquerdo): o d-pad horizontal é do `CycleTool` e mover o Tomás ao trocar de ferramenta era um conflito.
  - `Mechanism` (F1-05): Direction (Vector2: WASD/setas, stick esquerdo, d-pad), Confirm (`E`/`Espaço`/`buttonSouth`), Cancel (`Esc`/`Backspace`/`buttonEast`). Ativo só no `InputContext.Mechanism`, enquanto o Tomás desmonta algo.
  - `UI`: mantém os nomes e tipos do mapa predefinido (exigido pelo UI Toolkit). Acrescentar só `Back` alternativo e `TabLeft/TabRight` (`[`/`]`, `Z`/`X` desde a F2-03 e LB/RB) — e, como exceção de desenvolvimento, `DebugMenu` (F1-06), para o menu de save abrir também a partir do menu principal. `Submit` tem também `E`/`Espaço` no teclado (F1-05). **ResetItem** (F4-02; `Del` / `buttonNorth`) repõe uma tecla no ecrã de controlos.
  - `Dialogue`: Advance, Skip, ChooseUp/Down.
  - `Cutscene`: Skip (hold).
- **Control Schemes:** `KeyboardMouse`, `Gamepad`. Steam Deck/Steam Input entram como Gamepad. O comando tátil do Android (§6.1) também entra como Gamepad.
- Interações: usar `Hold`, `Tap`, `MultiTap` do Input System em vez de temporizadores manuais.
- **Rebinding** em runtime (§5.21); overrides gravados como JSON (`SaveBindingOverridesAsJson`) nas definições.
- **Ícones de prompt** dependentes do dispositivo ativo (teclado, Xbox, PlayStation, Deck) via `InputUser`/`onActionChange`.
- Rumble (`Gamepad.SetMotorSpeeds`) com opção para desligar; ignorado no Web se não suportado.
- Web: pedir foco do canvas no primeiro clique; não depender de `Escape` (o browser usa-o para sair do fullscreen) — `Pause` também em `P`/`Tab`.

---

### 6.1 Comando tátil (Android, F4-07)

- **O gameplay não sabe que há toque.** `ITouchPad` (`IInputService.Touch`, `VirtualGamepad` em `Aurora.Input`) é um `Gamepad` acrescentado ao Input System no primeiro toque e alimentado com estados inteiros (`QueueStateEvent`), uma vez por frame e só quando mudam. Não se usa `OnScreenControl`: pede um componente por botão num Canvas. Os botões vão pelo caminho atual de `IInputBindings`, por isso respeitam os botões trocados pelo jogador.
- **`InputDeviceKind.Touch`** passa a ser o dispositivo atual quando se toca no ecrã; teclado, rato ou um comando a sério tiram-no. O toque que traz o comando ao ecrã não faz mais nada.
- **Lógica pura em `Core/Touch`:** `TouchLayout` (o que se vê em cada contexto; lugares e tamanhos em milímetros, nunca menos de 9 mm nem 1,27 mm entre peças, dentro da safe area; o tamanho pedido só cresce até caber), `TouchStick` (anda; passada a borda corre, com uma folga para não hesitar), `TouchAim` (arrastar inclina a lanterna, relativo como o rato, e sai como direção de stick, por isso o `LanternController` não mudou) e `TouchPlacements` (peças movidas, numa linha das definições).
- **`TouchControls`** (UI, objeto `Touch` no Boot, `SO_TouchPanelSettings`: 1 px do painel = 1 px do ecrã, entre o HUD e os diálogos): lê os dedos diretamente do `Touchscreen`, vários ao mesmo tempo, e não pelos eventos do UI Toolkit. O dedo que segura o foco também aponta. Numa cutscene, segurar em qualquer sítio salta. `IsSupported`: Android e Editor.
- **Menus, diálogos, mochila e livro** tocam-se diretamente: as ações `UI/Point` e `UI/Click` têm agora também o `<Touchscreen>`. Com toque, o rodapé da mochila e do livro é um botão de fechar.
- **Um dedo que fica no botão quando o momento muda** (porta, menu, conversa) deixa de contar até ser levantado; o mostrador e a mira continuam. A borda do mostrador é sempre correr, também com "alternar".
- **Em todas as plataformas:** o clique (rato ou toque) passou a avançar as falas e a escolher respostas, e os menus aceitam ecrãs táteis. O comando em si só existe no Android e no Editor.
- **HUD com toque:** a classe `hud--touch` leva a etiqueta da ferramenta, a memória e o checkpoint para cima, entre as peças.
- **Arte** (`UI/Touch/Art/`): moldura e seis objetos de uma folha do Unity AI; o resto foi composto com arte do projeto por `GeneratedAssets/F4-07/compose.py` (fora do git). O setup importa-a.
- **Um comando virtual reconhece-se pelo nome** (`VirtualGamepad.Is`) e nunca muda o dispositivo atual; só um dedo no vidro o faz.
- **Prompts:** `ControlGlyph.OnScreen` mostra o objeto do comando (a fechadura), não uma letra.
- **Reações:** classes `touch--danger` (em `Chase`) e `touch--cracked` (sobreaquecimento), desligáveis nas opções; tudo em USS e sem piscar.
- **Opções → Controlos → Comando no ecrã** (`TouchOptionsScreen`, `TouchLayoutScreen`): tamanho, opacidade, lados, efeitos, mover e redimensionar. "Segurar ou alternar" é o da F4-02. As linhas de opções vivem em `SettingsMenuScreen`, partilhada com as Opções.
- **Para testar no Editor:** Device Simulator (Window → General → Device Simulator): o rato faz de dedo.
- **Aurora/Setup/F4-07 Touch** (idempotente): objeto `Touch`, ecrãs no `Menus`, painel, e só paisagem no Android.

## 7. Persistência

- Formato: JSON (Newtonsoft) com `saveVersion` e migrações.
- Conteúdo: slot, timestamp, ala/sala atual, ponto de checkpoint, inventário (ids), `WorldFlags` (inclui memórias, páginas do livro e salas visitadas; a lista `Memories` do `SaveData` fica por usar), estado de Beatriz, tempo jogado.
- **Checkpoints automáticos** ao entrar em salas marcadas e após cada confronto. Sem save manual em qualquer sítio (mantém tensão); 3 slots.
- PC: `Application.persistentDataPath`. Steam: mesmo ficheiro + Steam Auto-Cloud.
- Web: `persistentDataPath` (IndexedDB via IDBFS) + `FS.syncfs` depois de cada escrita (§5.11). Confirmar que o ficheiro persiste após recarregar a página (teste manual obrigatório na feature de save).
- Definições (áudio, idioma, bindings, acessibilidade) num ficheiro separado do progresso.

---

## 8. Performance

- Alvo: 60 fps; Web aceita 30 fps estáveis em portáteis fracos.
- Zero alocações por frame em código de gameplay (verificar com Profiler; `GC.Alloc` em `Update` = bug).
- Pooling para projéteis/partículas/objetos que aparecem e desaparecem.
- Light2D: máximo de ~8 luzes ativas visíveis; Shadow Casters só onde contam.
- Sprite Atlas por ala; compressão ASTC/DXT conforme plataforma; áudio comprimido Vorbis, música em streaming.
- Usar `Awaitable` (Unity 6) para fluxos assíncronos. Nada de `Task.Run`.

---

## 9. Testes

- **EditMode:** lógica pura (inventário, flags, save/migrações, condições de diálogo, máquina de estados).
- **PlayMode:** movimento do jogador, interação, lanterna a revelar camada do passado, transição de salas, um fluxo de checkpoint.
- Simular input em testes com `InputTestFixture`.
- Cada feature indica os testes mínimos nos critérios de aceitação.
