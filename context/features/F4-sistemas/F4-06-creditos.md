# F4-06 — Créditos
**Estado:** DONE · **Depende de:** F4-01 · **Assemblies:** Aurora.UI

## Objetivo
Um ecrã de créditos partilhado: acessível do Menu Principal (`uispec.md` §3.2) e reutilizado no final do jogo, a rolar sobre o livro de hóspedes a fechar (`uispec.md` §3.10, F6-06).

## Contexto na história
No final, os créditos rolam sobre o livro de hóspedes a fechar; terminam com a chave de latão e o nome do Tomás.

## Âmbito
**Inclui:** `CreditsScreen` (UI Toolkit) com texto a rolar a velocidade configurável, `Back` cancela (chamado do Menu) ou salta para o fim, conteúdo de créditos num SO/JSON simples (não hard-coded; títulos e frases nas String Tables, nomes próprios e licenças no asset — decisão de 2026-12-24).
**Não inclui:** a cena do livro de hóspedes a fechar em si (arte/animação, F6-06) — este item só fornece o ecrã/rolo de texto que a F6-06 invoca por cima.

## Especificação
1. `CreditsScreen`: lista de secções (estúdio, cargos, agradecimentos) definida num asset simples; rola a velocidade constante configurável.
2. Invocado do Menu Principal sobre um fundo próprio; `Back` sai a qualquer momento e volta ao Menu.
3. Invocado pela F6-06 sobre o livro de hóspedes a fechar — aceita um parâmetro de fundo transparente para esse caso (a F6-06 decide se aí também se pode saltar).

## Origens a creditar
| O quê | Autor / origem | Licença |
|---|---|---|
| Haunted Hotel Asset Pack 1.1.0 (`Assets/Assets/`): cenário, inimigos de teste e base do Tomás | Not Jam — https://itch.io/profile/not-jam · https://not-jam.itch.io/haunted-hotel-asset-pack | CC0 1.0 (`Assets/Assets/licence.txt`, lida a 2026-12-24). Crédito opcional, incluído por decisão do utilizador. |
| Limelight, Cormorant Garamond | `UI/Fonts/` | OFL |
| Imagens | Unity AI | por confirmar (`aitroop.md` P3) |
| Sons e parte da música | ElevenLabs | `aitroop.md` P3 |
| Temas da Receção e do confronto | Utilizador, com a Suno | `aitroop.md` P3 |

## Critérios de aceitação
- [x] Créditos do Menu Principal rolam do início ao fim; `Back` volta ao Menu a qualquer momento.
- [x] O mesmo ecrã funciona com fundo transparente (verificado visualmente sobre um placeholder colorido).

## Testes
- PlayMode: `Back` fecha o ecrã e devolve o foco ao Menu Principal.

## Registo
- 2026-12-24 — Plano aprovado (custo 0; crédito a Dinis Miguel Costa; sem agradecimentos; títulos traduzidos). Feito: texto a rolar na página direita do livro, fundo transparente, avisos de licença do software incluído nas builds.
- 2026-12-24 — Revisão (Dramaturgo): aprovado, dois acertos no inglês. Revisão (Guardião): recusado por avisos em falta; corrigido: texto da OFL, Oniguruma (o aviso da Unity omite-o) e FidelityFX FSR 1; retirados Eigen/libigl (só Editor). Acrescentado: parar o texto ao recuar, com indicação no ecrã.
- 2026-12-24 — EditMode 269/269, PlayMode 129/129. Visto no Editor: livro em PT e EN, fundo transparente sobre o menu. Dura cerca de 3 min e meio sem acelerar, quase tudo licenças. Falta o teste do utilizador; comando real e Web no fim da fase.
- 2026-12-24 — A pedido do utilizador, as licenças saíram dos créditos para uma página própria (botão **Licenças** no mesmo ecrã). Os créditos duram cerca de 25 s; as licenças cerca de 3 min. EditMode 269/269, PlayMode 130/130. Visto no Editor em PT: créditos, licenças e fundo transparente. Falta o teste do utilizador.
- 2026-12-24 — DONE, com o acordo do utilizador; merge no `main`.
- **Antes do lançamento:** rever os avisos na build final (a `com.unity.pipeline`/Roslyn pode deixar de lá estar) e os termos do Unity AI (`aitroop.md` P3).

## Ideias
