# PARTY_CHANGE_OPTIONS

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_GROUPINFO_CHANGE_V2` |
| **ID do pacote** | `0x07D7` |
| **Tamanho declarado** | 8 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pPartyChangeOption` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_PartyChangeOption` (offsets 2, 6 e 7). Responde com [PARTY_OPTIONS](../../In/MapServer/PARTY_OPTIONS.md).

**Descrição:** Muda as regras do grupo; só o líder (SPEC-0031 FR-7).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x07D7`. |
| Exp | `uint` | 4 bytes | Divisão de EXP: 0 cada um, 1 igual. |
| Pickup | `byte` | 1 byte | Coleta de itens: 0 cada um, 1 grupo. |
| Share | `byte` | 1 byte | Divisão de itens: 0 individual, 1 compartilhada. |

**Escrita:** escreve exatamente `WireSize` (8) bytes. SPEC-0031 FR-7.
