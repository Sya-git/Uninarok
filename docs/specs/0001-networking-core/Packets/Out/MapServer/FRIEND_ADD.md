# FRIEND_ADD

| | |
|---|---|
| **Direção** | Cliente para o servidor de mapa |
| **Nome do pacote no Hercules** | `CZ_ADD_FRIENDS` |
| **ID do pacote** | `0x0202` |
| **Tamanho declarado** | 26 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; handler `clif->pFriendsListAdd` registrado para este ID em `packets.h` (verificado em 2026-12-16, SPEC-0031 T1.8). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Tratado por `clif_parse_FriendsListAdd` (offset 2).

**Descrição:** Pede amizade a um personagem pelo nome (SPEC-0031 FR-10).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0202`. |
| Name | `char[24]` | 24 bytes | Nome do personagem, Windows-1252, cortado em 23 bytes. |

**Escrita:** escreve exatamente `WireSize` (26) bytes. SPEC-0031 FR-10.
