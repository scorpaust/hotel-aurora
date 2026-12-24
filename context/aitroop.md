# AI Troop — a equipa de agentes do Hotel Aurora

> Quem faz o quê quando o trabalho passa por agentes de IA, quanto pode gastar e quem decide.
> As instruções de cada agente estão em `ai_instructions.md`.
> Este ficheiro manda sobre a organização do trabalho. Sobre o código continuam a mandar `codespec.md` e `uispec.md`; sobre a forma de trabalhar, `rules.md`.

---

## 1. Decisões novas do utilizador (2026-12-20)

| # | Decisão | Consequência |
|---|---|---|
| D1 | **Todo o áudio** (efeitos sonoros, música, ambiente, vozes) e **todo o vídeo** (cutscenes pré-renderizadas, trailers) são pedidos através do **MCP da ElevenLabs**. | Nenhum som ou vídeo vem de bancos gratuitos, de outros geradores ou feito à mão sem decisão explícita do utilizador. **Exceção (2026-12-24):** os temas do confronto e da Receção são do utilizador, feitos na Suno. |
| D2 | Há **agentes de controlo de custos**: um que vê o total e um operador por cada sistema pago. | Nenhum pedido pago é feito sem passar pelo operador do sistema e caber no orçamento (§4). |
| D3 | Há agentes especialistas para qualidade e conformidade, criatividade, direção da história, texto e produção. | Revêem dentro das suas áreas e assinam o que lhes compete (§3). |
| D4 | **Android** passa a ser uma plataforma-alvo, ao lado de Web, Windows e Steam, **só em paisagem** e com um comando no ecrã que mete medo. | Já em `codespec.md` §2 e §6.1, `uispec.md` §3.11 e nas features F4-07 e F7-04. |
| D5 | **Não há tetos de custo: todo o gasto é aprovado pelo utilizador, um a um.** | O Tesoureiro apresenta cada custo e espera pelo "sim". |

---

## 2. A equipa

| Agente | Papel numa frase | Decide sobre | Nunca decide sobre |
|---|---|---|---|
| **Orquestrador** (a sessão principal do Claude Code) | Coordena, implementa as features e chama os outros quando a regra o diz. | Ordem do trabalho, código, integração. | Orçamento, tom da história, aprovação final: são do utilizador. |
| **Tesoureiro** | Vê o custo total do projeto em todos os sistemas pagos. | Se um pedido cabe no orçamento; alertas. | O que se gera: só se pode gastar. |
| **Operador Unity AI** | Faz e regista todos os pedidos ao Unity AI (imagens, sprites, texturas). | Modelo, parâmetros, referências, custo por pedido. | Direção visual: é do Diretor Criativo. |
| **Operador ElevenLabs** | Faz e regista todos os pedidos à ElevenLabs (SFX, música, vozes, vídeo). | Modelo, duração, formato, custo por pedido. | Que som ou cena se quer: é do Diretor Criativo e do Realizador. |
| **Operador Meshy** (reserva) | Só se o utilizador aprovar algo em 3D (ex.: um prop para render). | Igual aos outros operadores. | Usar o Meshy por iniciativa própria: o jogo é 2D. |
| **Guardião da Qualidade** | Código, UI, acessibilidade, conformidade legal e interoperabilidade. | Se algo cumpre `rules.md`, `codespec.md`, `uispec.md`, as leis e as regras das lojas. | Gosto estético ou narrativo. |
| **Diretor Criativo** | Coerência de toda a área criativa: arte, som, música, UI visual, vídeo. | Briefs criativos, aceitar ou recusar um asset gerado. | Custos e código. |
| **Realizador** (diretor de história, drama, terror e stealth) | Ritmo, tensão, medo e encenação de cada ala, perseguição, boss e cutscene. | Encenação, ritmo, onde o medo sobe e desce. | Acontecimentos principais, personagens com nome e final: são fixos (`rules.md` §9). |
| **Dramaturgo** | Revê todos os textos do jogo nas duas línguas. | Redação, voz de cada personagem, consistência de termos. | Acrescentar factos à história. |
| **Produtor** | Pós-produção e adaptação a Steam, Android e Web: builds, lojas, tamanhos, desempenho, lançamento. | Pipeline de builds, requisitos de cada loja, checklists de lançamento. | Conteúdo criativo. |
| **Zelador** | Procura o que já não está em uso: código, assets, pacotes, documentos, cópias repetidas nos builds. | O que propõe apagar, com prova. | Apagar: só propõe. O que foi pago é do utilizador. |

**O utilizador é o produtor executivo.** Aprova orçamentos, tom, desvios às regras, gastos acima do limite e tudo o que sai para fora (publicar, enviar para lojas, push).

---

## 3. Como entram no fluxo de uma feature

O fluxo de `CLAUDE.md` mantém-se; os agentes juntam-se em pontos fixos.

| Passo | Quem entra | O que entrega |
|---|---|---|
| 1. Ler a feature e propor o plano | Orquestrador; o **Tesoureiro** se houver custos; o **Realizador** se mexer em história, medo ou stealth; o **Diretor Criativo** se houver assets | Plano com custo estimado por sistema e brief criativo |
| 2. Aprovação | **Utilizador** | "Sim" ao plano e ao custo estimado |
| 3. Gerar assets | **Operadores** (Unity AI, ElevenLabs), com o brief do Diretor Criativo | Assets em `GeneratedAssets/` e `Assets/_Project/...`, e o registo de cada pedido no livro de custos |
| 4. Implementar | Orquestrador | Código e testes |
| 5. Rever textos | **Dramaturgo**, se houver texto novo ou alterado | Notas ou "aprovado", nas duas línguas |
| 6. Rever qualidade | **Guardião da Qualidade** | Lista de problemas por gravidade, ou "aprovado" |
| 7. Rever experiência | **Realizador** e **Diretor Criativo**, se a feature for jogável ou visual | Notas ou "aprovado" |
| 8. Build e plataformas | **Produtor**, se tocar em rendering, carregamento, save ou plataforma | Build testado e notas por plataforma |
| 9. REVIEW → DONE | **Utilizador** | OK final; o Orquestrador faz merge |

