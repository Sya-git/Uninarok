# INVENTORY_LIST_EQUIP

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_itemlist_equip` |
| **ID do pacote** | `0x0B39` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-22). Captura: não; layout de `packets_struct.h`. Servidor real 2026-11-22 (Hercules compilado para 20220406): enviado e recebido no servidor local, decodificado sem sobra (SPEC-0010 T8.5). |
| **Aloca** | pacote frio: pode alocar (arrays) |

**Uso no Hercules:** Como [INVENTORY_LIST_NORMAL](INVENTORY_LIST_NORMAL.md).

**Descrição:** Os itens de um inventário que não empilham.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0B39`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| ListType | `byte` | 1 byte | Como em INVENTORY_LIST_NORMAL. |
| Items | record[] | 68 bytes cada | `ushort` índice (mais 2), `uint` ID do item, `byte` tipo, `uint` local onde pode ser equipado, `uint` local onde está equipado (0: não equipado), `uint[4]` cartas, `int` expiração, `ushort` vínculo ao equipar, `ushort` sprite de visualização, `byte` quantidade de opções, 5 opções de 5 bytes, `byte` refino, `byte` grade, `byte` flags (1 identificado, 2 danificado, 4 favorito). |

**Leitura:** são lidos índice, ID, tipo, locais (`Location`, `WornAt`), cartas ([`ItemCards`](../../../../../data/ItemCards.md)), `Refine` e os flags (`Identified`, `Damaged`, `Favorite`). Expiração, vínculo, sprite, opções e grade são pulados.
