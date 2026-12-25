# F4-03 — Áudio adaptativo
**Estado:** DONE · **Depende de:** F3-02 · **Assemblies:** Aurora.Audio

## Objetivo
Num jogo com pouco HUD, o som é a interface principal: tensão, direção do perigo, pistas do pai, o hotel a respirar.

## Contexto na história
Música no salão para convidados invisíveis, a campainha da receção, o telefone, a voz do pai pelas instalações elétricas.

## Âmbito
**Inclui:** `AudioMixer` (Master, Music, SFX, Ambience, UI, Voice), `IAudioService`, música por camadas ligada à tensão, ambiente por sala, SFX com pooling e variação, snapshots (normal, escondido, perseguição, memória, pausa), áudio posicional 2D, desbloqueio no Web.
**Não inclui:** música final composta (placeholders livres de direitos ou gerados temporários).

## Especificação
1. Mixer com grupos acima, volumes ligados às opções (dB, curva logarítmica).
2. **Música por camadas:** stems sincronizados (base, tensão, perigo); `HotelDirector.Tension` e estado `Chase` controlam os volumes com transições de 1–2 s.
3. **Ambiente por sala** (`RoomDefinition.ambience`), crossfade em transições.
4. **SFX:** `SfxDefinition` (clips, variação de pitch/volume, prioridade, raio); pool de `AudioSource`. Passos dependem do material do piso.
5. **Snapshots:** Escondido (abafado), Perseguição, Memória (reverb quente), Pausa (low-pass).
6. Web: só iniciar áudio depois do primeiro gesto (splash); música em *streaming* comprimido; verificar latência.
7. Legendas de efeitos importantes ligadas a F4-02 (indicadores visuais).

## Critérios de aceitação
- [x] Volumes das opções afetam os grupos certos e persistem.
- [x] Entrar numa perseguição sobe as camadas sem cortes audíveis.
- [x] Escondido abafa o som; sair repõe.
- [x] Sem erros de autoplay no Chrome/Firefox. *(Medido em Firefox, Chrome e Opera GX na build Web do fim da F4; ouvido pelo utilizador no Opera.)*

## Testes
- EditMode: conversão volume linear ↔ dB.

## Desvios à especificação
- **Sem stems:** os temas são ficheiros inteiros. A tensão é uma camada separada, por cima do tema da sala.
- **"Snapshots" por script:** o Web só suporta volumes de grupo no mixer, sem filtros. Fora do Web há também low-pass e reverb.
- **Sem streaming no Web:** o browser não o suporta; a música fica comprimida em memória.
- **Sem pool nem `SfxDefinition`:** cada objeto tem a sua fonte fixa. Os passos por material já vinham da F3-01.
- **Fora desta feature:** telefone, voz do pai e música no salão são conteúdo das alas (F5/F6).

## Origem dos sons
| Som | Origem |
|---|---|
| `MUS_Boss_Loop`, `MUS_Reception_Loop` | Temas do utilizador, feitos na Suno com plano pago (confirmado pelo utilizador a 2026-12-24); exceção à decisão D1. |
| `MUS_Menu`, `MUS_Tension`, `MUS_Chase`, `MUS_Memory`, `AMB_Corridor`, `AMB_Hall`, `AMB_Service` | ElevenLabs, 2019 créditos no total (`costs.md`). |

## Registo
- 2026-12-24 — Mixer, `AudioDirector`, ambientes por sala, volumes nas Opções e nove loops. Na sandbox: tema da sala, camada de tensão, perseguição, esconderijo, pausa, confronto, memória, menu e ambiente por sala confirmados pelo estado das fontes e do mixer. Por confirmar: ouvido do utilizador, comando e browser (build do fim da F4).
- 2026-12-24 — Revisão (Guardião da Qualidade, Dramaturgo): corrigido um defeito da F3-01 (voltar ao checkpoint escondido deixava o Tomás preso no esconderijo e o som abafado), a música de confronto que sobrevivia a um load, o ambiente que subia nas portas de uma perseguição, a camada de tensão no apanhado e os créditos (ElevenLabs e Suno).
- **A verificar na build Web do fim da F4:** arranque do som em Chrome e Firefox; emenda dos loops (o browser recebe AAC; se falhar nos ambientes, usar `DecompressOnLoad`); corte da música ao voltar ao menu; peso no arranque dos cinco temas ligados ao Boot (~8,6 MB de origem; o do confronto pode passar a Addressable na F5).

- 2026-12-24 — DONE por decisão do utilizador. O arranque do som em Chrome/Firefox e o comando ficam para a build Web do fim da F4.
- 2026-12-25 — Build Web do fim da F4 (7ccf9e1): o utilizador não ouviu música na sandbox nem na cutscene. Medido no browser: o som sai (sandbox em Firefox e Chrome, cutscene em Firefox), mas o tema da receção abre ~12 dB abaixo do menu e com graves que colunas pequenas perdem. Subidos o tema (0,5 → 0,8) e a perseguição (0,75 → 1); menu sobe em 0,5 s; na `chegada` a música entra aos 6 s. Ouvido e aprovado pelo utilizador.
- 2026-12-25 — A causa principal era outra (o utilizador usa o Opera): com `window.chrome` o Unity descodifica cada música inteira antes de a tocar. Medido no Opera GX: menu 24 s, sala 16 s de espera; com o modelo da página a esconder essa marca, 0,3 s e 1 s. Ambientes passam a `DecompressOnLoad` no Web. EditMode 289/289, PlayMode 138/138. Ouvido e aprovado pelo utilizador.

## Ideias
