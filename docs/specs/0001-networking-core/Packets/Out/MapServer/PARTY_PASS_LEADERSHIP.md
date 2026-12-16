# PARTY_PASS_LEADERSHIP

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_CHANGE_GROUP_MASTER` |
| **ID do pacote** | `0x07DA` |
| **Tamanho declarado** | 6 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pPartyChangeLeader` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_PartyChangeLeader` (offset 2). A troca chega como [PARTY_LEADER](../../In/MapServer/PARTY_LEADER.md).

**Descrição:** Passa a liderança a outro membro (SPEC-0031 FR-6).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x07DA`. |
| AccountId | `uint` | 4 bytes | AID do membro. |

**Escrita:** escreve exatamente `WireSize` (6) bytes. SPEC-0031 FR-6.
