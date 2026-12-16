# PARTY_LEAVE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_LEAVE_GROUP` |
| **ID do pacote** | `0x0100` |
| **Tamanho declarado** | 2 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pLeaveParty` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_LeaveParty`. A saída chega como [PARTY_MEMBER_LEFT](../../In/MapServer/PARTY_MEMBER_LEFT.md).

**Descrição:** Sai do grupo (SPEC-0031 FR-6).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0100`. |

**Escrita:** escreve exatamente `WireSize` (2) bytes. SPEC-0031 FR-6.
