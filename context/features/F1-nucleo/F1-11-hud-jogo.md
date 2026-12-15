# F1-11 — HUD de jogo
**Estado:** REVIEW · **Depende de:** F1-03, F1-04, F1-05, F1-06 · **Assemblies:** Aurora.UI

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

## Ideias
- Notificação de memória: cartão maior, estilo polaroide, com a fotografia a "revelar" (branco → imagem em ~1 s) antes de deslizar para fora (`uispec.md` §3.3). Adiado pelo utilizador até existirem fotos reais das memórias (F2-03).
