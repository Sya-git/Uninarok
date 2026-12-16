# FRIEND_REPLY

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_ACK_REQ_ADD_FRIENDS` |
| **ID do pacote** | `0x0208` |
| **Tamanho declarado** | 14 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pFriendsListReply` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.8). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_FriendsListReply` (offsets 2, 6 e 10). Responde a [FRIEND_REQUEST](../../In/MapServer/FRIEND_REQUEST.md).

**Descrição:** Responde a um pedido de amizade (SPEC-0031 FR-10).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0208`. |
| AccountId | `uint` | 4 bytes | AID. |
| CharId | `uint` | 4 bytes | GID (id do personagem). |
| Result | `uint` | 4 bytes | 1 aceita, 0 recusa. |

**Escrita:** escreve exatamente `WireSize` (14) bytes. SPEC-0031 FR-10.
