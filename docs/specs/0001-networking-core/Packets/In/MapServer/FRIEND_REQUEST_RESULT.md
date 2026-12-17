# FRIEND_REQUEST_RESULT

| | |
|---|---|
| **Direção** | Servidor de mapa para o cliente |
| **Nome do pacote no Hercules** | `ZC_ADD_FRIENDS_LIST` |
| **ID do pacote** | `0x0209` |
| **Tamanho declarado** | 36 bytes no total, incluindo o ID de pacote de 2 bytes |
| **Status** | implemented |
| **Frequência** | cold |
| **Verificado** | ID e tamanho conferem com a tabela de comprimentos do Hercules 2026.09 para PACKETVER 20220406; layout de `clif.cpp` `clif_friendslist_reqack` (verificado em 2026-12-16, SPEC-0031 T1.8). Captura: não |
| **Aloca** | pacote frio: pode alocar (strings) |

**Uso no Hercules:** Enviado por `clif_friendslist_reqack` com o resultado de um pedido. Quando o outro jogador não existe (lista própria cheia), o servidor não preenche os campos depois de Result.

**Descrição:** Resultado de um pedido de amizade (SPEC-0031 FR-10).

| Campo | Tipo no fio | Tamanho | Descrição |
|---|---:|---:|---|
| PacketId | `ushort` | 2 bytes | Cabeçalho, `0x0209`. |
| Result | `ushort` | 2 bytes | `0` viraram amigos, `1` recusado, `2` sua lista está cheia, `3` a lista do outro está cheia. |
| AccountId | `uint` | 4 bytes | AID. |
| CharId | `uint` | 4 bytes | GID (id do personagem). |
| Name | `char[24]` | 24 bytes | Nome do personagem, Windows-1252. |

**Leitura:** todos os campos; os textos param no primeiro NUL; termina com `Remaining == 0`.
