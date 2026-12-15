# UNEQUIP_ITEM

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `clif->pUnequipItem` (sem struct `CZ_*` no Hercules) |
| **ID do pacote** | `0x00AB` |
| **Tamanho declarado** | 4 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | warm |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406 (`packets_len`, verificado em 2026-12-15, SPEC-0027 T1.2); handler `clif->pUnequipItem` registrado para este ID em `packets.h`. Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_UnequipItem`. A resposta é `UNEQUIP_ITEM_ACK` (`0x099A`), já tratada pelo `OwnInventory`.

**Descrição:** Pede para retirar um item vestido. O índice é o do inventário.

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x00AB`. |
| Index | `ushort` | 2 bytes | Slot do inventário mais 2. |

**Escrita:** escreve exatamente `WireSize` (4) bytes. SPEC-0027 FR-6.