No **fim de cada fase**, antes da build Web, entra também o **Zelador**.

Um agente só entra se a feature tocar na sua área. Cada chamada a um agente custa contexto e tempo, por isso **não se chama a equipa inteira por defeito**.

---

## 4. Custos

### 4.1 Sistemas pagos

| Sistema | Unidade | Operador | Notas |
|---|---|---|---|
| Unity AI | pontos | Operador Unity AI | Modelo de imagem atual: *Nano Banana 3*, cerca de 9 pontos por imagem (confirmar sempre o preço antes de gerar). |
| ElevenLabs | créditos | Operador ElevenLabs | Plano Creator: 131 000 créditos por mês. Preço de cada pedido com `estimate_only` antes de gerar; saldo com `account_get_usage`. |
| Meshy | créditos | Operador Meshy | Reserva; só com aprovação explícita. |
| Claude (este trabalho) | uso do plano | Tesoureiro | Só se acompanha: agentes em paralelo e builds repetidos são o que mais pesa. |

### 4.2 Aprovação

**Todo o gasto é aprovado pelo utilizador antes de ser feito** (decisão D5). Não há tetos por feature, fase ou projeto.

- O plano de cada feature traz o custo estimado por sistema e o utilizador aprova-o.
- Cada lote, e cada pedido fora do plano (refazer, variantes, um asset a mais), é aprovado à parte, antes de se gastar.
- O Tesoureiro diz sempre o saldo de cada sistema antes e depois.

### 4.3 Livro de custos

Ficheiro `context/costs.md`, uma linha por pedido pago, nunca reescrito, só acrescentado:

```
| Data | Feature | Sistema | Pedido | Custo | Resultado (usado / refeito / descartado) | Ficheiro |
```

O Tesoureiro soma por feature, fase e sistema, e diz quanto foi deitado fora (refeito ou descartado).

---

## 5. Regras comuns a todos os agentes

1. Português europeu para falar com o utilizador; código, comentários e commits em inglês (`rules.md` §1).
2. A história é fixa: nenhum agente inventa acontecimentos principais, personagens com nome ou altera o final (`rules.md` §9).
3. Nenhum agente gasta sem o seu operador e sem caber no orçamento.
4. Nenhum agente publica, envia para lojas, faz push ou partilha conteúdo para fora sem ordem do utilizador.
5. Nenhum agente usa a conta pessoal do utilizador (browser com sessão iniciada, email, contas de lojas) sem pedir. Para testes em browser, ver a memória "Testing the Web build in a browser".
6. Um agente que encontre um problema fora da sua área regista-o para o agente certo, não o corrige ele.
7. Cada agente diz o que **verificou** e o que **não verificou**. "Parece bem" não é aprovação.

---

## 6. Pendentes destas decisões

| # | Pendente | Quem | Estado |
|---|---|---|---|
| P1 | MCP da ElevenLabs ligado e a funcionar no Claude Code (2026-12-20): conta no plano **Creator**, 131 000 créditos por mês, 0 usados, renovação a 2027-01-20. | Utilizador | Feito |
| P2 | O MCP tem `creative_generate_video`: há geração de vídeo. Falta confirmar duração, resolução, formato e custo (`creative_get_model_guide`). E decidir com o utilizador o que é vídeo e o que fica em Timeline (F4-04, dentro do motor), porque vídeo pré-renderizado pesa no limite de 60 MB do Web. | Operador ElevenLabs + Produtor + Realizador | Parcial |
| P7 | Efeitos sonoros e música fazem-se por `creative_generate_in_flow`: `node_type` `sfx` (modelo `eleven_text_to_sound_v3`) e `music` (`eleven_music_v2_5`). Fala por `creative_generate_speech` (`eleven_v4`), vídeo por `creative_generate_video`. | Operador ElevenLabs | Resolvido |
| P3 | Confirmar as condições de uso comercial do conteúdo gerado (ElevenLabs, Unity AI) no plano em uso, e o que deve constar nos créditos. ElevenLabs (termos lidos a 2026-12-24, plano Creator): uso em jogos permitido com receita do jogo abaixo de 500 000 $ e da entidade abaixo de 1 000 000 $, sem atribuição obrigatória, só para uso individual. Suno: o utilizador confirma plano pago quando fez os dois temas. Falta o Unity AI, e reler tudo antes de publicar. | Guardião da Qualidade | Parcial |
| P4 | Android: `codespec.md` §2 e §6.1, `uispec.md` §3.11 e as features F4-07 (comando tátil) e F7-04 (build e Google Play) escritos. Falta o aparelho de referência para os 30 fps (F7-04). | Produtor + Orquestrador | Feito, à espera de revisão |
| P5 | Tetos de custo: o utilizador decidiu aprovar cada gasto (D5), sem tetos. | Utilizador | Feito |
| P6 | Agentes criados como subagentes do Claude Code em `.claude/agents/` (um ficheiro por agente; o Orquestrador é a sessão principal). | Orquestrador | Feito |
