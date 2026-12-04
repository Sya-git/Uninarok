# ITEM_ENTRY

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ITEM_ENTRY` |
| **ID do pacote** | `0x009D` |
| **Tamanho declarado** | 19 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | hot |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout lido em `packets_struct.h` `PACKET_ZC_ITEM_ENTRY`, `src/map/clif.cpp` `clif_getareachar_item` (verificado em 2026-11-22, SPEC-0010 T0.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_getareachar_item` quando um item que já estava no chão entra na visão do jogador.

**Descrição:** Um item caído no chão.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x009D`. |
| ItemObjectId | `uint` | 4 bytes | ID do objeto do item no chão. |
| ItemId | `uint` | 4 bytes | ID do item (seu item de visualização quando ele tem um). |
| Identified | `byte` | 1 byte | `1` se identificado. |
| X | `ushort` | 2 bytes | Célula X. |
| Y | `ushort` | 2 bytes | Célula Y. |
| Amount | `ushort` | 2 bytes | Quantidade na pilha. |
| SubX | `byte` | 1 byte | Subcélula X, veja [`ITEM_FALL_ENTRY`](ITEM_FALL_ENTRY.md). |
| SubY | `byte` | 1 byte | Subcélula Y. |

**Leitura:** leia os campos em ordem; termina com `Remaining == 0`. `Amount` vem **antes** da subcélula aqui, e depois dela em `ITEM_FALL_ENTRY`.
