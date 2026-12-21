# F3-01 — Esconderijos e furtividade
**Estado:** DONE · **Depende de:** F1-03 · **Assemblies:** Aurora.Core, Aurora.Gameplay, Aurora.Hotel, Aurora.UI

## Objetivo
Sem combate, a defesa do Tomás é não ser visto nem ouvido. Esconderijos e ruído dão ao jogador controlo sobre o medo.

## Contexto na história
Armários de quartos, debaixo de camas, carrinhos de limpeza, cortinas do salão, cacifos da piscina.

## Âmbito
**Inclui:** `HidingSpot` (entrar/sair/espreitar), sistema de ruído (passos, correr, objetos derrubados), perceção base dos inimigos (visão em cone + audição), lanterna como fonte de deteção, prender a respiração.
**Não inclui:** IA específica de bosses (F5/F6), perseguições (F3-02).

## Especificação
1. `HidingSpot : IInteractable`: entrar (animação curta), ficar escondido (sprite oculto, câmara aproxima ligeiramente), `Move` horizontal para espreitar, sair. Alguns esconderijos são "conhecidos" por certos inimigos (flag).
2. **Respirar:** dentro do esconderijo, com inimigo perto, `Interact` (hold) prende a respiração até 4 s; soltar cedo demais faz ruído.
3. **Ruído:** `NoiseEmitter` com raio e intensidade — andar (baixo), correr (alto), agachado (nenhum), objetos que caem (alto). Pisos podem multiplicar (vidro partido, madeira velha).
4. **Perceção (`Perception`)**: visão em cone com raycast a paredes; audição por raio; **lanterna ligada aumenta muito a visibilidade**; estados `Idle → Suspicious → Searching → Alert`.
5. Gizmos de debug para cones e raios.

## Critérios de aceitação
- [x] Inimigo de teste em patrulha não deteta jogador escondido nem agachado no escuro.
- [x] Correr perto dele leva a `Searching`; lanterna à vista leva a `Alert`.
- [x] Soltar a respiração cedo com inimigo perto revela o jogador.
- [x] Zero alocações por frame na perceção.

## Testes
- EditMode: transições de estado da perceção com estímulos simulados.
- PlayMode: patrulha + esconderijo.

## Registo
- 2026-12-20 — Plano aprovado; o utilizador confirmou a regra da respiração (prender até 4 s, soltar perto denuncia) e aprovou, do Realizador: respiração audível a 1,5 u sem prender, respiração presa salva também no esconderijo conhecido, câmara mais larga nas salas com furtividade. Sons (10, ElevenLabs, 42,8 créditos) e armário e cama (Unity AI, 18 pontos) gerados pelos operadores; briefs do Diretor Criativo. Detalhe em `codespec.md` §5.17 e `context/costs.md`.
- 2026-12-20 — EditMode 196/196, PlayMode 62/62 (`StealthTests`, `StealthPlayModeTests`). Os testes apanharam um erro: o arquejo media a distância aos olhos do inimigo e não ao chão. Em jogo no Editor: escondido atrás do inimigo fica calmo, de pé na luz dá Alert, o chão que range é detetado, câmara a 3,2. A montagem pôs primeiro tudo abaixo do chão do Tomás (as zonas de chão nem tocavam nele); corrigido. Erro de processo: recompilei com o Unity em Play.
- 2026-12-21 — Revisão do Guardião da Qualidade: RECUSADO por um bloqueante (o toque que fazia entrar podia fazer sair logo, conforme a ordem dos scripts; os testes não o viam por não usarem teclas). Corrigido, com teste de teclas a sério. Corrigidos também os importantes: prompt dentro do esconderijo com barra do ar e "Ouvem-te respirar!" (alternativa visual aos sons), câmara calculada para qualquer formato de ecrã, o Tomás visível até estar mesmo dentro, `Services.Unregister`, prova de zero alocações (teste EditMode com `GC.GetAllocatedBytesForCurrentThread`, 10 000 frames), passos mais altos no chão que range, e os menores. Cama refeita pelo Operador Unity AI (+9 pontos, a primeira não se lia como cama). EditMode 197/197, PlayMode 63/63. Esconderijos aprendidos não são guardados no save (lista, não flag): desvio aceite. Créditos e licenças dos sons e imagens gerados continuam por confirmar (P3 de `aitroop.md`), antes de publicar.
- 2026-12-21 — Som de soltar a respiração em segurança (ElevenLabs, 3,3 créditos). O utilizador deu o OK para fechar: DONE. Falta ouvir os sons em jogo e confirmar licenças antes de publicar.

## Ideias
- Luz da lanterna a escapar pelas frinchas do esconderijo (Realizador).
- Guardar no save os esconderijos que cada inimigo aprendeu.
