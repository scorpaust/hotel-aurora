# F1-11 — HUD de jogo
**Estado:** DONE · **Depende de:** F1-03, F1-04, F1-05, F1-06 · **Assemblies:** Aurora.UI

## Objetivo
Todos os elementos do HUD de `uispec.md` §3.3 — o jogo não tem barras de vida nem HUD permanente; cada elemento aparece só quando é preciso e desaparece sozinho (`uispec.md` §2.1: "HUD quase inexistente").

## Contexto na história
A luz da lanterna, o som e a Beatriz comunicam; os números não.

## Âmbito
**Inclui:** indicador de ferramenta ativa (2s, depois esconde), indicador da lanterna a sobreaquecer, vinheta/pulsação de perigo durante perseguições (sem barra de vida), notificação de memória recuperada (desliza para fora), legenda de checkpoint ("Progresso guardado", 1,5s). O prompt de interação já existe desde a F1-03 (`InteractionPromptPanel`) — este item só o integra formalmente na mesma camada HUD, se ainda não estiver.
**Não inclui:** legendas de diálogo (F2-01), indicadores de acessibilidade específicos (F4-02).

## Especificação
1. Um único `UIDocument` de camada HUD (`PanelSettings` próprio, como a F1-03 já estabeleceu com `SO_HUDPanelSettings`) — todos os elementos acima vivem na mesma raiz.
2. Cada elemento ouve o `GameEvent`/`GameEvent<T>` relevante (ferramenta trocada, lanterna a sobreaquecer, perseguição a começar/acabar, memória recuperada, checkpoint atingido) — ao contrário do prompt de interação da F1-03 (que segue posição no mundo a cada frame, por necessidade), estes são orientados a eventos discretos, não a polling.
3. Transições USS 120–250 ms (`uispec.md` §1); nada pisca mais de 3 Hz.
4. Testar com teclado e gamepad (são só feedback, não precisam de navegação).

## Critérios de aceitação
- [x] Trocar de ferramenta mostra o indicador 2s e esconde sozinho. _(`HudPanelPlayModeTests.SwitchingTool_ShowsItForTwoSeconds`; troca por teclado/gamepad já coberta por `ToolBeltPlayModeTests`.)_
- [x] Entrar em perseguição ativa a vinheta vermelha; sair repõe. _(teste + captura `Logs/f111_02_hud_all.png`; perseguição simulada pelo menu de debug até à F3-02.)_
- [x] Recuperar uma memória de teste mostra a notificação e desliza para fora. _(teste + captura `Logs/f111_03_memory.png`.)_
- [x] Atingir um checkpoint mostra a legenda 1,5s. _(teste; visto na captura.)_

## Testes
- PlayMode: cada evento de teste ativa o elemento certo e esconde-o a tempo.

## Registo
- 2026-12-14 — Decisão do utilizador: a vinheta segue o estado global `Chase` (`IGameStateService`) em vez de eventos de perseguição dedicados.
- 2026-12-14 — Implementado `HudPanel` (um só `UIDocument` no Boot, `UXML_Hud`/`USS_Hud`) com ferramenta na mão, lanterna a sobreaquecer, vinheta de perigo, memória recuperada, checkpoint e o comentário do Tomás (substitui o `ThoughtToastPanel` provisório da F1-05, removido). `LanternController` passou a levantar `SO_LanternOverheatStarted/Ended` e o tremeluzir do sobreaquecimento desceu de ruído a ~15 Hz para uma onda a 2,5 Hz (`uispec.md` §1: nada pisca mais de 3×/s). Menu de debug ganhou "Perseguição on/off" e "Simular memória recuperada" (ainda não há F3-02/F2-03). Ferramenta **Aurora/Setup/F1-11 HUD**.
- 2026-12-14 — Testes: PlayMode 39/39 (5 novos do HUD, com as durações reais). Verificado por captura em Play com todos os elementos ao mesmo tempo (`Logs/f111_02_hud_all.png`) — o cartão da memória aparecia cortado numa primeira captura só por estar a meio do deslize (confirmado pelo layout e por nova captura). Falta o olhar do utilizador.

- 2026-12-14 — Corrigido o input morto no Editor (`ProjectWideActionsGuard` + recarga de domínio adiada após testes PlayMode; o rato real fica desligado durante os testes PlayMode).
- 2026-12-15 — HUD redesenhado a pedido do utilizador ("moderno e bem creepy" → direção "papelaria do hotel podre", dentro do `uispec.md`): 12 imagens geradas pelo Unity AI (etiqueta de bagagem, polaroide + foto sépia com figura fantasma, sino, lanterna rachada, papel rasgado, vinheta de bolor/veias, ícones dos 4 itens; ~108 pontos), fontes Limelight + Cormorant Garamond, animações (balançar, revelar, tinta, pulsação ≤1,25 Hz). Memória passou de 3 s para 4,5 s para a foto ter tempo de revelar. PlayMode 39/39; capturas `Logs/hud_v3_a.png`, `Logs/hud_v4_mem2.png`.
- 2026-12-15 — Mochila: células maiores (150 px) para caberem os novos ícones; a etiqueta "Na mão" já não os tapa. Aprovado pelo utilizador, que pediu para fechar a fase (`DONE`), o que fecha a Fase 1.

## Ideias
