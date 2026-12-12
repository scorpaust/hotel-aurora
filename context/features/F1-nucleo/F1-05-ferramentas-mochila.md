# F1-05 — Ferramentas e mochila
**Estado:** DONE · **Depende de:** F1-03 · **Assemblies:** Aurora.Gameplay, Aurora.UI

## Objetivo
Tomás resolve problemas desmontando coisas. Ferramentas equipáveis abrem/reparam/sabotam mecanismos; a mochila é o inventário diegético.

## Contexto na história
"Uma mochila cheia de ferramentas e o hábito de desmontar tudo o que não compreende." O pai também esconde ferramentas pelo hotel para o ajudar.

## Âmbito
**Inclui:** `ItemDefinition`, `Inventory` (lógica pura), ferramenta ativa, `Mechanism` interagível que exige ferramenta, mini-ação de desmontar (sequência curta de inputs), overlay da mochila (UI Toolkit), 4 ferramentas iniciais.
**Não inclui:** objetos-chave específicos de alas (F5/F6), combinação de objetos.

## Especificação
1. Ferramentas iniciais (SO): **Chave de fendas** (painéis, grelhas de condutas), **Alicate** (cabos, cadeados de arame), **Fita isoladora** (reparar fios → dar energia), **Chave de latão** (objeto-chave da história; abre portas marcadas).
2. `Inventory`: ferramentas (máx. 6) + objetos-chave (ilimitado). Eventos `ItemAdded`, `ToolEquipped`.
3. `CycleTool` troca a ferramenta ativa; HUD mostra-a 2 s (`uispec.md` §3.3).
4. `Mechanism : IInteractable`: requer `ItemDefinition` (ou nenhuma), `DisassembleSequence` (2–4 passos com direções/botões, timing relaxado, falhar só recomeça o passo). Resultado: flag + `UnityEvent`/`GameEvent`.
5. Se não tiver a ferramenta: Tomás comenta ("Preciso de um alicate.").
6. Sequências podem correr **sob pressão** (perseguição a decorrer) — o jogo não pausa.
7. Overlay da mochila (`uispec.md` §3.5): pausa, grelha navegável, descrição localizada, Equipar.

## Critérios de aceitação
- [x] Apanhar, trocar e equipar ferramentas com teclado e gamepad. _(testes PlayMode: apanhar com teclado, trocar com Z/X e d-pad (`ToolBeltPlayModeTests`), equipar pela mochila com teclado e gamepad (`BackpackPlayModeTests`); confirmado à mão pelo utilizador com teclado. **Risco conhecido, como na F1-04:** sem confirmação com um comando Xbox/PlayStation real — só gamepad simulado.)_
- [x] Um painel só abre com a chave de fendas e após a sequência. _(`MechanismPlayModeTests` + verificado na sandbox.)_
- [x] Sem a ferramenta, mostra o comentário certo e não abre. _(teste + toast `tomas.missing.screwdriver` visto na sandbox; texto é a chave de localização até à F2-04.)_
- [x] Mochila navegável só com gamepad; Back fecha. _(`BackpackPlayModeTests`, gamepad simulado.)_

## Testes
- EditMode: `Inventory` (limites, eventos), `DisassembleSequence` (falhar recomeça passo).
- PlayMode: mecanismo completo com ferramenta.

## Registo
- 2026-12-12 — Decisões confirmadas pelo utilizador antes do código: (1) nova ação `Backpack` (`I` / `Select`) para abrir a mochila; (2) novo action map `Mechanism` (Direction/Confirm/Cancel) com `InputContext` próprio para a sequência de desmontar — o Tomás fica parado, o jogo não pausa; (3) toast provisório (`ThoughtToastPanel`) para o comentário do Tomás e a ferramenta ativa, até à F1-11/F2.
- 2026-12-12 — Implementado: `ItemDefinition`/`Inventory`/`IInventoryService` real, `DisassembleSequence`, `CardinalDirections`/`DirectionEdgeDetector` (Core); `Mechanism`, `ToolBelt`, `PickUp` com `ItemDefinition` (Gameplay); `UIScreen`, `BackpackScreen`, `GridNavigator`, `ThoughtToastPanel`, `Aurora.tss` (UI); `ToolPlaygroundBuilder` (Editor). Asset de input alterado pela API do Input System (não à mão). Interpretações: a **chave de latão** é objeto-chave (bolsa), não ferramenta — a spec descreve-a como "objeto-chave da história"; um mecanismo abre se o Tomás **tiver** a ferramenta (equipa-a sozinho), não exige que já esteja ativa.
- 2026-12-12 — Mudanças colaterais: `PlayerInteractor` passou a só agir em `Playing`/`Chase` (no `Paused` da mochila, `Submit` = `buttonSouth` = `Interact` ativava o objeto ao lado do Tomás); `<Gamepad>/dpad` saiu do `Move` (conflito com `CycleTool` no d-pad); `PlayerInteractorHoldTests` passou a esperar tempo real em vez de 40 frames (o runner corre a ~116 fps, por isso falhava sem relação com esta feature).
- 2026-12-12 — Testes: EditMode 110/110 (inclui `InventoryTests`, `DisassembleSequenceTests`, `GridNavigatorTests`, contexto `Mechanism`); PlayMode 24/25 na primeira corrida (a falha era o teste de hold, que passou a 2/2 depois de corrigido); `MechanismPlayModeTests` (sem ferramenta comenta e não abre; com ferramenta a sequência abre, errar recomeça só o passo, A/D não movem o Tomás; Cancel restaura o Gameplay). Verificado visualmente na sandbox (capturas em `Logs/f105_*.png`): entrada na `Room_ToolRoom` pela porta real, toast `tomas.missing.screwdriver`, prompt a mostrar `mechanism.step.left` durante a sequência, painel aberto no fim. Bug apanhado na verificação visual: a mochila não aparecia (o `UIScreen.Show` aplicava as classes antes de `IsVisible=true`) — corrigido com `OnShown()`, e acrescentado `BackpackPlayModeTests` (só gamepad: abre, navega, equipa, bolsa, Back fecha). Suite PlayMode completa: 26/26. Mochila confirmada visualmente aberta na sandbox (`Logs/f105_05_backpack_open.png`). Estado passa a REVIEW: falta o teste à mão do utilizador (teclado + comando).

