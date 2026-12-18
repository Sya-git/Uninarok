# NPC_BUY_REQUEST

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_PC_PURCHASE_ITEMLIST` |
| **ID do pacote** | `0x00C8` |
| **Tamanho declarado** | Variável (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `src/map/clif.cpp` `clif_parse_NpcBuyListSend` e `packets_struct.h` `struct PACKET_CZ_PC_PURCHASE_ITEMLIST` (verificado em 2026-12-18, SPEC-0029 T1.2). Captura: não |
| **Aloca** | pacote frio: guarda o array de entradas |

**Uso no Hercules:** Tratado por `clif_parse_NpcBuyListSend`; equipamento com quantidade maior que 1 é reduzido a 1 (SPEC-0029 H5).

**Descrição:** Pedido de compra: itens e quantidades do carrinho.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00C8`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| Entries | record[] | 6 bytes cada | `ushort` quantidade, `uint` ID do item. |

**Serialização:** `WireSize = 4 + 6 por entrada`. Equipamento de N unidades vai em N entradas de quantidade 1; lista vazia é só o cabeçalho.
