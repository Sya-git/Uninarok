# FRIEND_REMOVE

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_DELETE_FRIENDS` |
| **ID do pacote** | `0x0203` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pFriendsListRemove` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.8). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_FriendsListRemove` (offsets 2 e 6).

**Descrição:** Remove um amigo (SPEC-0031 FR-8).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0203`. |
| AccountId | `uint` | 4 bytes | AID. |
| CharId | `uint` | 4 bytes | GID (id do personagem). |

**Escrita:** escreve exatamente `WireSize` (10) bytes. SPEC-0031 FR-8.
