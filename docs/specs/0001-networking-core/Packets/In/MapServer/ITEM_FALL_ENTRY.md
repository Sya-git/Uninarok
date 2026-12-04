# ITEM_FALL_ENTRY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ITEM_FALL_ENTRY` (struct `packet_dropflooritem`) |
| **ID do pacote** | `0x0ADD` |
| **Tamanho declarado** | 24 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-16). Captura: não; layout de `packets_struct.h` (`packet_dropflooritem`) |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_dropflooritem` e quando uma unidade com itens no chão entra em visão.

**Descrição:** Um item largado aparece no chão (drop de monstro, drop de jogador, ou um item que já estava no chão quando o cliente entra em visão).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho. |
| ITAID | `uint` | 4 bytes | ID do objeto do item no chão. |
| ITID | `uint` | 4 bytes | ID do item (view ID). |
| type | `ushort` | 2 bytes | Tipo do item. |
| IsIdentified | `byte` | 1 byte | `1` se identificado. |
| xPos | `short` | 2 bytes | Tile X. |
| yPos | `short` | 2 bytes | Tile Y. |
| subX | `byte` | 1 byte | Subtile X (variação do drop dentro do tile): 3, 6, 9 ou 12. |
| subY | `byte` | 1 byte | Subtile Y, mesmos valores. |
| count | `short` | 2 bytes | Quantidade na pilha. |
| showdropeffect | `sbyte` | 1 byte | `1` para tocar o efeito de drop. |
| dropeffectmode | `short` | 2 bytes | Modo do efeito de drop. |

**Posição:** `xPos + subX / 12`, `yPos + subY / 12` em células a partir do canto sudoeste do mapa, portanto `sub / 12 − 0.5` a partir do centro da célula (o `map_addflooritem` de `map.cpp` do Hercules sorteia os valores; fórmula de roBrowserLegacy `src/Engine/MapEngine/Item.js`; SPEC-0010 T0.3).

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`. `ITAID` é a chave usada depois por `PICKUP_ITEM` e `ITEM_DISAPPEAR`.
