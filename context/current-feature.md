# Funcionalidade Atual

<!-- Ver especificação completa em context/features/F1-nucleo/F1-05-ferramentas-mochila.md -->

# F1-05 — Ferramentas e mochila

## Estado

Concluída (DONE)

## Objetivos

Tomás resolve problemas desmontando coisas. Ferramentas equipáveis abrem/reparam/sabotam mecanismos; a mochila é o inventário diegético.

- `Inventory` (6 ferramentas + objetos-chave), `ItemDefinition`, 4 itens iniciais (chave de fendas, alicate, fita isoladora, chave de latão como objeto-chave).
- `CycleTool` (scroll, Z/X, d-pad) troca a ferramenta ativa; toast provisório "Na mão: …" durante 2 s.
- `Mechanism`: exige ferramenta; sem ela o Tomás comenta; com ela corre uma `DisassembleSequence` no mapa `Mechanism` sem pausar o jogo.
- Mochila em UI Toolkit (`I` / Select): pausa, grelha navegável, descrição, Equipar (`E` / A), Back fecha.
- Textos em PT-PT na String Table `Gameplay` (fatia mínima antecipada da F2-04).

## Critérios de aceitação

- [x] Apanhar, trocar e equipar ferramentas com teclado e gamepad. _(gamepad só simulado — falta comando Xbox/PlayStation real, como na F1-04.)_
- [x] Um painel só abre com a chave de fendas e após a sequência.
- [x] Sem a ferramenta, mostra o comentário certo e não abre.
- [x] Mochila navegável só com gamepad; Back fecha.

## Histórico

<!-- Manter atualizado. Da mais antiga para a mais recente -->

- 2026-12-12 — Decisões do utilizador: ação `Backpack`, mapa `Mechanism`, toast provisório. Implementação Core/Input/Gameplay/UI + sandbox `ToolPlayground` (porta real a partir da `RoomA`).
- 2026-12-12 — Testes à mão revelaram problemas de legibilidade (chaves em bruto, sequência invisível, equipado indistinguível) e o confiner da câmara preso; corrigidos, com a String Table pt-PT antecipada a pedido do utilizador.
- 2026-12-12 — Confirmado pelo utilizador. EditMode 110/110, PlayMode 30/30. Detalhe completo no Registo da feature.
