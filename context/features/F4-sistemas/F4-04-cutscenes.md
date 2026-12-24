# F4-04 — Cutscenes (Timeline)
**Estado:** DONE · **Depende de:** F1-01 · **Assemblies:** Aurora.Narrative, Aurora.UI

## Objetivo
Sequências scriptadas (Timeline) que bloqueiam o jogador de forma consistente, com Skip e reposição garantida do estado de jogo — usadas pelo diálogo (efeito `StartTimeline`, F2-01), pelas revelações dos bosses, pelo prólogo e pelo final.

## Contexto na história
A chegada ao Aurora, a revelação de quem cada boss foi (lanterna + Timeline), o fundador a lembrar-se do nome da filha, a fuga final — todas scriptadas.

## Âmbito
**Inclui:** `CutscenePlayer` (Aurora.Narrative) que recebe um `CutsceneDefinition` (`codespec.md` §5.4: referência a um Timeline asset + condições de disparo), entra em `GameState.Cutscene`, toca o `PlayableDirector`, trata `SignalEmitter`/`SignalReceiver` para disparar `GameEvent`s a meio da cutscene sem o `Aurora.Narrative` ter de referenciar sistemas de gameplay diretamente, e `Skip` (hold, ação `Cutscene.Skip` já prevista em `codespec.md` §6).
**Não inclui:** autoria das cutscenes de conteúdo em si (cada feature de conteúdo cria o seu Timeline); letterboxing visual é opcional/placeholder.

## Especificação
1. `CutscenePlayer.Play(CutsceneDefinition)`: guarda o `GameState` anterior, muda para `GameState.Cutscene` (troca o `InputContext` para o mapa `Cutscene` — gameplay/UI ficam desativados exceto `Skip`), obtém/cria um `PlayableDirector`, `.Play()`.
2. No evento `stopped` do `PlayableDirector`, repõe o `GameState` anterior.
3. `Skip`: avança o director até ao fim (`director.time = director.duration` ou `Evaluate`) — tem de produzir os mesmos efeitos finais que deixar correr até ao fim (os `SignalEmitter`s relevantes disparam à mesma, não só os clips visuais).
4. Sinais: `SignalEmitter` no Timeline + `SignalReceiver` mapeado a `GameEvent`s existentes — é assim que uma cutscene afeta `WorldFlags`/outros sistemas sem acoplamento direto.
5. Fallback de segurança: `CutsceneDefinition` nula ou Timeline já disparado (evitar repetição indevida por re-trigger) regista aviso e não bloqueia o jogador indefinidamente.

## Critérios de aceitação
- [x] Uma cutscene de teste (Timeline com 2 clips + 1 Signal) corre do início ao fim e devolve `GameState.Playing`.
- [x] Segurar `Skip` termina a cutscene instantaneamente e os efeitos codificados por Signal acontecem na mesma.
- [x] Durante a cutscene, `Move`/`Interact`/`Pause` não respondem; só `Skip` responde.
- [x] Sair a meio nunca deixa um Play seguinte preso em `GameState.Cutscene`.

## Testes
- EditMode: resolução do `GameState` anterior/seguinte.
- PlayMode: Timeline de teste corre e termina; `Skip` testado com `InputTestFixture`.

## Decisões
- **Guião da chegada (rascunho, 28 s):** hotel apagado e vento → o Tomás sai da névoa e pára em frente aos degraus → 1,5 s de silêncio → uma janela, espera, as outras cada vez mais depressa, silêncio, a última por cima da porta → a frase do convite → preto → campainha. A versão final é da F5-01.
- **Som em pista própria** e não na do Timeline, que tem um historial de falhar no browser.
- **Efeitos:** Signals durante a cena; o que precisa de `Playing` liga-se ao `OnEnded` do palco.

## Registo
- 2026-12-24 — `CutscenePlayer`, palco, pistas de legendas, fade e som, painel, zona, `StartTimeline`, F9 e o rascunho da chegada na sandbox. Visto em 16:9, 16:10 e 21:9; saltar confirmado com o teclado no Editor e com comando simulado em teste.
- 2026-12-24 — Revisão (Guardião da Qualidade, Realizador, Dramaturgo). Corrigido: num build a cena podia tocar sem imagem nem efeitos se fosse pedida de outra cena; sem palco ficava gasta sem aviso; faltava um passo "depois da cena" e o nome de quem fala nas legendas; o Tomás andava no sítio; uma zona podia disparar a meio de uma memória. Encenação: ritmo das janelas, câmara, volumes e campainha no escuro.
- 2026-12-24 — Teste do utilizador: a zona não arrancava a cena. Ver a cena pelo F9 gravava-a como vista e a zona, que só toca uma vez por save, já não a tocava. O F9 deixou de a gastar; confirmado a ver pelo F9, saltar, entrar pela porta e andar até à zona.
- 2026-12-24 — Testada e aprovada pelo utilizador. DONE.
- **A verificar na build Web do fim da F4:** imagem, som e saltar da cena no browser, e um comando real.

## Ideias
