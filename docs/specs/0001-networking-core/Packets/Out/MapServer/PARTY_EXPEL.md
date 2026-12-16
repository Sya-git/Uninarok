# PARTY_EXPEL

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_REQ_EXPEL_GROUP_MEMBER` |
| **ID do pacote** | `0x0103` |
| **Tamanho declarado** | 30 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pRemovePartyMember` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.6). Captura: não |
| **Aloca** | pacote frio: guarda o texto |

**Uso no Hercules:** Tratado por `clif_parse_RemovePartyMember` (offsets 2 e 6). A saída chega como [PARTY_MEMBER_LEFT](../../In/MapServer/PARTY_MEMBER_LEFT.md).

**Descrição:** Expulsa um membro do grupo (SPEC-0031 FR-6).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0103`. |
| AccountId | `uint` | 4 bytes | AID do membro. |
| Name | texto | 24 bytes | Nome do personagem. |

**Escrita:** escreve exatamente `WireSize` (30) bytes. O nome é escrito em Windows-1252, cortado em 23 bytes e completado com zeros. SPEC-0031 FR-6.
