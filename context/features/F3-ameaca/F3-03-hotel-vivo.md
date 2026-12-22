# F3-03 — Eventos do hotel vivo
**Estado:** DONE · **Depende de:** F3-02 · **Assemblies:** Aurora.Hotel

## Objetivo
O próprio edifício é um antagonista. Um diretor de eventos dispara armadilhas e anomalias com ritmo, para que o hotel pareça vivo sem se tornar previsível nem cansativo.

## Contexto na história
"Escadas dobram-se sob os seus pés, elevadores tentam esmagá-lo, espelhos devolvem movimentos diferentes dos seus e quartos inteiros desfazem-se quando ele encontra a saída." O pai, em segredo, sabota portas e envia avisos pelas instalações elétricas.

## Âmbito
**Inclui:** `HotelDirector` (ritmo/tensão), `HotelEventDefinition`, 6 eventos-base, avisos do pai.
**Não inclui:** eventos únicos de cada ala (criados nas features de conteúdo com estas peças).

## Especificação
1. **HotelDirector:** valor de tensão 0–1 que sobe com tempo em sala/ruído e desce após eventos; dispara eventos elegíveis da sala com cooldown global e por tipo; nunca durante diálogo/memória; eventos scriptados ignoram o diretor.
2. **Eventos-base** (cada um `HotelEventDefinition` + prefab):
   - **Escada que se dobra** — degraus inclinam até rampa; o jogador escorrega para baixo se não sair em 1.5 s.
   - **Elevador com medo** — elevador que treme, recusa andares, pode fechar portas para esmagar (fugir a tempo; falhar = apanhado).
   - **Espelho dessincronizado** — o reflexo atrasa-se e depois faz outra coisa; alguns espelhos mostram a solução de um puzzle.
   - **Corredor que muda** — ao sair do campo de visão (porta fechada atrás), a `RoomConnection` muda de destino (usa F1-02).
   - **Quarto que se desfaz** — ao encontrar a saída, o quarto colapsa (tiles a cair, sprites a desintegrar) e começa uma mini-perseguição.
   - **Campainha / vozes** — sons de receção e chamadas pelo nome em salas vazias (sem perigo, só tensão).
3. **Avisos do pai:** `ElectricalHint` — lâmpadas que piscam em código (padrão) indicando caminho seguro; tomadas que faíscam junto a ferramentas escondidas. Desbloqueiam "Notas do pai" (F2-03) quando reconhecidos.
4. Todos os eventos respeitam "reduzir flashes" e "reduzir tremor de câmara" (F4-02).

## Critérios de aceitação
- [x] Os 6 eventos funcionam isolados numa sala de teste. *(9 salas na sandbox, vistas no Editor e no build Web)*
- [x] Com o diretor ativo 10 min numa ala de teste: nenhum evento repetido seguido, nenhum durante diálogo. *(simulação EditMode: 11 eventos, 3 perigosos, sem repetições nem eventos em diálogo; a sessão real fica para a primeira ala, F5 — acordado com o utilizador)*
- [x] Corredor que muda altera o destino sem o jogador ver a troca. *(montado e coberto pela lógica; validação a jogar na primeira ala, F5)*
- [x] Aviso elétrico leva a uma ferramenta escondida. *(montado na sala elétrica; validação a jogar na primeira ala, F5)*

## Testes
- EditMode: elegibilidade e cooldowns do diretor.
- PlayMode: elevador esmaga se o jogador ficar; não esmaga se sair.

## Registo
- 2026-12-22 — Implementada (codespec §5.19). Desenho do Realizador (ritmo, eventos segundo a segundo, sandbox), brief do Diretor Criativo, textos do Dramaturgo (avisos e comentários da Beatriz, duas notas do pai). Arte Unity AI: escada, elevador, espelho, lâmpada/tomada (36 pontos); 14 sons ElevenLabs (51 créditos; o clique da lâmpada ficou pendente na ElevenLabs, sem custo). Sussurro "quase Tomás" pelo modelo de SFX, sem voz de personagem (decisão do utilizador). Desvios: ritmo afinado na simulação (ambiente custo 0,15–0,2, cooldown global 45/60 s em vez de 25/45 s — com os números originais os perigos nunca aconteciam); eventos montados pelo construtor sem prefab próprio; a "ala de teste" são as 9 salas com o diretor ativo. Revisão do Guardião da Qualidade: corrigidos alocações por frame, perigo armado a arrancar em diálogo/memória, diretor preso num perigo armado (descanso de 30 s ao desarmar, só a sala atual bloqueia), apanhado do elevador interrompido, quarto que se desfaz em ciclo, deslize da escada preso, registo duplicado dos scriptados, buffer do espelho, recusa do elevador, 30 s de calma depois da viagem inofensiva. EditMode 219/219, PlayMode 73/73. Visto no Editor: escada, elevador, espelhos, sala elétrica.
- 2026-12-22 — Teste do utilizador (build Web): difícil testar na sandbox. Corrigido: degraus sobem-se a andar (esquerda/direita; escadas de mão continuam com cima/baixo) e o patamar vai até à porta; o reflexo do espelho aparece invertido dentro do vidro (estava escondido atrás do Tomás); a chave do quarto que se desfaz deixa de passar pelo inventário (a chave de latão já apanhada recusava-se e o quarto nunca colapsava); na sandbox a tensão sobe 6× mais depressa e o painel do diretor mostra tensão e eventos. EditMode 219/219, PlayMode 74/74.
- 2026-12-22 — DONE com o OK do utilizador, nos termos acordados: a sandbox não deixa avaliar o medo nem o ritmo; a validação a sério (sessão de 10 min, corredor, aviso elétrico, se assusta) faz-se nas primeiras alas reais (F5). Build Web testado no browser pelo utilizador.

## Ideias
- Acessibilidade (uispec §3.8): legenda/indicador visual para a campainha e os sussurros ("[sussurro ao longe, à esquerda]") quando existir a opção na F4-02.
- `SFX_Light_Buzz_Loop` (pago) ainda não está ligado: serve às luzes frias do hotel (o contrário do pai) quando houver lâmpadas do hotel a falhar.
- Com duas alas carregadas ao mesmo tempo haveria dois diretores sobre a mesma lista de eventos: um diretor por ala ativa só.
- Eventos que respondem à forma de jogar (quem usa muito a lanterna vê mais espelhos).
- A mobília decorativa da `SCN_PrototypeSandbox` (F1-08, Registo 2026-10-24) já tem `BoxCollider2D isTrigger` na layer `Trigger` só por não bloquear o jogador — podem servir de gatilho de exemplo para sustos/sugestões ambientais sem reconstruir a cena.