- 2026-12-12 — Teste à mão do utilizador: "carrego em Z e X e nada acontece… consigo interagir com o primeiro retângulo embora demorado… nomes são todos iguais". Causas: (1) tudo aparecia como chaves de localização em bruto (`interact.pickup`, `mechanism.step.left`…), por isso não se percebia o que cada objeto era nem que uma sequência tinha começado; (2) durante a sequência o Tomás fica parado e o Z/X desligado (mapa `Mechanism`), sem nada no ecrã a dizê-lo — daí o "demorado" (carregar em teclas até acertar por acaso); (3) o Z/X só troca com 2+ ferramentas, e a troca só aparecia como uma chave no canto. Também: o confiner da câmara ficara preso na `Room_ToolRoom` (Tomás fora do ecrã) — "Go To Room Playground" passou a repô-lo na `RoomA`. Correções (com acordo do utilizador para antecipar localização mínima): String Table `Gameplay` pt-PT + `UiText`; prompt com "Apanhar · Alicate", "Desmontar · Chave de fendas" e a sequência inteira com progresso + "Esc / B para desistir"; prompt a 24 px (uispec §1) e sem a transição que o fazia deslizar atrás do alvo. Novo `ToolBeltPlayModeTests` (X/Z avança/recua, segurar troca uma vez, d-pad troca sem mover o Tomás). EditMode 110/110, PlayMode 29/29. Verificado por captura (`Logs/f105_07`, `_09`, `_11`).

- 2026-12-12 — 2.º teste à mão: "dentro da mochila não consigo alternar o equipado… no jogo alterno mas sem ver o que está equipado". Causas: `UI/Submit` só tinha Enter no teclado (o jogador usa `E` para tudo), e a célula equipada mal se distinguia da selecionada; no jogo o toast mostrava só o nome. Correções: `E`/`Espaço` acrescentados ao `UI/Submit` (pela API do Input System); célula equipada em latão com etiqueta "Na mão", seleção com moldura clara mais grossa; o botão do painel mostra "Equipar (E / A)" ou "Na mão"; toast "Na mão: Alicate" ao trocar, que se redesenha se a String Table chegar com ele visível. Novo teste `Keyboard_IOpens_EEquips_EscCloses`. PlayMode 30/30. Captura `Logs/f105_14_badge.png`.
- 2026-12-12 — Confirmado pelo utilizador ("está tudo bem") depois das correções. Todos os critérios `[x]`; EditMode 110/110, PlayMode 30/30. Estado DONE; merge de `feature/f1-05-ferramentas-mochila` para `main`.

## Ideias
- `PlayerControllerTests.PinnedAtTopOfLadder_WalkingSideways_LeavesTheStair` (F1-01) é frágil como era o de hold: segura W durante 30 frames assumindo ~60 fps; numa corrida mais lenta o Tomás passa do topo e sai da escada (falhou 1 vez em 5, passa sozinho). Converter para tempo real quando se voltar à F1-01.
- `ActiveCameraResolver` mantém em cache a câmara que encontrou primeiro, mesmo que uma de maior `depth` seja ativada depois (visto ao ativar a câmara do playground já em Play) — no uso normal não acontece, mas merece revalidar a profundidade quando houver troca de câmaras em runtime.
- `UIRouter` com pilha (uispec §4) quando houver um segundo overlay (pausa/livro).
