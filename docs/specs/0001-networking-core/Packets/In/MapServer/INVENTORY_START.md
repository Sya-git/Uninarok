# INVENTORY_START

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_INVENTORY_START` |
| **ID do pacote** | `0x0B08` |
| **Tamanho declarado** | Variável (`Size = -1`) |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_inventoryStart` (verificado em 2026-12-13, SPEC-0026 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** A cada `LoadEndAck`, refresh e reparo o servidor envia, nesta ordem: `0x0B08`, [INVENTORY_LIST_NORMAL](INVENTORY_LIST_NORMAL.md), [`0x013C`](AMMO_EQUIPPED.md), [INVENTORY_LIST_EQUIP](INVENTORY_LIST_EQUIP.md) e [`0x0B0B`](INVENTORY_END.md). Lista vazia é omitida. Também abre as listas do carrinho e do armazém.

**Descrição:** Começo das listas de um inventário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0B08`. |
| PacketLength | `ushort` | 2 bytes | Comprimento total. |
| InvType | `byte` | 1 byte | `0` inventário, `1` carrinho, `2` storage, `3` storage da guild. |
| name | `char[]` | variável | Nome, terminado em zero, até 24 bytes (no inventário, só o zero). |

**Leitura:** só `InvType`; o nome é pulado.
