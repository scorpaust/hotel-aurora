# F2-04 — Localização PT-PT / EN
**Estado:** DONE · **Depende de:** F2-01 · **Assemblies:** Aurora.Core, Aurora.UI, Aurora.Narrative

## Objetivo
Todo o texto do jogo vem do pacote Localization; PT-PT é a língua de origem, EN completo antes do vertical slice público.

## Contexto na história
O nome do jogo e dos personagens não se traduz. "Aurora", "Tomás", "Beatriz" mantêm-se.

## Âmbito
**Inclui:** Locales `pt-PT` e `en`, String Tables por domínio (`UI`, `Dialogue_<Ala>`, `Items`, `Memories`, `GuestBook`, `Hints`), Asset Tables para imagens com texto, `ILocalizationService`, seleção inicial pela língua do sistema/browser, troca em runtime, fontes com fallback.
**Não inclui:** outras línguas (preparar só a estrutura).

## Especificação
1. Locales: `pt-PT` (default/fallback) e `en`.
2. Selector de arranque: língua guardada nas definições → língua do sistema → `pt-PT`.
3. Troca em runtime atualiza UI e diálogo abertos sem recarregar cena.
4. Smart Strings para variáveis (nome de ferramenta, contagens).
5. Fontes: TextCore/UI Toolkit com fallback para glifos PT; testar «», —, ç, ã, õ, ê.
6. Ferramenta `Aurora/Localization/Report`: chaves sem tradução EN, chaves órfãs, comprimento EN > 140 % do PT (risco de layout).
7. Exportar/importar tabelas em CSV para revisão externa.

## Critérios de aceitação
- [x] Nenhuma string visível hard-coded (pesquisa por literais em UXML/C# de UI).
- [x] Trocar língua no menu atualiza tudo imediatamente.
- [x] Relatório de localização sem erros para o conteúdo existente.
- [x] Web arranca na língua do browser.

## Testes
- EditMode: relatório deteta chave sem EN.

## Registo
- 2026-12-20 — Implementada (`codespec.md` §5.16). 121 textos em pt-PT e en (inglês britânico), em 7 tabelas; a antiga `Gameplay` saiu. Até à F4-01 o idioma troca-se no menu de debug (F9). Sem Asset Tables: ainda não há imagens com texto a traduzir.
- 2026-12-20 — Testes: EditMode 184/184, PlayMode 59/59 no Editor normal. Em `-batchmode -nographics` falharam 6 testes PlayMode de movimento com o mesmo código (causa por apurar).
- 2026-12-20 — Build Web do commit `0351fb9` no Firefox, com perfis vazios: browser em português e em francês → português; em inglês → inglês; a troca é imediata e mantém-se ao recarregar. Confirmadas também as paredes da F2-03. Capturas `Logs/loc_sheet.png`, `Logs/fx_s2.png`, `Logs/fx_s4.png`, `Logs/fx_en4.png`. Por confirmar: comando, outros browsers, revisão das falas da Beatriz em inglês e teste à mão do utilizador.
- 2026-12-20 — O utilizador aprovou as falas da Beatriz em inglês e deu o OK para fechar: DONE. Ficam por confirmar o comando e os outros browsers.

## Ideias
- Espanhol e francês para o lançamento Steam se o orçamento permitir.
