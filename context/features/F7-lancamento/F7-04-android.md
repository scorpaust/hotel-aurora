# F7-04 — Android e Google Play
**Estado:** TODO · **Depende de:** F6-06, F4-07 · **Assemblies:** Aurora.Editor, Aurora.Platform

## Objetivo
O jogo completo no Google Play, em paisagem, estável num telemóvel de gama média.

## Âmbito
**Inclui:** perfil de build Android (IL2CPP ARM64, API 26+), `BuildRunner.BuildAndroid`, orientação só paisagem, ciclo de vida (pausar em segundo plano, gravar antes de sair), safe area, desempenho e memória, tamanho com Addressables, Google Play (Android App Bundle, ficha da loja, classificação, privacidade).
**Não inclui:** o comando tátil (F4-07).

## Especificação
1. Build Profile `Android`; `BuildRunner.BuildAndroid` em batchmode, como os outros (`rules.md` §5).
2. Orientação: paisagem esquerda e direita; retrato desligado.
3. Ciclo de vida: ao ir para segundo plano, pausa e grava o checkpoint atual; ao voltar, fica em pausa.
4. Desempenho: 30 fps estáveis num aparelho de gama média de referência, a definir com o utilizador; sem crash com 1 GB.
5. Tamanho: o pacote inicial dentro do limite do Google Play, com o resto por Addressables.
6. Google Play: App Bundle assinado (chaves fora do repositório), classificação IARC, política de privacidade, materiais da loja pelo Produtor.
7. Save: o mesmo `SaveService`, em `persistentDataPath`.

## Critérios de aceitação
- [ ] O build Android instala e corre de início ao fim num aparelho real, em paisagem.
- [ ] 30+ fps no aparelho de referência em todas as alas.
- [ ] Sair a meio e voltar retoma no último checkpoint, em pausa.
- [ ] Ficha do Google Play pronta para revisão (sem publicar sem ordem do utilizador).

## Registo

## Ideias
