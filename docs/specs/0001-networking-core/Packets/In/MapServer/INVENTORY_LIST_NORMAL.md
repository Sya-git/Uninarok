# INVENTORY_LIST_NORMAL

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | struct `packet_itemlist_normal` |
| **ID do pacote** | `0x0B09` |
| **Tamanho declarado** | Variable (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (verificado em 2026-11-22). Captura: não; layout de `packets_struct.h`. Servidor real 2026-11-22 (Hercules compilado para 20220406): enviado e recebido no servidor local, decodificado sem sobra (SPEC-0010 T8.5). |
| **Aloca** | pacote frio: pode alocar (arrays) |

**Uso no Hercules:** Enviado por `clif_inventoryItems` na primeira entrada no mapa, entre `0x0B08` (início) e `0x0B0B` (fim), quando existe tal item; também para storage e carrinho.

**Descrição:** Os itens empilháveis de um inventário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0B09`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| ListType | `byte` | 1 byte | `0` inventário, `1` carrinho, `2` storage, `3` storage da guild. |
| Items | record[] | 34 bytes cada | `ushort` índice (mais 2), `uint` ID do item (view ID), `byte` tipo, `ushort` quantidade, `uint` local, `uint[4]` cartas, `int` expiração, `byte` flags (1 identificado, 2 favorito). |

**Leitura:** são lidos todos os campos, menos a expiração. As cartas viram [`ItemCards`](../../../../../data/ItemCards.md) e os flags, `Identified` e `Favorite`. `Location` é onde o item pode ser vestido (munição). O ID do item é o view ID quando o item tem um.
