# F2-01 — Sistema de diálogo
**Estado:** DONE · **Depende de:** F1-06 · **Assemblies:** Aurora.Narrative, Aurora.UI

## Objetivo
Diálogos com escolhas, condições e efeitos sobre flags, autoráveis em ScriptableObjects e sempre localizados.

## Contexto na história
Conversas com Beatriz, com o hotel (vozes no telefone, a campainha), com hóspedes fantasma e com os bosses antes/depois de serem libertados.

## Âmbito
**Inclui:** `DialogueGraph` (SO com lista de nós), `DialogueRunner`, condições e efeitos, UI de diálogo (`uispec.md` §3.4), balões ambientais não bloqueantes, editor simples no Inspector.
**Não inclui:** editor visual de grafos, vozes gravadas.

## Especificação
1. Nó: `id`, `speakerId`, `lineKey` (Localization), `portraitVariant`, `next` ou `choices[]`, `conditions[]`, `effects[]`.
2. Condições: `FlagEquals/AtLeast`, `HasItem`, `HasMemory`. Efeitos: `SetFlag`, `GiveItem`, `RaiseEvent`, `StartTimeline` (precisa do `CutscenePlayer` da F4-04 — se essa feature ainda não existir, o efeito fica sem implementação, como o `IInventoryService` da F1-03 ficou vazio até à F1-05).
3. `DialogueRunner.Start(graph)` → `GameState.Dialogue` → mapa `Dialogue`; no fim volta ao estado anterior.
4. Texto com escrita progressiva; `Advance` completa a linha ou avança; `Skip` (hold) salta para a próxima escolha.
5. **Balões ambientais** (`AmbientLine`): texto sobre a cabeça de quem fala, não pausa, fila com prioridade, usados pela Beatriz em F2-02.
6. Validador de Editor: nós sem saída, chaves de localização em falta, ids duplicados.
7. Registo de escolhas feitas (flags) para o final e para o livro de hóspedes.

## Critérios de aceitação
- [x] Diálogo de teste com 2 escolhas altera uma flag e muda uma linha posterior.
- [x] Navegação completa só com gamepad.
- [x] Balão ambiental aparece durante a exploração sem bloquear input.
- [x] Validador apanha uma chave de localização em falta.

## Testes
- EditMode: avaliação de condições/efeitos; validador.
- PlayMode: fluxo completo de um grafo de teste.

## Registo
- 2026-12-15 — Implementada (`codespec.md` §5.13). Retratos do Tomás e da Beatriz (3 expressões cada), cartão e balão gerados com o Unity AI (8 imagens, 72 pontos); retratos em tons de cinzento, a pedido do utilizador. Os comentários do Tomás passaram do papel do HUD para o balão.
- 2026-12-15 — Testes: EditMode 156/156, PlayMode 42/42 (`DialoguePlayModeTests`: conversa completa só com comando, saltar, balão sem bloquear o movimento). Confirmado na sandbox com capturas (`Logs/f201b_sheet.png`). Falta o teste à mão do utilizador (teclado + comando).
- 2026-12-15 — Conhecido: um balão mostrado antes de a String Table carregar mostra a chave e corrige-se quando ela chega. Resolve-se na F2-04 (textos pré-carregados no Boot).
- 2026-12-15 — Build Web `0.0.1` (29 MB, Gzip, 27 min) feito pelo Editor e testado no Edge: arranque, HUD, balão e conversa completa por teclado, com escolha e última fala condicional, sem erros na consola (`Logs/webd_sheet.png`). Por testar no browser: comando.
- 2026-12-15 — Testado pelo utilizador: "correu bem" (não indicou se usou comando nem em que browser). Estado DONE; merge para `main`.

## Ideias
- Importar diálogos de uma folha (CSV/Sheets) se o volume de texto crescer.
