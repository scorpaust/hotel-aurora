# F3-02 — Perseguições
**Estado:** DONE · **Depende de:** F3-01, F1-06 · **Assemblies:** Aurora.Gameplay, Aurora.Hotel

## Objetivo
Sequências de fuga tensas mas justas: o jogador sabe sempre para onde ir, falha perto do checkpoint e recomeça em segundos.

## Contexto na história
Bosses que perseguem pelos corredores; o hotel a desfazer-se atrás do Tomás; a fuga final do Aurora em colapso.

## Âmbito
**Inclui:** `ChaseSequence` (início, rota, fim), perseguidor genérico que segue o caminho com elástico, obstáculos interativos (portas a fechar, prateleiras a derrubar), "apanhado" e respawn, modo tolerante (acessibilidade).
**Não inclui:** perseguidores finais de cada boss (F5/F6 usam isto).

## Especificação
1. `ChaseSequence`: lista de salas/pontos, perseguidor, condições de vitória (chegar a X, fechar Y), checkpoint de recomeço próprio.
2. Estado global `Chase`: música, vinheta vermelha (`uispec.md` §3.3), Beatriz em modo aviso.
3. **Elástico:** o perseguidor acelera se o jogador estiver longe e abranda se estiver muito perto, para criar "quase-apanhado" sem injustiça. Parâmetros por perseguição.
4. **Obstáculos:** `ChaseObstacle` — o jogador interage para fechar/derrubar; atrasa o perseguidor N segundos. Alguns exigem ferramenta rápida (sequência de 1–2 passos).
5. **Apanhado:** fade, frase do hotel (`uispec.md` §3.9), respawn no início da perseguição ≤ 3 s. Sem animação gráfica.
6. **Modo tolerante:** perseguidor 15 % mais lento e elástico mais generoso.
7. Telemetria local (dev): número de mortes por perseguição para afinação.

## Critérios de aceitação
- [x] Perseguição de teste com 3 salas, 1 porta para fechar e 1 obstáculo com ferramenta.
- [x] Ser apanhado recomeça em ≤ 3 s com estado limpo.
- [x] Modo tolerante altera a dificuldade de forma percetível. *(15 % mais lento e mais folga, testado; o utilizador mantém-no como base do fácil)*
- [x] A direção correta é legível sem HUD (luz, Beatriz, composição). *(o utilizador chegou ao fim depois das correções)*

## Testes
- EditMode: cálculo do elástico.
- PlayMode: apanhado → respawn → estado `Chase` reiniciado.

## Registo
- 2026-12-22 — Implementada (codespec §5.18). Desenho do apanhado pelo Realizador, Diretor Criativo e Dramaturgo; 12 frases do hotel, 5 falas de regresso e 4 avisos da Beatriz. Arte Unity AI (porta, grade, carrinho, cartão de registo: 36 pontos) e 8 sons ElevenLabs (32 créditos). Revisão do Guardião da Qualidade recusou a primeira versão (um corredor de 72 u em vez de 3 salas, perseguição presa se outro sistema mudasse o estado, corridas no apanhado, só fuga para a direita): corrigido — perseguições atravessam salas (`Chase → Transition → Chase`, o perseguidor entra atrás pela porta), saída limpa quando interrompida, fuga nos dois sentidos, vitória também por flag ("fechar Y"), telemetria só em `AURORA_DEV`, ecrã do apanhado ~2 s. EditMode 207/207, PlayMode 69/69. Visto no Editor: sala 1 com o perseguidor atrás, porta para a sala 2 a meio da perseguição, ecrã do apanhado.
- 2026-12-22 — Teste do utilizador: depois de fechar a porta não percebeu como seguir (era preciso parar e carregar **E** na porta do fundo) e era sempre apanhado contra a parede. As portas para a frente passam a atravessar-se a correr durante a perseguição.
- 2026-12-22 — Teste do utilizador: depois de uma porta deixava de correr com o Shift premido. Causa: a porta troca o mapa de input (Cutscene) e, ao voltar, as ações de botão não releem um botão já premido. `Run`, `Crouch` e `LanternFocus` passam a ter *Initial State Check*; teste PlayMode `HeldRun_SurvivesAContextSwitch`. EditMode 207/207, PlayMode 70/70.
- 2026-12-22 — Teste do utilizador: só corria se largasse e voltasse a carregar o Shift. Causa real: o fôlego (4 s) esgotava-se e, com o Shift premido, nunca recuperava. Agora: sem fôlego recupera mesmo com o Shift premido e volta a correr a 30 % (`BreathResumeFraction`); em `Chase` a adrenalina não gasta fôlego (o elástico conta com o Tomás a correr). EditMode 209/209, PlayMode 70/70.
- 2026-12-22 — DONE com o OK do utilizador. Arte da sandbox é placeholder: as perseguições reais precisam de visuais finais (ver Ideias).

## Ideias
- **Três dificuldades (ideia do utilizador, 2026-12-22):** *Canja do Hotel* (fácil), *Check-in Normal* (normal) e *Suite Presidencial* (difícil), nomes a rever pelo Dramaturgo. O modo tolerante desta feature fica como base do fácil (`ChaseSettings` já tem os multiplicadores); o difícil pode apertar o elástico (menos folga, captura mais cedo, obstáculos a segurar menos). Escolha no Novo Jogo e nas Opções (F4-01), guardada nas definições; mexe também na furtividade (F3-01: suspeita mais rápida/lenta) — decidir numa feature própria antes da F4-01.
- **Jogo a sério (pedido do utilizador, 2026-12-22):** a sandbox é placeholder; as perseguições das alas (F5/F6, fuga final) têm de ser visualmente realistas — cenário, luz e personagens finais, o perseguidor com arte e animação próprias, obstáculos integrados no cenário (não sprites soltos), e a passagem entre salas e o fim da perseguição (regresso/continuação) encenados, não só uma porta iluminada.
- Música da perseguição (item 2 da ficha): fica para a F4-03; por agora só o stinger.
- Aproximação do perseguidor fora do ecrã só se ouve (passos, respiração): indicador visual de som nas Opções de acessibilidade (F4-01).
- Os passos do perseguidor (ElevenLabs) saíram como um arrastar contínuo; refazer (~5 créditos) se não convencerem a jogar.
- Ligar o Alert do `StealthEnemy` a uma perseguição quando um boss o pedir (F5/F6).
- Arte de armadilhas/obstáculos interativos (picos, lâminas, prateleiras a cair, etc.): o Haunted Hotel Asset Pack não tem nada reaproveitável para isto — decidido em F1-08 (2026-10-18) adiar para aqui. Preparar um brief para o Unity AI Assistant (mesmo estilo/técnica usada em F1-07 para o Tomás e os inimigos: paleta e contorno consistentes, pivot/baseline alinhado, slicing com margem transparente) quando esta feature arrancar.
