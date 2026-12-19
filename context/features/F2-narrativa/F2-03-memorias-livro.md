# F2-03 — Memórias e livro de hóspedes
**Estado:** DONE · **Depende de:** F2-01 · **Assemblies:** Aurora.Narrative, Aurora.UI

## Objetivo
As memórias são a moeda da história. Recuperá-las desbloqueia cenas, verdade sobre os monstros e progressão. O livro de hóspedes reúne tudo.

## Contexto na história
O hotel rouba memórias "uma noite de cada vez". Cada confronto devolve uma. Tomás também recupera fragmentos da noite em que o pai o fez esquecer.

## Âmbito
**Inclui:** `MemoryDefinition`, fragmentos (colecionáveis que compõem uma memória), cena de memória (Timeline em sala "do passado" jogável curta), `GuestBookEntry`, livro de hóspedes (`uispec.md` §3.6), notas do pai, planta do hotel.
**Não inclui:** conteúdo final de cada memória (F5/F6 preenchem).

## Especificação
1. `MemoryDefinition`: id, ala, título/descrição localizados, fragmentos necessários (1–5; a memória do Tomás tem 5), `Timeline` ou cena de memória, flags resultantes, fotografia (sprite).
2. Tipos: **Memória de hóspede** (de um boss — revela quem foi), **Memória do Tomás** (a noite esquecida, 5 partes ao longo do jogo), **Memória do fundador** (final).
3. Recuperar → notificação (fotografia a revelar) → se completa, toca cena; regista em `WorldFlags`.
4. **Cena de memória:** a sala muda para a versão do passado (paleta quente, sem ameaça); o jogador anda livremente 30–90 s; termina por gatilho.
5. Livro de hóspedes com 4 abas (Memórias, Hóspedes, Notas do pai, Planta). Entradas desbloqueadas por flags. **A página da Beatriz existe mas fica em branco até ao final.**
6. Planta: salas visitadas por andar, gerada a partir de `RoomDefinition` + flags de visita.

## Critérios de aceitação
- [x] Recolher 3 fragmentos de teste completa uma memória e toca a cena.
- [x] Livro mostra entradas certas conforme flags, navegável só com gamepad.
- [x] Planta atualiza ao visitar uma sala nova.
- [x] Tudo persiste no save.

## Testes
- EditMode: desbloqueio de entradas por flags; progresso de fragmentos.
- PlayMode: cena de memória entra e sai sem perder estado.

## Registo
- 2026-12-17 — Implementada (`codespec.md` §5.15). 9 imagens no Unity AI (81 pontos): as 5 fotografias da memória do Tomás, conforme os momentos das F5/F6, o livro, o papel da planta, o fragmento e a Receção do passado. Decisões do utilizador: passado em sépia. Textos provisórios. A cena do passado é jogável e não usa Timeline.
- 2026-12-17 — Testes: EditMode 167/167, PlayMode 53/53 (`GuestBookTests`, `GuestBookPlayModeTests`). Confirmado em jogo (`Logs/f203_sheet.png`, `Logs/f203b_sheet.png`). *Save During Play* do Cinemachine desligado no Editor, a pedido do utilizador: sujava a cena com a posição da câmara. Falta o teste à mão do utilizador.
- 2026-12-17 — O primeiro build Web mostrou que apanhar a nota não abria o livro: nos builds, um evento usado pelo Boot e por uma cena Addressable existe em duplicado e as cópias não se ouviam (desde a F1-06; afetava também checkpoint, comentários do Tomás e aviso da lanterna, só nos builds). Corrigido com `EventChannel`. Corrigido também o teste da escada, que dependia do número de frames. EditMode 168/168, PlayMode 53/53.
- 2026-12-17 — Build Web do commit `3811e52` percorrido no Edge com teclado simulado (`Logs/wl_s1.png` a `wl_s5.png`): a nota e a página abrem o livro, os 3 fragmentos tocam a cena do passado e o Tomás volta ao sítio, `J` e `Z`/`X`, planta, "Progresso guardado" e comentário do Tomás. Aviso da lanterna não visto no browser. Dois defeitos visuais antigos, por corrigir: ao mudar de sala a câmara desliza até à sala nova e vê-se o caminho quando o ecrã clareia (F1-02); o botão de ecrã inteiro da página tapa parte da legenda do checkpoint. Falta o teste à mão do utilizador.
- 2026-12-19 — Teste do utilizador no browser: ao apanhar a chave de fendas, o papel "item apanhado" (F1-11) tapava o Tomás e a Beatriz durante 2 s, ao mesmo tempo que entrava a etiqueta. O papel passou para baixo dos pés e uma ferramenta que vai logo para a mão mostra só a etiqueta. EditMode 168/168, PlayMode 54/54; confirmado em jogo no Editor (`Logs/hudfix.png`), falta no build Web.
- 2026-12-19 — Corrigidos, a pedido do utilizador, os dois defeitos visuais antigos: a câmara corta em vez de deslizar quando o Tomás é teletransportado (`PlayerController.Warped`) e o botão de ecrã inteiro da página passou para o canto superior esquerdo. EditMode 168/168, PlayMode 55/55. Falta confirmar no build Web.
- 2026-12-19 — Build Web do commit `d028774` confirmado no Edge (`Logs/wn_s1.png` a `wn_s3.png`): a câmara corta ao mudar de sala, "Progresso guardado" inteiro, etiqueta e papel sem tapar as personagens, aviso da lanterna a sobreaquecer. Comando não testado no browser. Falta o teste à mão do utilizador.
- 2026-12-19 — O utilizador voltou a ver as personagens desaparecer depois de apanhar a chave. Percurso completo repetido no browser: apanhar a chave não as esconde, mas as salas da sandbox não tinham parede nas pontas e, andando para a direita, o Tomás saía da sala e a câmara ficava (desde a F1-02). Paredes acrescentadas às 5 salas (**Aurora/Level Generator/Add Room End Walls**), com teste. EditMode 170/170, PlayMode 55/55 (`HoldingLessThanDuration_ThenReleasing_Cancels` falhou uma vez e passou na seguinte). Por confirmar com o utilizador que era isto, e no build Web.
- 2026-12-19 — Testada no browser pelo utilizador, que deu o OK para fechar: DONE. Ficam por confirmar no próximo build Web as paredes das salas da sandbox e o comando.

## Ideias
