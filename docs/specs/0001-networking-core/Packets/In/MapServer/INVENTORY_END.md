# INVENTORY_END

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_INVENTORY_END` |
| **ID do pacote** | `0x0B0B` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `packets_struct.h` e `clif.cpp` `clif_inventoryEnd` (verificado em 2026-12-13, SPEC-0026 T1.2). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Fecha a sequência aberta por [`0x0B08`](INVENTORY_START.md).

**Descrição:** Fim das listas de um inventário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0B0B`. |
| InvType | `byte` | 1 byte | Como em INVENTORY_START. |
| Flag | `byte` | 1 byte | O Hercules envia sempre `0`. |

**Leitura:** leia os dois campos; termina com `Remaining == 0`.
