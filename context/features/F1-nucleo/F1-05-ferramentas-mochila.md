# F1-05 — Ferramentas e mochila
**Estado:** REVIEW · **Depende de:** F1-03 · **Assemblies:** Aurora.Gameplay, Aurora.UI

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
- [ ] Apanhar, trocar e equipar ferramentas com teclado e gamepad. _(apanhar com teclado e equipar pela mochila com gamepad cobertos por teste PlayMode; trocar com `CycleTool` (scroll/Z/X/d-pad) só coberto pela lógica `Inventory.CycleTool` — falta confirmação à mão pelo utilizador, e com comando real Xbox/PlayStation, como na F1-04.)_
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

## Ideias
- `ActiveCameraResolver` mantém em cache a câmara que encontrou primeiro, mesmo que uma de maior `depth` seja ativada depois (visto ao ativar a câmara do playground já em Play) — no uso normal não acontece, mas merece revalidar a profundidade quando houver troca de câmaras em runtime.
- `UIRouter` com pilha (uispec §4) quando houver um segundo overlay (pausa/livro).
