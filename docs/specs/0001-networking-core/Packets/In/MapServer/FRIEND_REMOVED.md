# FRIEND_REMOVED

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_DELETE_FRIENDS` |
| **ID do pacote** | `0x020A` |
| **Tamanho declarado** | 10 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_parse_FriendsListRemove` (verificado em 2026-12-16, SPEC-0031 T1.8). Captura: não |
| **Aloca** | não |

**Uso no Hercules:** Enviado por `clif_parse_FriendsListRemove` a quem removeu e, se estiver conectado, ao amigo removido.

**Descrição:** Um amigo saiu da lista (SPEC-0031 FR-8).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x020A`. |
| AccountId | `uint` | 4 bytes | AID. |
| CharId | `uint` | 4 bytes | GID (id do personagem). |

**Leitura:** os dois campos; termina com `Remaining == 0`.
