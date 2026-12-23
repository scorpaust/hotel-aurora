# F4-01 — Menus, pausa e opções
**Estado:** DONE · **Depende de:** F1-06, F2-04 · **Assemblies:** Aurora.UI

## Objetivo
Todos os ecrãs de sistema de `uispec.md` §3 implementados em UI Toolkit, com o tema Aurora e navegação completa por gamepad.

## Contexto na história
O menu principal é a fachada do Aurora à noite, com as janelas a acender.

## Âmbito
**Inclui:** splash/aviso, menu principal, slots (novo/continuar/carregar/apagar), pausa, opções (áudio, vídeo, controlos-base, idioma), game over, créditos placeholder, `UIRouter`, tema `Aurora.tss`, `PanelSettings`.
**Não inclui:** rebinding e acessibilidade completos (F4-02).

## Especificação
1. `UIRouter` com pilha de `UIScreen`; `Back` fecha o topo; foco inicial sempre definido.
2. Tema com variáveis de `uispec.md` §1; molduras 9-slice placeholder; fontes incluídas.
3. Menu principal: Continuar (só se houver save), Novo jogo (escolhe slot), Carregar, Opções, Créditos, Sair (oculto no Web).
4. Splash: aviso de conteúdo + "Carregue em qualquer tecla" (no Web dá foco e desbloqueia áudio).
5. Opções gravadas no ficheiro de definições (F1-06), aplicadas de imediato, com "Repor predefinições".
6. Vídeo no Web: esconder resolução/V-Sync; mostrar só fullscreen e qualidade.
7. Pausa: Retomar, Livro de hóspedes, Opções, Voltar ao último checkpoint (confirmação), Menu principal (confirmação).
8. Testar 16:9, 16:10 e 21:9.

## Critérios de aceitação
- [x] Todo o fluxo menu → jogo → pausa → opções → menu sem rato. *(testes com teclado e comando simulados; percorrido só com teclado na build Web)*
- [x] Opções persistem entre sessões (PC e Web). *(teste em ficheiro real; na build Web, volume e jogo guardado mantêm-se depois de fechar e reabrir o browser)*
- [x] Nenhuma cor literal fora do tema; nenhum texto hard-coded.
- [x] Layout correto nas três proporções. *(capturas em 16:9, 16:10 e 21:9)*

## Testes
- PlayMode: `UIRouter` empilha/desempilha e devolve foco ao ecrã anterior.

## Registo
- 2026-12-23 — Implementada (codespec §5.20). Decisões do utilizador: só volume geral até à F4-03; vídeo só com ecrã inteiro e sem "qualidade" (resto na F4-05); controlos só para ler (F4-02); novo jogo começa na sandbox até à F5-01; perseguição tolerante, flashes e tremor ficam no F9 até à F4-02. Fachada aprovada pelo utilizador. Unity AI: 4 imagens cotadas a 36 pontos, mas o saldo desceu 45 (por esclarecer). ElevenLabs: 26 créditos, mais 1 de um clique falhado (o `SFX_Light_Click` foi feito por script). Textos revistos pelo Dramaturgo; "The Last Guest" como subtítulo inglês, por confirmar. Revisão do Guardião da Qualidade: corrigidos o aviso inicial que tapava os cliques do menu, foco preso nos jogos guardados, lanterna a responder na pausa, falhas a meio sem saída, saves ilegíveis dados como vagos, save antigo apagado antes de haver novo, som do mundo a tocar na pausa, nomes do comando em inglês e os pontos menores. EditMode 223/223, PlayMode 84/84.
- 2026-12-23 — DONE, com o OK do utilizador. EditMode 223/223 e PlayMode 84/84 repetidos no fim. Por verificar com hardware real: comando físico, ecrã inteiro no browser e o som de ouvido. Antes de publicar: pesquisar se "The Last Guest" já é nome de outra obra.

## Ideias
