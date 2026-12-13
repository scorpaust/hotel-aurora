# Funcionalidade Atual

<!-- Ver especificação completa em context/features/F1-nucleo/F1-06-save-checkpoints.md -->

# F1-06 — Save, checkpoints e flags

## Estado

Concluída (DONE)

## Objetivos

Progresso guardado de forma fiável em PC e no browser, com checkpoints automáticos e flags do mundo como única fonte de estado narrativo.

- `WorldFlags` com `Increment`/`Changed`/`Snapshot`/`ReplaceAll`; `SO_FlagRegistry` + **Aurora/Generate Flag Keys** → `FlagKeys.cs`.
- `SaveData` v1 + `SaveMigrator` (v0→v1 de teste); Newtonsoft; escrita atómica com `.bak`; 3 slots + ficheiro de definições.
- `SaveService`: PC com I/O em fundo; Web com IDBFS + `FS.syncfs` (exceção documentada à regra de I/O no Web).
- `Checkpoint` (uma vez por visita, também ao chegar por uma porta) + toast "Progresso guardado".
- Carregar repõe sala/spawn, inventário, flags e o mundo (objetos seguem a sua flag).
- Menu de debug `AURORA_DEV` (F9 / R3).

## Critérios de aceitação

- [x] Guardar, fechar, reabrir: estado idêntico (inventário, flags, sala) no PC.
- [x] O mesmo no build Web após recarregar a página.
- [x] Ficheiro corrompido recupera do `.bak`.
- [x] Migração v0→v1 de teste aplicada corretamente.

## Histórico

<!-- Manter atualizado. Da mais antiga para a mais recente -->

- 2026-12-13 — Decisões do utilizador (Web por IDBFS + .jslib, menu F9/R3, sandbox nos builds dev, sino como evento). Implementação Core/Persistence/Hotel/UI/Editor.
- 2026-12-13 — Verificação revelou: checkpoint não gravava ao chegar por uma porta; o mundo não seguia as flags depois de carregar; carregar um save sem sala congelava o jogo. Os três corrigidos com testes.
- 2026-12-13 — Build Web testado pelo utilizador no browser. EditMode 130/130, PlayMode 34/34 (com a correção da fuga de `InputService` nos testes). Detalhe no Registo da feature.
