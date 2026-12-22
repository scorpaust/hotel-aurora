# Livro de custos — Hotel Aurora

> Mantido pelo Tesoureiro (`aitroop.md` §4.3). Uma linha por pedido pago; só se acrescenta, nunca se reescreve.
> Regra de aprovação: **todo o gasto é aprovado pelo utilizador antes de ser feito** (decisão de 2026-12-20). Não há tetos fixos.

## Saldos conhecidos

| Sistema | Plano | Saldo | Lido em |
|---|---|---|---|
| ElevenLabs | Creator, 131 000 créditos/mês, renova a 2027-01-20 | 130 924 segundo `account_get_usage` (76 usados; 44 antes do lote de SFX da F3-02, que custou 32) | 2026-12-22 |
| Unity AI | — | por ler | — |
| Meshy | — | por ler (reserva) | — |

## Gastos anteriores a este livro

Reconstruídos a partir dos Registos das features; sem detalhe por pedido.

| Feature | Sistema | Custo | Notas |
|---|---|---|---|
| F1-11 HUD | Unity AI | ~108 pontos | 11 imagens (etiqueta, lanterna, papel, vinheta, ícones…) |
| F2-01 Diálogo | Unity AI | 72 pontos | 8 imagens: retratos, cartão, balão |
| F2-02 Beatriz | Unity AI | 36 pontos | 4 pedidos; 1 refeito (9 pontos de desperdício) |
| F2-03 Memórias | Unity AI | 81 pontos | 9 imagens |
| **Total** | Unity AI | **~297 pontos** | |

## Registo

| Data | Feature | Sistema | Pedido | Custo | Resultado (usado / refeito / descartado) | Ficheiro |
|---|---|---|---|---|---|---|
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Footstep_WoodOld_01..04 | 5,0 | usado | Assets/_Project/Audio/SFX/SFX_Footstep_WoodOld_01..04.wav |
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Footstep_Run_01..05 | 3,3 | usado | Assets/_Project/Audio/SFX/SFX_Footstep_Run_01..05.wav |
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Footstep_Glass_01..04 | 5,0 | usado | Assets/_Project/Audio/SFX/SFX_Footstep_Glass_01..04.wav |
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Hide_WardrobeOpen + SFX_Hide_WardrobeClose | 5,0 | usado | Assets/_Project/Audio/SFX/SFX_Hide_WardrobeOpen.wav, SFX_Hide_WardrobeClose.wav |
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Hide_BedSlide | 2,5 | usado | Assets/_Project/Audio/SFX/SFX_Hide_BedSlide.wav |
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Breath_Hold (+ SFX_Breath_ReleaseSafe: expiração inaudível, não extraída) | 10,0 | usado | Assets/_Project/Audio/SFX/SFX_Breath_Hold.wav |
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Breath_Gasp | 2,0 | usado | Assets/_Project/Audio/SFX/SFX_Breath_Gasp.wav |
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Enemy_Suspicious | 3,3 | usado | Assets/_Project/Audio/SFX/SFX_Enemy_Suspicious.wav |
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Enemy_Alert | 3,3 | usado | Assets/_Project/Audio/SFX/SFX_Enemy_Alert.wav |
| 2026-12-20 | F3-01 | ElevenLabs | SFX_Object_FallLoud | 3,3 | usado | Assets/_Project/Audio/SFX/SFX_Object_FallLoud.wav |
| 2026-12-20 | F3-01 | Unity AI | SPR_HidingWardrobe (folha 2 frames, Nano Banana 3, 3 referências) | 9 pontos | usado | `Assets/_Project/Art/Sprites/SPR_HidingWardrobe.png` |
| 2026-12-20 | F3-01 | Unity AI | SPR_HidingBed (Nano Banana 3, 3 referências) | 9 pontos | usado (por aprovar pelo Diretor Criativo) | `Assets/_Project/Art/Sprites/SPR_HidingBed.png` |
| 2026-12-20 | F3-01 | Unity AI | SPR_HidingBed (refeita) | 9 | usado | Assets/_Project/Art/Sprites/SPR_HidingBed.png |
| 2026-12-21 | F3-01 | ElevenLabs | SFX_Breath_ReleaseSafe | 3,3 | usado | Assets/_Project/Audio/SFX/SFX_Breath_ReleaseSafe.wav |
| 2026-12-22 | F3-02 | ElevenLabs | SFX_Chaser_Step_01..04 | 5 | usado | Assets/_Project/Audio/SFX/SFX_Chaser_Step_01..04.wav |
| 2026-12-22 | F3-02 | ElevenLabs | SFX_Chaser_Breath_Loop | 8 | usado | Assets/_Project/Audio/SFX/SFX_Chaser_Breath_Loop.wav |
| 2026-12-22 | F3-02 | ElevenLabs | SFX_Door_Slam | 2 | usado | Assets/_Project/Audio/SFX/SFX_Door_Slam.wav |
| 2026-12-22 | F3-02 | ElevenLabs | SFX_Door_Bang | 3 | usado | Assets/_Project/Audio/SFX/SFX_Door_Bang.wav |
| 2026-12-22 | F3-02 | ElevenLabs | SFX_Trolley_Fall | 3 | usado | Assets/_Project/Audio/SFX/SFX_Trolley_Fall.wav |
| 2026-12-22 | F3-02 | ElevenLabs | SFX_Gate_Jam | 3 | usado | Assets/_Project/Audio/SFX/SFX_Gate_Jam.wav |
| 2026-12-22 | F3-02 | ElevenLabs | SFX_Chase_Stinger | 5 | usado | Assets/_Project/Audio/SFX/SFX_Chase_Stinger.wav |
| 2026-12-22 | F3-02 | ElevenLabs | SFX_Caught | 3 | usado | Assets/_Project/Audio/SFX/SFX_Caught.wav |
| 2026-12-21 | F3-02 | Unity AI | SPR_ChaseDoor (folha 2 frames, Nano Banana 3, 3 referências; amostra; gerado a 2026-12-22) | 9 | usado | Assets/_Project/Art/Sprites/SPR_ChaseDoor.png |
| 2026-12-21 | F3-02 | Unity AI | SPR_ChaseLuggageTrolley (folha 2 frames, Nano Banana 3, 3 referências; gerado a 2026-12-22; o 1.º pedido das 02:06 parou no upload sem cobrança) | 9 | usado | Assets/_Project/Art/Sprites/SPR_ChaseLuggageTrolley.png |
| 2026-12-21 | F3-02 | Unity AI | SPR_ChaseLiftGate (folha 2 frames, Nano Banana 3, 4 referências incl. SPR_ItemScrewdriver; gerado a 2026-12-22) | 9 | usado | Assets/_Project/Art/Sprites/SPR_ChaseLiftGate.png |
| 2026-12-21 | F3-02 | Unity AI | SPR_CaughtRegisterCard (Nano Banana 3, 4 referências da arte do HUD; gerado a 2026-12-22) | 9 | usado | Assets/_Project/UI/Caught/Art/SPR_CaughtRegisterCard.png |
