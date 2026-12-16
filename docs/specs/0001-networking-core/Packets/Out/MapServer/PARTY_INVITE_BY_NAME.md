# PARTY_INVITE_BY_NAME

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_PARTY_JOIN_REQ` |
| **ID do pacote** | `0x02C4` |
| **Tamanho declarado** | 26 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pPartyInvite2` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.6). Captura: não |
| **Aloca** | pacote frio: guarda o texto |

**Uso no Hercules:** Tratado por `clif_parse_PartyInvite2` (offset 2). O resultado chega como [PARTY_INVITE_ACK](../../In/MapServer/PARTY_INVITE_ACK.md).

**Descrição:** Convida um personagem para o grupo pelo nome (SPEC-0031 FR-3).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x02C4`. |
| Name | texto | 24 bytes | Nome do personagem convidado. |

**Escrita:** escreve exatamente `WireSize` (26) bytes. O nome é escrito em Windows-1252, cortado em 23 bytes e completado com zeros. SPEC-0031 FR-3.
