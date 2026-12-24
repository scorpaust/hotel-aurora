# F4-02 — Rebinding, prompts e acessibilidade
**Estado:** DONE · **Depende de:** F4-01 · **Assemblies:** Aurora.Input, Aurora.UI

## Objetivo
Controlos totalmente remapeáveis com o Input System, ícones certos para cada comando e as opções de acessibilidade de `uispec.md` §3.8.

## Contexto na história
Nenhum direto; essencial para Steam Deck e para jogadores sensíveis a sustos e flashes.

## Âmbito
**Inclui:** ecrã de rebinding por dispositivo, deteção de conflitos, gravação de overrides, sprites de prompts por família de dispositivo, "segurar vs alternar", acessibilidade (legendas, escala UI, flashes, tremor, perseguição tolerante, indicadores visuais de som).
**Não inclui:** Steam Input API nativa (o Input System cobre via Gamepad; F7-02 verifica).

## Especificação
1. Rebinding com `PerformInteractiveRebinding()`: excluir rato em movimento, `Esc` cancela; conflitos avisados com opção de trocar.
2. Overrides: `SaveBindingOverridesAsJson` / `LoadBindingOverridesFromJson` no ficheiro de definições; "Repor" por ação e geral.
3. **Prompts:** `InputPromptProvider` devolve sprite/ícone para (ação, dispositivo atual) usando `GetBindingDisplayString` + mapeamento para sprites (Keyboard, Xbox, PlayStation, Steam Deck, Genérico). Atualiza todos os prompts ao trocar dispositivo.
4. **Segurar vs alternar** para Run, Crouch e LanternFocus (o código de gameplay recebe sempre um estado booleano).
5. **Acessibilidade:** legendas (tamanho, fundo, nome de quem fala), escala UI 80–150 %, reduzir flashes (limita frequência/intensidade de luz e eventos), reduzir tremor de câmara (Cinemachine impulse multiplicado), perseguição tolerante (F3-02), indicadores visuais para sons de ameaça (seta discreta na borda do ecrã).
6. Vibração on/off e intensidade.

## Critérios de aceitação
- [x] Remapear Interact no teclado e no gamepad e confirmar após reiniciar.
- [x] Prompts mudam instantaneamente ao trocar de teclado para comando e vice-versa.
- [x] Modo "alternar" para correr funciona.
- [x] Reduzir flashes elimina flashes > 3 Hz em toda a cena de teste do hotel vivo.

## Testes
- EditMode: round-trip de overrides; resolução de ícone por dispositivo.
- PlayMode (`InputTestFixture`): rebinding simulado.

## Registo
- 2026-12-23 — Implementação (sem custos). Decisões do utilizador: Interagir muda também avançar diálogos e confirmar nos mecanismos; vibração já nesta feature (3 momentos); as legendas são os diálogos e os balões, porque não há vozes. Desvios: `InputPromptProvider` chama-se `InputPrompts` e os símbolos são desenhados em código, sem sprites; a escuta é uma `RebindingOperation` própria, porque `PerformInteractiveRebinding` exige desligar a ação. Textos revistos pelo Dramaturgo (9 alterados). Flashes medidos ao vivo na sandbox: máximo 3 por segundo. Por confirmar com um comando físico: vibração e símbolos PlayStation/Deck.

- 2026-12-24 — Revisão do Guardião: recusada com 2 bloqueantes (agachar alternado mudava ao sair de menus com o mesmo botão; a pergunta da troca respondia-se sozinha com A/B), 3 importantes e menores; todos os do código corrigidos, com testes. Ficam por fazer de `uispec.md` §3.4/§3.8: inverter eixos da lanterna e velocidade do texto (não estavam no âmbito). No DualShock 4 o botão Share aparece como "Create", o nome da DualSense.
- 2026-12-24 — EditMode 234/234, PlayMode 94/94. Build Web (a8191a4) vista no Firefox: Interagir mudado para G funciona no jogo, aparece no aviso e mantém-se depois de fechar e reabrir o browser, tal como a escala de 150 %; menus vistos em 16:9, 16:10 e 21:9. Em REVIEW, à espera do teste do utilizador; comando físico por testar.
- 2026-12-24 — Testada e aprovada pelo utilizador. DONE.
- 2026-12-24 — Corrigido (visto durante a F4-04): em modo alternar, a corrida podia parar ao passar uma porta, porque o tempo com os controlos desligados contava como estar parado.

## Ideias
