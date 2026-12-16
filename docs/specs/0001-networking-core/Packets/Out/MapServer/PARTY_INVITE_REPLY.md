# PARTY_INVITE_REPLY

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_PARTY_JOIN_REQ_ACK` |
| **ID do pacote** | `0x02C7` |
| **Tamanho declarado** | 7 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pReplyPartyInvite2` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.6). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_ReplyPartyInvite2` (offsets 2 e 6). Responde a [PARTY_INVITE](../../In/MapServer/PARTY_INVITE.md).

**Descrição:** Responde a um convite de grupo (SPEC-0031 FR-3).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02C7`. |
| PartyId | `uint` | 4 bytes | Id do grupo recebido no convite. |
| Accept | `byte` | 1 byte | 1 aceita, 0 recusa. |

**Escrita:** escreve exatamente `WireSize` (7) bytes. SPEC-0031 FR-3.
