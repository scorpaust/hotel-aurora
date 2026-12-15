# F2-02 — Beatriz, a companheira
**Estado:** DONE · **Depende de:** F2-01, F1-04 · **Assemblies:** Aurora.Gameplay, Aurora.Narrative

## Objetivo
Uma companheira fantasma que segue o Tomás, comenta o mundo, aponta atalhos e abre passagens que só um fantasma atravessa — sem nunca resolver os puzzles pelo jogador.

## Contexto na história
Beatriz conhece os atalhos, faz piadas nos piores momentos, espera pela mãe e teme encontrar o próprio nome no livro de hóspedes. No fim começa a desaparecer.

## Âmbito
**Inclui:** seguimento flutuante, posicionamento inteligente (não tapa o jogador nem a lanterna), `CallBeatriz` (dica contextual), passagens fantasma, reação à lanterna, linhas ambientais por gatilho, estado "a desaparecer" (para F6-06), comportamento em perseguições.
**Não inclui:** IA de combate (não existe), escolhas que a matem.

## Especificação
1. Movimento: segue com atraso suave (spring), flutua, atravessa paredes; teleporta em transições de sala.
2. **CallBeatriz:** ela vai até ao ponto de interesse mais relevante da sala (`HintPoint` com prioridade e condição de flag) e diz uma linha. Cooldown 20 s. Depois de 3 chamadas na mesma sala, dica mais explícita.
3. **Passagens fantasma:** `GhostPassage` — Beatriz entra, aparece do outro lado e abre um trinco/alavanca. Só quando o jogador está perto e pede (Interact na passagem).
4. **Lanterna:** se o foco lhe acerta, ela fica parcialmente "humana" (cor de pele, roupa da época) e faz um comentário — a primeira vez é um momento narrativo; nas seguintes, linhas curtas e raras.
5. **Linhas ambientais:** `BeatrizTrigger` em salas (uma vez por save), piadas com prioridade baixa; nunca durante uma perseguição exceto avisos ("Esquerda! Esquerda!").
6. **Perseguições:** afasta-se, mantém-se visível, aponta a direção da fuga.
7. **Desaparecer:** parâmetro 0–1 que reduz opacidade e corta linhas (usado no final).
8. Estado gravado no save (flags + sala).

## Critérios de aceitação
- [x] Segue o jogador por 3 salas, escadas e uma transição de ala sem ficar presa. _(salas e ala verificadas em jogo; nas escadas é o mesmo movimento, sem colisões, mas não foi testado à parte)_
- [x] CallBeatriz leva a uma pista válida e respeita cooldown.
- [x] Passagem fantasma abre a porta do outro lado.
- [x] Reação à lanterna acontece e a primeira vez grava flag.
- [x] Nunca bloqueia a visão do feixe da lanterna mais de 0.5 s.

## Testes
- EditMode: escolha de `HintPoint` por prioridade/condição.
- PlayMode: seguimento após transição de sala.

## Registo
- 2026-12-15 — Implementada (`codespec.md` §5.14). 3 poses em pixel art geradas com o Unity AI (4 pedidos, 36 pontos: a pose a apontar foi refeita por sair com outra roupa). Decisões aprovadas pelo utilizador: em vez de "cor de pele", a lanterna torna-a nítida e sólida (o jogo é em cinzentos); o save não guarda a posição dela.
- 2026-12-15 — Ajuste à spec: nas pistas, em vez de voar até ao ponto (saía do ecrã em salas largas), guia o Tomás sempre à vista até lá chegar.
- 2026-12-15 — Testes: EditMode 163/163, PlayMode 49/49 (`BeatrizLogicTests`, `BeatrizPlayModeTests`). Verificado na sandbox com capturas (`Logs/f202b_sheet.png`). As falas são provisórias. Falta o teste à mão do utilizador (teclado + comando).
- 2026-12-15 — Teste do utilizador: (1) não conseguia apontar a lanterna à Beatriz, que fugia sempre para o lado oposto — agora fica onde está quando ele se vira e vem para a luz com o foco (exceção deliberada ao limite de 0,5 s no feixe, que continua a valer para a luz normal); o teste antigo punha-a à força na luz e escondia o erro, o novo só usa o que o jogador pode fazer. (2) A passagem estava na RoomB, onde a porta da RoomA não leva por omissão — mudou para a RoomA. EditMode 163/163, PlayMode 50/50; confirmado em Play com teclas simuladas (`Logs/f202c_sheet.png`).
- 2026-12-15 — Testado pelo utilizador depois das correções: "correu bem". Foco da lanterna (F1-04) passou de azul-esverdeado a branco frio, a pedido dele. PlayMode 50/50. Por fazer: build Web com a Beatriz. Estado DONE; merge para `main`.

## Ideias
- Beatriz reagir ao jogador ficar parado muito tempo ("Estás a contar os azulejos?").
