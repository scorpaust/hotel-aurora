# F1-06 — Save, checkpoints e flags
**Estado:** REVIEW · **Depende de:** F1-02, F1-05 · **Assemblies:** Aurora.Persistence, Aurora.Core, Aurora.Gameplay

## Objetivo
Progresso guardado de forma fiável em PC e no browser, com checkpoints automáticos e flags do mundo como única fonte de estado narrativo.

## Contexto na história
O sino da receção marca cada checkpoint. "O seu quarto estará disponível até ao amanhecer."

## Âmbito
**Inclui:** `WorldFlags`, `FlagKeys` gerado, `SaveData` com versão, `ISaveService` (3 slots + ficheiro de definições), `Checkpoint` (componente), "voltar ao último checkpoint", backends PC e Web, migrações.
**Não inclui:** Steam Cloud (F7-02), UI de slots completa (F4-01 — aqui basta debug).

## Especificação
1. `WorldFlags`: `Get(string)`, `Set(string,int)`, `Increment`, evento `Changed(key)`. Registo `SO_FlagRegistry` + ferramenta `Aurora/Generate Flag Keys` → `FlagKeys.cs`.
2. `SaveData` (ver `codespec.md` §7) com `saveVersion = 1`; `SaveMigrator` com cadeia de migrações (mesmo vazia).
3. Serialização Newtonsoft; escrita **atómica** no PC (ficheiro temporário + replace) e cópia `.bak`.
4. Web: mesmo caminho lógico sobre `persistentDataPath`; garantir persistência após recarregar a página e após fechar o separador (testar Chrome e Firefox). Se for preciso forçar sincronização com IndexedDB, isolar num `WebSaveBackend` com `.jslib` mínimo.
5. `Checkpoint` (trigger por sala): grava ao entrar, uma vez por visita; toca sino + toast. Também gravação após cada confronto.
6. Carregar: restaura ala/sala/spawn, inventário, flags, posição da Beatriz (quando existir).
7. Erros de leitura → tenta `.bak` → senão slot vazio com aviso; nunca crash.
8. Menu debug (`AURORA_DEV`): guardar/carregar/apagar slot, listar flags.

## Critérios de aceitação
- [x] Guardar, fechar, reabrir: estado idêntico (inventário, flags, sala) no PC. _(no Editor: gravar, sair do Play, novo Play com tudo vazio, carregar → mesma sala/spawn, inventário, ferramenta na mão, flags; mundo coerente — capturas `Logs/f106_01..04`.)_
- [ ] O mesmo no build Web após recarregar a página.
- [x] Ficheiro corrompido recupera do `.bak`. _(`SaveSlotStoreTests`.)_
- [x] Migração v0→v1 de teste aplicada corretamente. _(`SaveSerializationTests`.)_

## Testes
- EditMode: round-trip de `SaveData`, migrações, `WorldFlags`.
- PlayMode: checkpoint grava uma vez por visita.

## Registo
- 2026-12-13 — Decisões do utilizador: (1) Web com a API de ficheiros sobre o IDBFS + `.jslib` com `FS.syncfs`, como exceção documentada à regra de I/O síncrono no Web, isolada no armazenamento; (2) menu de debug com `F9`/R3; (3) sandbox nos builds de desenvolvimento (grupo Addressables Dev) para testar no browser; (4) sino como evento + toast agora, som na F4-03.
- 2026-12-13 — Implementado: `IWorldFlagsService` com `Increment`/`Changed`/`Snapshot`/`ReplaceAll`; `FlagRegistry` + `FlagKeysGenerator`; `ItemCatalog`; `ISaveService`; `Aurora.Persistence` (`SaveData` v1, `SaveMigrator`, `SaveSerializer`, `FileSaveStorage` atómico com `.bak`, `SaveSlotStore`, `SaveService`, `WebSaveSync` + `.jslib`, `PersistenceBootstrap`); `Checkpoint`; toast do checkpoint; `DebugSavePanel`; `SaveSystemSetup`. Bug apanhado pelo teste de round-trip: o Json.NET convertia o timestamp ISO em `DateTime` no formato regional — leitura passou a `DateParseHandling.None`.
- 2026-12-13 — Duas correções de desenho durante a verificação: (1) com a regra "só em Playing", o checkpoint nunca gravaria ao chegar por uma porta (o Tomás é colocado no spawn em `Transition`) — passou a aceitar `Transition` e a ignorar só enquanto um load restaura (`ISaveService.IsRestoring`); (2) depois de carregar, as flags estavam certas mas o mundo não (a chave de fendas reaparecia, a tampa do painel voltava) — `PickUp` e `Mechanism` passaram a seguir a sua flag por `WorldFlagBinding` (com `OnClosed` para um save onde ainda estava fechado).
- 2026-12-13 — Testes: EditMode 130/130 (flags, round-trip, migração, `.bak`, slots, definições, `Inventory.Clear`); PlayMode 33/33 (checkpoint uma vez por visita com `SaveService` real em pasta temporária; mundo segue as flags). Verificado no Editor: entrar pela porta grava 1× e mostra "Progresso guardado"; gravar → sair do Play → novo Play vazio → carregar repõe sala, inventário, ferramenta na mão, flags e o mundo; carregar não volta a gravar. **Falta:** o teste no build Web (Chrome e Firefox) — critério 2.

## Ideias
