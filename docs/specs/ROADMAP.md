# Roadmap das specs 0021 a 0042

A numeração já é uma ordem válida de implementação: cada spec só depende de números menores. A spec de número maior pode começar antes sempre que as dependências dela estiverem prontas.

## Dependências

Só as ligações diretas entre as specs deste roadmap (as indiretas foram omitidas).

```mermaid
graph LR
    S0021["0021 Interação no mundo"]
    S0022["0022 Chat e comunicação entre jogadores"]
    S0023["0023 Entrada no jogo"]
    S0024["0024 Menu do jogo e opções"]
    S0025["0025 Janela de informações básicas e menu"]
    S0026["0026 Janela de inventário"]
    S0027["0027 Janela de equipamento e atributos"]
    S0028["0028 Conversa com NPCs"]
    S0029["0029 Loja de NPC (comprar e vender)"]
    S0030["0030 Janela de armazém"]
    S0031["0031 Grupo e amigos"]
    S0032["0032 Status e visuais de estado"]
    S0033["0033 Minimapa, mapa-múndi e navegação"]
    S0034["0034 Quests"]
    S0035["0035 Carrinho, falcão e montaria"]
    S0036["0036 Comércio entre jogadores"]
    S0037["0037 Guild"]
    S0038["0038 Cartas, identificação, refino e fabricação"]
    S0039["0039 Companheiros (pets, homúnculo e mercenário)"]
    S0040["0040 Correio e banco"]
    S0041["0041 Loja de cash e recompensas"]
    S0042["0042 Monstros e objetos 3D (Granny)"]
    S0022 --> S0024
    S0023 --> S0024
    S0022 --> S0025
    S0026 --> S0027
    S0022 --> S0029
    S0026 --> S0029
    S0028 --> S0029
    S0026 --> S0030
    S0028 --> S0030
    S0021 --> S0031
    S0022 --> S0031
    S0024 --> S0032
    S0025 --> S0033
    S0028 --> S0033
    S0031 --> S0033
    S0026 --> S0034
    S0033 --> S0034
    S0027 --> S0035
    S0030 --> S0035
    S0032 --> S0035
    S0031 --> S0036
    S0035 --> S0036
    S0030 --> S0037
    S0031 --> S0037
    S0022 --> S0038
    S0027 --> S0038
    S0028 --> S0038
    S0022 --> S0039
    S0026 --> S0039
    S0028 --> S0039
    S0025 --> S0040
    S0026 --> S0040
    S0031 --> S0040
    S0027 --> S0041
    S0029 --> S0041
    S0040 --> S0041
    S0037 --> S0042
```

## Ondas

Specs da mesma onda não dependem umas das outras.

| Onda | Specs |
|---|---|
| 1 | [0021](0021-world-interaction/spec.md) Interação no mundo, [0022](0022-chat/spec.md) Chat e comunicação entre jogadores, [0023](0023-game-entry/spec.md) Entrada no jogo, [0026](0026-inventory-window/spec.md) Janela de inventário, [0028](0028-npc-dialog/spec.md) Conversa com NPCs |
| 2 | [0024](0024-game-menu-options/spec.md) Menu do jogo e opções, [0025](0025-basic-info-window/spec.md) Janela de informações básicas e menu, [0027](0027-equipment-status-window/spec.md) Janela de equipamento e atributos, [0029](0029-npc-shop/spec.md) Loja de NPC (comprar e vender), [0030](0030-storage-window/spec.md) Janela de armazém, [0031](0031-party-friends-window/spec.md) Grupo e amigos, [0039](0039-companions/spec.md) Companheiros (pets, homúnculo e mercenário) |
| 3 | [0032](0032-status-effects/spec.md) Status e visuais de estado, [0033](0033-minimap-navigation/spec.md) Minimapa, mapa-múndi e navegação, [0037](0037-guild/spec.md) Guild, [0038](0038-item-crafting/spec.md) Cartas, identificação, refino e fabricação, [0040](0040-mail-bank/spec.md) Correio e banco |
| 4 | [0034](0034-quests/spec.md) Quests, [0035](0035-cart-falcon-mount/spec.md) Carrinho, falcão e montaria, [0041](0041-cash-shop-rewards/spec.md) Loja de cash e recompensas, [0042](0042-3d-monsters/spec.md) Monstros e objetos 3D (Granny) |
| 5 | [0036](0036-trade-vending/spec.md) Comércio entre jogadores |

A revisão da [SPEC-0006](0006-rsw-map-scene/spec.md) (água, portal de warp, efeitos, clima e luzes do mapa) é visual e pode andar em paralelo.

## Specs implementadas a emendar

Emendar junto com a implementação da spec nova.

| Implementada | O que muda | Spec nova |
|---|---|---|
| 0009, 0012 | O portal de warp passa a ser desenhado | revisão da 0006 |
| 0010, 0011 | Comandos `/` e `/noctrl` passam a ser do chat | 0022 |
| 0010, 0011 | Clique em monstro e item (alvo, prioridade, área mínima) passa a ser da interação | 0021 |
| 0020 | No modo `/bm`, `F1` a `F9` usam a primeira barra | 0022 |
| 0011 | Aviso de morte ganha os botões do menu | 0024 |
| 0012, 0013 | Comandos de dev `/effect` e `/sound` são renomeados; volumes são salvos | 0022, 0024 |
| 0015 | Itens que conjuram (lupa) | 0038 |
| 0001 | Ajustes para o rAthena, se houver migração ([RATHENA.md](RATHENA.md)) | nenhuma |
