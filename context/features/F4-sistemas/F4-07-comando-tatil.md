# F4-07 — Comando tátil (Android)
**Estado:** DONE · **Depende de:** F4-01, F4-02 · **Assemblies:** Aurora.Input, Aurora.UI

## Objetivo
Jogar no telemóvel, em paisagem, com um comando no ecrã que faz parte do medo do hotel e que se usa sem pensar.

## Contexto na história
O hotel infiltra-se em tudo, até nos controlos: o latão mancha, o bolor sobe pelas bordas quando alguém está a caçar o Tomás.

## Âmbito
**Inclui:** comando no ecrã (`uispec.md` §3.11) a alimentar um Gamepad virtual (`codespec.md` §6.1), tipo de dispositivo `Touch` para os prompts, reações ao estado do hotel, opções de acessibilidade do comando, arte do comando.
**Não inclui:** build Android, loja e desempenho (F7-04).

## Especificação
1. Gamepad virtual alimentado pelo comando; gameplay sem alterações. Confirmar a API do Input System antes de escolher (dispositivo virtual vs `OnScreenControl`).
2. Layout por contexto de input (Gameplay, Mechanism, UI, Dialogue); aparece com toque, esconde-se com comando físico.
3. Mira da lanterna por arrasto na metade direita, com a regra de deslocamento relativo do rato.
4. Reações: perseguição (bolor e veias, latão escuro), lanterna a sobreaquecer (botão racha). Nada acima de 3 Hz.
5. Opções: tamanho, opacidade, lados trocados, mover e redimensionar, segurar vs alternar, desligar efeitos.
6. Arte pelo Operador Unity AI, com brief e aprovação do Diretor Criativo; custo aprovado pelo utilizador antes de gerar.

## Critérios de aceitação
- [x] O percurso da sandbox faz-se só com toque, sem nenhuma alteração no código de gameplay.
- [x] Os alvos têm pelo menos 9 mm e respeitam a safe area em 16:9, 19.5:9 e 20:9.
- [x] O comando reage à perseguição e à lanterna sem tapar a ação.
- [x] Trocar para comando físico esconde o comando no ecrã, e voltar ao toque mostra-o.

## Testes
- EditMode: layout por contexto de input; reposição de opções.
- PlayMode: toques simulados movem o Tomás e interagem.

## Registo
- 2026-12-24 — Comando no ecrã sobre um `Gamepad` virtual; gameplay sem alterações. Correr é empurrar o mostrador até à borda (decisão do utilizador). Menus, diálogos, mochila e livro por toque; opções de tamanho, opacidade, lados, efeitos, mover e redimensionar. Unity AI: 15 pontos (dos 45 aprovados), uma folha; as peças em falta foram compostas com arte já existente.
- 2026-12-24 — APK de teste (Aurora/Build/Android (Test APK)): 78 MB, ARM64, Android 8.0+, só paisagem, id provisório `com.hotelaurora.test`, chave de debug e `AURORA_DEV`. Por experimentar num telemóvel.
- 2026-12-25 — Testado pelo utilizador no telemóvel dele com a APK: tudo bem. Os formatos 16:9, 19.5:9 e 20:9 são verificados por testes automáticos; à vista, só 16:9 no Editor e o telemóvel. DONE.
- Fica para a F7-04: vibração do telemóvel, pausa em segundo plano, safe area e tamanho das linhas nos outros ecrãs de menu.

## Ideias
