# F4-05 — Vídeo e gráficos
**Estado:** DONE · **Depende de:** F4-01 · **Assemblies:** Aurora.UI, Aurora.Core

## Objetivo
O separador "Vídeo" de `uispec.md` §3.8 completo: resolução, ecrã inteiro/janela, V-Sync, limite de fps, calibração de brilho, grão de filme.

## Contexto na história
Nenhum direto — conforto e acessibilidade visual (ligado ao "reduzir flashes" da F4-02).

## Âmbito
**Inclui:** ecrã de Vídeo dentro do `UIRouter` (F4-01); resolução + modo janela/ecrã inteiro (oculto no Web, `uispec.md` §3.8); V-Sync; limite de fps; imagem de referência para calibração de brilho; grão de filme on/off; tudo gravado nas Definições (ficheiro separado do progresso, `codespec.md` §7).
**Não inclui:** qualidade gráfica por tier (Low/Med/High de sombras/pós-processamento) — fica em Ideias até haver necessidade concreta em hardware fraco.

## Especificação
1. Resolução: lista de `Screen.resolutions` + toggle janela/ecrã inteiro — escondido no Web.
2. V-Sync: `QualitySettings.vSyncCount` 0/1.
3. Limite de fps: `Application.targetFrameRate`; desativado (ou ignorado) se V-Sync estiver ligado.
4. Brilho: imagem de referência clássica de calibração + slider que ajusta a exposição do Volume global URP.
5. Grão de filme: toggle que ativa/desativa o override de Film Grain no Volume global (`codespec.md` §3: "Post-processing (vinheta, grão, aberração)").
6. Tudo persistido no ficheiro de definições, aplicado de imediato (mesmo padrão da F4-01 item 5).

## Critérios de aceitação
- [x] Mudar resolução/V-Sync/fps aplica-se de imediato e persiste entre sessões.
- [x] No Web, resolução e V-Sync ficam escondidos (o ecrã inteiro continua, por ação do jogador); o resto funciona. (Regras testadas em EditMode; falta ver no browser, na build do fim da F4.)
- [x] Brilho e grão de filme têm efeito visível imediato.

## Testes
- EditMode: serialização das definições de vídeo.

## Decisões (aprovadas a 2026-12-24)
- O brilho muda só o jogo, não os menus; a imagem de calibração faz a mesma conta.
- Grão ligado por omissão, discreto, e desligado com "Reduzir flashes".
- V-Sync ligado por omissão no PC; escondido no Web, onde o browser manda.

## Registo
- 2026-12-24 — Definições, resolução, V-Sync, limite de fps, brilho com calibração e grão. 0 créditos: a imagem é desenhada em código.
- 2026-12-24 — Revisão (Guardião, Dramaturgo). Corrigido: "Automática" passa a seguir um monitor novo ao arrancar; linhas esbatidas certas depois de "Repor predefinições"; ecrã inteiro escondido no Android; três textos.
- 2026-12-24 — EditMode 264/264, PlayMode 119/119. Build Windows (dev, Mono; o módulo IL2CPP não está instalado neste computador): janela 1280×720 e 1280×800, reabrir mantém, tamanho impossível volta a automático (1440×810), automática em ecrã inteiro 1920×1080. Corrigido no `BuildRunner`: a troca Web → Windows deixava o separador do Web escolhido e a build falhava.
- 2026-12-24 — Revisão (Produtor): APROVADO COM NOTAS. Medir na build Web do fim da F4 (release, Firefox e Chrome, 1080p e ecrã inteiro): mesma sala, 60 s com grão, sem grão a 100 % e sem grão a 150 % de brilho, e com limite 30. Antes do lançamento: `BuildRunner` a exigir IL2CPP no Windows e a retirar `AURORA_DEV` das builds de release.
- 2026-12-24 — Teste do utilizador no executável Windows: tudo bem. EditMode 264/264 depois da correção do `BuildRunner`. DONE.
- 2026-12-24 — Dois defeitos encontrados pelo utilizador na build Windows. Salas magenta: o URP retirava da build o shader das luzes 2D, por só as procurar nas cenas da lista de build (as nossas estão nos Addressables); *Strip 2D Unused Variants* desligado. Rato sem efeito na pausa: a mochila fechada, transparente, apanhava-o; a mochila e o livro fechados passam a `visibility: hidden`. EditMode 265/265, PlayMode 126/126. Confirmado no executável: cores certas, passar por cima e clicar na pausa.
- **Fica para a build Web do fim da F4:** limite de 30, brilho e grão no browser, e o peso do grão.

## Ideias
- Tiers de qualidade gráfica (Low/Med/High) se o F7-01 (otimização Web) ou o feedback de hardware fraco vier a pedir.
